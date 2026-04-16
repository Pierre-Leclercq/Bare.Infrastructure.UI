using System.Globalization;
using System.Threading;
using Bare.Primitive.UI;

namespace Bare.Infrastructure.UI.Pickers;

public static class PathPicker
{
    private const int MaxListingItems = 2000;
    private const int ListingPollIntervalMs = 50;
    private const string ListingOperationTitle = "Loading directory listing...";

    private enum PickerLocation
    {
        Directory,
        DriveList
    }

    public static PathPickerResult Run(
        PathPickerOptions options,
        IUiInput? uiInput = null,
        IUiKeyInput? uiKeyInput = null,
        IUiOutput? uiOutput = null)
    {
        options ??= new PathPickerOptions();

        try
        {
            options.CancellationToken.ThrowIfCancellationRequested();

            var mode = options.Mode == PathPickerMode.Directory
                ? PathPickerMode.Directory
                : PathPickerMode.File;
            var includeFiles = mode == PathPickerMode.File;
            var defaultFileName = options.DefaultFileName ?? string.Empty;
            var resolvedInput = uiInput ?? new ConsoleUiInput();
            var resolvedKeyInput = uiKeyInput ?? new ConsoleUiKeyInput();
            var useLineInput = options.IsInputRedirected?.Invoke() ?? UiConsole.IsInputRedirected;

            var currentDirectory = ResolveStartDirectory(options.InitialPath);
            var listingResult = LoadPickerItems(
                currentDirectory,
                includeFiles,
                options.CancellationToken,
                uiOutput,
                out var items);

            if (listingResult.Canceled)
            {
                return new PathPickerResult { Canceled = true };
            }

            if (listingResult.HadError && items.Count == 0)
            {
                currentDirectory = GetDefaultRoot();
                listingResult = LoadPickerItems(
                    currentDirectory,
                    includeFiles,
                    options.CancellationToken,
                    uiOutput,
                    out items);

                if (listingResult.Canceled)
                {
                    return new PathPickerResult { Canceled = true };
                }

                if (listingResult.HadError && items.Count == 0)
                {
                    return new PathPickerResult
                    {
                        Accepted = false,
                        Canceled = false,
                        ErrorMessage = listingResult.ErrorMessage
                    };
                }
            }

            var listingTruncated = listingResult.Truncated;
            var pager = new Pager<PathItem>(items, 20);
            var selectedIndex = 0;
            var location = PickerLocation.Directory;
            string? statusLine = null;

            bool TryEnterDriveList()
            {
                if (!TryLoadDriveListItems(out var driveItems))
                {
                    return false;
                }

                items = driveItems;
                pager = new Pager<PathItem>(items, 20);
                selectedIndex = 0;
                location = PickerLocation.DriveList;
                listingTruncated = false;
                return true;
            }

            while (true)
            {
                options.CancellationToken.ThrowIfCancellationRequested();

                var pageItems = pager.GetCurrentPageItems();
                selectedIndex = ClampSelectedIndex(selectedIndex, pageItems.Count);
                Render(
                    options.Title,
                    currentDirectory,
                    pager,
                    includeFiles,
                    mode,
                    selectedIndex,
                    listingTruncated,
                    statusLine,
                    uiOutput);
                statusLine = null;

                if (useLineInput)
                {
                    var input = resolvedInput.ReadLine();
                    if (input is null)
                    {
                        return new PathPickerResult { Canceled = true };
                    }

                    var command = input.Trim();
                    if (string.IsNullOrWhiteSpace(command))
                    {
                        statusLine = "Invalid input.";
                        continue;
                    }

                    if (TryHandlePaging(command, pager, out var moved, out var pagingStatus))
                    {
                        statusLine = pagingStatus;
                        if (moved)
                        {
                            selectedIndex = 0;
                        }

                        continue;
                    }

                    switch (command.ToUpperInvariant())
                    {
                        case "U":
                            if (location == PickerLocation.DriveList)
                            {
                                break;
                            }

                            var parent = Directory.GetParent(currentDirectory);
                            if (parent is not null)
                            {
                                var parentListing = LoadPickerItems(
                                    parent.FullName,
                                    includeFiles,
                                    options.CancellationToken,
                                    uiOutput,
                                    out var loaded);

                                if (!parentListing.Canceled && (!parentListing.HadError || loaded.Count > 0))
                                {
                                    currentDirectory = parent.FullName;
                                    items = loaded;
                                    pager = new Pager<PathItem>(items, 20);
                                    selectedIndex = 0;
                                    location = PickerLocation.Directory;
                                    listingTruncated = parentListing.Truncated;
                                }
                            }
                            else if (ShouldShowDriveListForPath(currentDirectory))
                            {
                                if (!TryEnterDriveList())
                                {
                                    statusLine = "Already at root.";
                                }
                            }
                            else
                            {
                                statusLine = "Already at root.";
                            }

                            break;

                        case "R":
                            var root = ChooseRoot(currentDirectory, resolvedInput, uiOutput);
                            var rootListing = LoadPickerItems(
                                root,
                                includeFiles,
                                options.CancellationToken,
                                uiOutput,
                                out var rootItems);

                            if (!rootListing.Canceled && (!rootListing.HadError || rootItems.Count > 0))
                            {
                                currentDirectory = root;
                                items = rootItems;
                                pager = new Pager<PathItem>(items, 20);
                                selectedIndex = 0;
                                location = PickerLocation.Directory;
                                listingTruncated = rootListing.Truncated;
                            }

                            break;

                        case "S":
                            string? validationError;
                            if (mode == PathPickerMode.Directory)
                            {
                                var candidate = currentDirectory;
                                if (!TryValidateSelection(options, candidate, out validationError))
                                {
                                    statusLine = validationError;
                                    break;
                                }

                                return new PathPickerResult { Accepted = true, Path = candidate };
                            }

                            var fileName = PromptFileName(resolvedInput, defaultFileName, uiOutput);
                            if (string.IsNullOrWhiteSpace(fileName))
                            {
                                statusLine = "Invalid file name.";
                                break;
                            }

                            if (!string.IsNullOrWhiteSpace(defaultFileName)
                                && defaultFileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)
                                && !IsValidCsvFileName(fileName))
                            {
                                statusLine = "Invalid file name. Use a simple .csv name (no path, no ..).";
                                break;
                            }

                            var selectedFile = Path.Combine(currentDirectory, fileName);
                            if (!TryValidateSelection(options, selectedFile, out validationError))
                            {
                                statusLine = validationError;
                                break;
                            }

                            return new PathPickerResult { Accepted = true, Path = selectedFile };

                        case "Q":
                            return new PathPickerResult { Canceled = true };

                        case "G":
                            var pageInput = ReadPromptLine(resolvedInput, "Go to page: ", uiOutput);
                            if (!int.TryParse(pageInput, NumberStyles.Integer, CultureInfo.InvariantCulture, out var pageNumber))
                            {
                                statusLine = "Invalid page number.";
                                break;
                            }

                            if (!pager.GoTo(pageNumber))
                            {
                                statusLine = "Page out of range.";
                                break;
                            }

                            selectedIndex = 0;
                            break;

                        default:
                            if (!int.TryParse(command, NumberStyles.Integer, CultureInfo.InvariantCulture, out var selection))
                            {
                                statusLine = "Invalid input.";
                                break;
                            }

                            if (selection < 1 || selection > pageItems.Count)
                            {
                                statusLine = "Selection out of range.";
                                break;
                            }

                            var selected = pageItems[selection - 1];
                            if (selected.IsDriveListEntry)
                            {
                                TryEnterDriveList();
                                break;
                            }

                            if (selected.IsDirectory)
                            {
                                var selectedListing = LoadPickerItems(
                                    selected.FullPath,
                                    includeFiles,
                                    options.CancellationToken,
                                    uiOutput,
                                    out var selectedItems);

                                if (!selectedListing.Canceled && (!selectedListing.HadError || selectedItems.Count > 0))
                                {
                                    currentDirectory = selected.FullPath;
                                    items = selectedItems;
                                    pager = new Pager<PathItem>(items, 20);
                                    selectedIndex = 0;
                                    location = PickerLocation.Directory;
                                    listingTruncated = selectedListing.Truncated;
                                }

                                break;
                            }

                            if (mode == PathPickerMode.File)
                            {
                                var candidate = selected.FullPath;
                                if (!TryValidateSelection(options, candidate, out var selectedValidationError))
                                {
                                    statusLine = selectedValidationError;
                                    break;
                                }

                                return new PathPickerResult { Accepted = true, Path = candidate };
                            }

                            statusLine = "Select a directory.";
                            break;
                    }

                    continue;
                }

                if (!TryReadKey(resolvedKeyInput, options.CancellationToken, out var keyInfo))
                {
                    return new PathPickerResult { Canceled = true };
                }

                switch (keyInfo.Key)
                {
                    case ConsoleKey.UpArrow:
                        if (pageItems.Count > 0)
                        {
                            selectedIndex = Math.Max(0, selectedIndex - 1);
                        }

                        break;

                    case ConsoleKey.DownArrow:
                        if (pageItems.Count > 0)
                        {
                            selectedIndex = Math.Min(pageItems.Count - 1, selectedIndex + 1);
                        }

                        break;

                    case ConsoleKey.LeftArrow:
                    case ConsoleKey.PageUp:
                    case ConsoleKey.P:
                        if (pager.Previous())
                        {
                            selectedIndex = 0;
                        }
                        else
                        {
                            statusLine = "Already at first page.";
                        }

                        break;

                    case ConsoleKey.RightArrow:
                    case ConsoleKey.PageDown:
                    case ConsoleKey.N:
                        if (pager.Next())
                        {
                            selectedIndex = 0;
                        }
                        else
                        {
                            statusLine = "Already at last page.";
                        }

                        break;

                    case ConsoleKey.Home:
                        if (pageItems.Count > 0)
                        {
                            selectedIndex = 0;
                        }

                        break;

                    case ConsoleKey.End:
                        if (pageItems.Count > 0)
                        {
                            selectedIndex = pageItems.Count - 1;
                        }

                        break;

                    case ConsoleKey.Enter:
                        if (pageItems.Count == 0)
                        {
                            break;
                        }

                        var selected = pageItems[selectedIndex];
                        if (selected.IsDriveListEntry)
                        {
                            TryEnterDriveList();
                            break;
                        }

                        if (selected.IsDirectory)
                        {
                            var selectedListing = LoadPickerItems(
                                selected.FullPath,
                                includeFiles,
                                options.CancellationToken,
                                uiOutput,
                                out var selectedItems);

                            if (!selectedListing.Canceled && (!selectedListing.HadError || selectedItems.Count > 0))
                            {
                                currentDirectory = selected.FullPath;
                                items = selectedItems;
                                pager = new Pager<PathItem>(items, 20);
                                selectedIndex = 0;
                                location = PickerLocation.Directory;
                                listingTruncated = selectedListing.Truncated;
                            }

                            break;
                        }

                        if (mode == PathPickerMode.File)
                        {
                            var candidate = selected.FullPath;
                            if (!TryValidateSelection(options, candidate, out var selectedValidationError))
                            {
                                statusLine = selectedValidationError;
                                break;
                            }

                            return new PathPickerResult { Accepted = true, Path = candidate };
                        }

                        statusLine = "Select a directory.";
                        break;

                    case ConsoleKey.G:
                        var pageInput = ReadPromptLine(resolvedInput, "Go to page: ", uiOutput);
                        if (!int.TryParse(pageInput, NumberStyles.Integer, CultureInfo.InvariantCulture, out var pageNumber))
                        {
                            statusLine = "Invalid page number.";
                            break;
                        }

                        if (!pager.GoTo(pageNumber))
                        {
                            statusLine = "Page out of range.";
                            break;
                        }

                        selectedIndex = 0;
                        break;

                    case ConsoleKey.U:
                        if (location == PickerLocation.DriveList)
                        {
                            break;
                        }

                        var parent = Directory.GetParent(currentDirectory);
                        if (parent is not null)
                        {
                            var parentListing = LoadPickerItems(
                                parent.FullName,
                                includeFiles,
                                options.CancellationToken,
                                uiOutput,
                                out var loaded);

                            if (!parentListing.Canceled && (!parentListing.HadError || loaded.Count > 0))
                            {
                                currentDirectory = parent.FullName;
                                items = loaded;
                                pager = new Pager<PathItem>(items, 20);
                                selectedIndex = 0;
                                location = PickerLocation.Directory;
                                listingTruncated = parentListing.Truncated;
                            }
                        }
                        else if (ShouldShowDriveListForPath(currentDirectory))
                        {
                            if (!TryEnterDriveList())
                            {
                                statusLine = "Already at root.";
                            }
                        }
                        else
                        {
                            statusLine = "Already at root.";
                        }

                        break;

                    case ConsoleKey.R:
                        var root = ChooseRoot(currentDirectory, resolvedInput, uiOutput);
                        var rootListing = LoadPickerItems(
                            root,
                            includeFiles,
                            options.CancellationToken,
                            uiOutput,
                            out var rootItems);

                        if (!rootListing.Canceled && (!rootListing.HadError || rootItems.Count > 0))
                        {
                            currentDirectory = root;
                            items = rootItems;
                            pager = new Pager<PathItem>(items, 20);
                            selectedIndex = 0;
                            location = PickerLocation.Directory;
                            listingTruncated = rootListing.Truncated;
                        }

                        break;

                    case ConsoleKey.S:
                        string? validationError;
                        if (mode == PathPickerMode.Directory)
                        {
                            var candidate = currentDirectory;
                            if (!TryValidateSelection(options, candidate, out validationError))
                            {
                                statusLine = validationError;
                                break;
                            }

                            return new PathPickerResult { Accepted = true, Path = candidate };
                        }

                        var fileName = PromptFileName(resolvedInput, defaultFileName, uiOutput);
                        if (string.IsNullOrWhiteSpace(fileName))
                        {
                            statusLine = "Invalid file name.";
                            break;
                        }

                        if (!string.IsNullOrWhiteSpace(defaultFileName)
                            && defaultFileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)
                            && !IsValidCsvFileName(fileName))
                        {
                            statusLine = "Invalid file name. Use a simple .csv name (no path, no ..).";
                            break;
                        }

                        var selectedFile = Path.Combine(currentDirectory, fileName);
                        if (!TryValidateSelection(options, selectedFile, out validationError))
                        {
                            statusLine = validationError;
                            break;
                        }

                        return new PathPickerResult { Accepted = true, Path = selectedFile };

                    case ConsoleKey.Escape:
                    case ConsoleKey.Q:
                        return new PathPickerResult { Canceled = true };
                }
            }
        }
        catch (OperationCanceledException)
        {
            return new PathPickerResult { Canceled = true };
        }
    }

    public static string? PickDirectory(
        string title,
        string? initialPath = null,
        Func<string, bool>? validateSelection = null,
        CancellationToken cancellationToken = default,
        IUiInput? uiInput = null,
        IUiKeyInput? uiKeyInput = null,
        IUiOutput? uiOutput = null)
    {
        var result = Run(
            new PathPickerOptions
            {
                Title = title,
                InitialPath = initialPath ?? string.Empty,
                Mode = PathPickerMode.Directory,
                ValidateSelection = validateSelection,
                CancellationToken = cancellationToken
            },
            uiInput,
            uiKeyInput,
            uiOutput);

        return result.Accepted ? result.Path : null;
    }

    public static string? PickFile(
        string title,
        string? initialPath = null,
        string? defaultFileName = null,
        Func<string, bool>? validateSelection = null,
        CancellationToken cancellationToken = default,
        IUiInput? uiInput = null,
        IUiKeyInput? uiKeyInput = null,
        IUiOutput? uiOutput = null)
    {
        var result = Run(
            new PathPickerOptions
            {
                Title = title,
                InitialPath = initialPath ?? string.Empty,
                Mode = PathPickerMode.File,
                DefaultFileName = defaultFileName,
                ValidateSelection = validateSelection,
                CancellationToken = cancellationToken
            },
            uiInput,
            uiKeyInput,
            uiOutput);

        return result.Accepted ? result.Path : null;
    }

    private static bool TryValidateSelection(PathPickerOptions options, string candidate, out string? error)
    {
        error = null;

        if (options.ValidateSelection is null)
        {
            return true;
        }

        try
        {
            if (options.ValidateSelection(candidate))
            {
                return true;
            }

            error = "Selection rejected by validation.";
            return false;
        }
        catch (Exception ex)
        {
            error = $"Validation failed: {ex.Message}";
            return false;
        }
    }

    private static bool TryReadKey(
        IUiKeyInput keyInput,
        CancellationToken cancellationToken,
        out ConsoleKeyInfo keyInfo)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (keyInput.TryReadKey(out keyInfo, intercept: true))
            {
                return true;
            }

            Thread.Sleep(10);
        }
    }

    private static bool TryHandlePaging(
        string command,
        Pager<PathItem> pager,
        out bool moved,
        out string? status)
    {
        moved = false;
        status = null;

        switch (command.ToUpperInvariant())
        {
            case "N":
                if (!pager.Next())
                {
                    status = "Already at last page.";
                }
                else
                {
                    moved = true;
                }

                return true;

            case "P":
                if (!pager.Previous())
                {
                    status = "Already at first page.";
                }
                else
                {
                    moved = true;
                }

                return true;

            default:
                return false;
        }
    }

    private static void Render(
        string title,
        string currentDirectory,
        Pager<PathItem> pager,
        bool includeFiles,
        PathPickerMode mode,
        int selectedIndex,
        bool listingTruncated,
        string? statusLine,
        IUiOutput? uiOutput)
    {
        var lines = new List<string>();
        if (!string.IsNullOrWhiteSpace(title))
        {
            lines.Add(title);
            lines.Add(string.Empty);
        }

        lines.Add($"Current: {currentDirectory}");

        var pageItems = pager.GetCurrentPageItems();
        if (pageItems.Count == 0)
        {
            lines.Add("No items.");
        }
        else
        {
            for (var i = 0; i < pageItems.Count; i++)
            {
                var item = pageItems[i];
                var label = item.IsDirectory ? "[D]" : "[F]";
                var prefix = i == selectedIndex ? "> " : string.Empty;
                lines.Add($"{prefix}{i + 1}. {label} {item.Name}");
            }
        }

        if (listingTruncated)
        {
            lines.Add("Listing truncated (showing first 2000 items).");
        }

        lines.Add("U: up, R: root, S: select, Q: quit");

        if (pageItems.Count > 0)
        {
            lines.Add($"Page {pager.CurrentPage}/{pager.TotalPages} ({pager.TotalItems} items) - N: next, P: previous, G: goto");
            if (includeFiles && mode == PathPickerMode.File)
            {
                lines.Add("Select a file, or use S to create/select a file name.");
            }
        }

        if (!string.IsNullOrWhiteSpace(statusLine))
        {
            lines.Add(string.Empty);
            lines.Add(statusLine!);
        }

        RenderLines(uiOutput, lines);
    }

    private static string PromptFileName(IUiInput input, string defaultFileName, IUiOutput? uiOutput)
    {
        var suggestion = string.IsNullOrWhiteSpace(defaultFileName)
            ? "baresync_index.csv"
            : defaultFileName;

        var value = ReadPromptLine(input, $"File name [{suggestion}]: ", uiOutput);
        if (string.IsNullOrWhiteSpace(value))
        {
            return suggestion;
        }

        return value.Trim();
    }

    private static string? ReadPromptLine(IUiInput input, string prompt, IUiOutput? uiOutput)
    {
        if (uiOutput is null)
        {
            UiConsole.Write(prompt);
        }

        return input.ReadLine();
    }

    private static string ResolveStartDirectory(string? startDirectory)
    {
        if (!string.IsNullOrWhiteSpace(startDirectory) && Directory.Exists(startDirectory))
        {
            return startDirectory;
        }

        var current = Environment.CurrentDirectory;
        if (Directory.Exists(current))
        {
            return current;
        }

        return GetDefaultRoot();
    }

    private static string ChooseRoot(string fallback, IUiInput input, IUiOutput? uiOutput)
    {
        if (!OperatingSystem.IsWindows())
        {
            return "/";
        }

        var drives = new List<DriveInfo>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.IsReady)
                {
                    drives.Add(drive);
                }
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (IOException)
            {
            }
        }

        if (drives.Count == 0)
        {
            return fallback;
        }

        if (uiOutput is null)
        {
            UiConsole.WriteLine("Select a drive:");
            for (var i = 0; i < drives.Count; i++)
            {
                UiConsole.WriteLine($"{i + 1}. {drives[i].RootDirectory.FullName}");
            }

            UiConsole.Write("Drive number: ");
        }
        else
        {
            var lines = new List<string> { "Select a drive:" };
            for (var i = 0; i < drives.Count; i++)
            {
                lines.Add($"{i + 1}. {drives[i].RootDirectory.FullName}");
            }

            lines.Add(string.Empty);
            lines.Add("Drive number:");
            RenderLines(uiOutput, lines);
        }

        var inputValue = input.ReadLine();
        if (!int.TryParse(inputValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index))
        {
            return fallback;
        }

        if (index < 1 || index > drives.Count)
        {
            return fallback;
        }

        return drives[index - 1].RootDirectory.FullName;
    }

    private static string GetDefaultRoot()
    {
        if (!OperatingSystem.IsWindows())
        {
            return "/";
        }

        var root = Path.GetPathRoot(Environment.SystemDirectory);
        return string.IsNullOrWhiteSpace(root) ? "C:\\" : root;
    }

    private static DirectoryListingResult LoadPickerItems(
        string directory,
        bool includeFiles,
        CancellationToken cancellationToken,
        IUiOutput? uiOutput,
        out List<PathItem> items)
    {
        items = new List<PathItem>();

        var result = RunDirectoryListing(directory, includeFiles, cancellationToken, uiOutput);
        if (result.Canceled)
        {
            return result;
        }

        result.Directories.Sort((left, right) => StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name));
        result.Files.Sort((left, right) => StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name));

        var loaded = new List<PathItem>(result.Directories.Count + result.Files.Count);
        loaded.AddRange(result.Directories);
        loaded.AddRange(result.Files);

        var parent = Directory.GetParent(directory);
        if (parent is not null)
        {
            loaded.Insert(0, new PathItem("[..]", parent.FullName, true));
        }
        else if (ShouldShowDriveListForPath(directory))
        {
            loaded.Insert(0, new PathItem("[..]", directory, true, isDriveListEntry: true));
        }

        items = loaded;
        return result;
    }

    private static DirectoryListingResult RunDirectoryListing(
        string directory,
        bool includeFiles,
        CancellationToken cancellationToken,
        IUiOutput? uiOutput)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var progress = new ListingProgress();
        var listingTask = Task.Run(
            () => EnumerateDirectoryEntries(directory, includeFiles, MaxListingItems, cts.Token, progress),
            CancellationToken.None);

        _ = listingTask.ContinueWith(
            t => _ = t.Exception,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously);

        var throttle = new PathPickerRefreshThrottle();
        var lastRendered = new ListingRenderSnapshot(int.MinValue, int.MinValue);
        RenderListingProgress(progress.Snapshot(), throttle, ref lastRendered, force: true, uiOutput);

        while (!listingTask.IsCompleted)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                cts.Cancel();
                return DirectoryListingResult.CreateCanceled();
            }

            if (TryReadListingCancelKey())
            {
                cts.Cancel();
                return DirectoryListingResult.CreateCanceled();
            }

            RenderListingProgress(progress.Snapshot(), throttle, ref lastRendered, force: false, uiOutput);
            Thread.Sleep(ListingPollIntervalMs);
        }

        try
        {
            return listingTask.GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
            return DirectoryListingResult.CreateCanceled();
        }
        catch (Exception ex)
        {
            return DirectoryListingResult.FromError(ex);
        }
    }

    private static DirectoryListingResult EnumerateDirectoryEntries(
        string directory,
        bool includeFiles,
        int maxItems,
        CancellationToken cancellationToken,
        IProgress<PathPickerProgressInfo>? progress = null)
    {
        var directories = new List<PathItem>();
        var files = new List<PathItem>();
        var truncated = false;
        string? errorMessage = null;
        var processed = 0;

        if (maxItems <= 0)
        {
            return new DirectoryListingResult(directories, files, truncated: true, canceled: false, errorMessage: null);
        }

        var options = CreateEnumerationOptions();

        try
        {
            foreach (var entry in Directory.EnumerateDirectories(directory, "*", options))
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return new DirectoryListingResult(directories, files, truncated, canceled: true, errorMessage);
                }

                if (processed >= maxItems)
                {
                    truncated = true;
                    return new DirectoryListingResult(directories, files, truncated, canceled: false, errorMessage);
                }

                directories.Add(new PathItem(GetEntryName(entry), entry, true));
                processed++;
                progress?.Report(new PathPickerProgressInfo { Processed = processed, Total = -1 });
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            errorMessage = $"Access denied: {ex.Message}";
        }
        catch (IOException ex)
        {
            errorMessage = $"Failed to read directory: {ex.Message}";
        }

        if (!string.IsNullOrWhiteSpace(errorMessage) || cancellationToken.IsCancellationRequested)
        {
            return new DirectoryListingResult(directories, files, truncated, cancellationToken.IsCancellationRequested, errorMessage);
        }

        if (!includeFiles)
        {
            return new DirectoryListingResult(directories, files, truncated, canceled: false, errorMessage: null);
        }

        try
        {
            foreach (var entry in Directory.EnumerateFiles(directory, "*", options))
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return new DirectoryListingResult(directories, files, truncated, canceled: true, errorMessage: null);
                }

                if (processed >= maxItems)
                {
                    truncated = true;
                    return new DirectoryListingResult(directories, files, truncated, canceled: false, errorMessage: null);
                }

                files.Add(new PathItem(GetEntryName(entry), entry, false));
                processed++;
                progress?.Report(new PathPickerProgressInfo { Processed = processed, Total = -1 });
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            errorMessage = $"Access denied: {ex.Message}";
        }
        catch (IOException ex)
        {
            errorMessage = $"Failed to read directory: {ex.Message}";
        }

        return new DirectoryListingResult(directories, files, truncated, canceled: false, errorMessage);
    }

    private static EnumerationOptions CreateEnumerationOptions()
    {
        return new EnumerationOptions
        {
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint,
            RecurseSubdirectories = false
        };
    }

    private static string GetEntryName(string entry)
    {
        var name = Path.GetFileName(entry);
        return string.IsNullOrWhiteSpace(name) ? entry : name;
    }

    private static bool TryReadListingCancelKey()
    {
        if (UiConsole.IsInputRedirected || !UiConsole.KeyAvailable)
        {
            return false;
        }

        var keyInfo = UiConsole.ReadKey(intercept: true);
        return keyInfo.Key == ConsoleKey.Escape || keyInfo.KeyChar == '0';
    }

    private static void RenderListingProgress(
        PathPickerProgressInfo info,
        PathPickerRefreshThrottle throttle,
        ref ListingRenderSnapshot lastRendered,
        bool force,
        IUiOutput? uiOutput)
    {
        var processed = info.Processed;
        var total = info.Total;

        if (!force && IsListingDuplicate(processed, total, lastRendered))
        {
            return;
        }

        if (!throttle.ShouldRefresh(processed, total, force))
        {
            return;
        }

        var lines = new List<string>
        {
            "** Path Picker **",
            string.Empty,
            $"Operation: {ListingOperationTitle}",
            string.Empty,
            total < 0
                ? $"Progress: Processed {processed}"
                : $"Progress: Processed {processed}/{total}",
            string.Empty,
            "Press ESC to cancel"
        };

        RenderLines(uiOutput, lines);
        lastRendered = new ListingRenderSnapshot(processed, total);
    }

    private static bool IsListingDuplicate(int processed, int total, ListingRenderSnapshot lastRendered)
    {
        return processed == lastRendered.Processed && total == lastRendered.Total;
    }

    private static void RenderLines(IUiOutput? uiOutput, IReadOnlyList<string> lines)
    {
        if (uiOutput is null)
        {
            UiConsole.Clear();
            foreach (var line in lines)
            {
                UiConsole.WriteLine(line);
            }

            return;
        }

        uiOutput.Clear();
        var count = Math.Min(lines.Count, uiOutput.Height);
        for (var i = 0; i < count; i++)
        {
            uiOutput.WriteAt(0, i, Clip(lines[i], uiOutput.Width));
        }
    }

    private static string Clip(string text, int width)
    {
        if (width <= 0)
        {
            return string.Empty;
        }

        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        return text.Length <= width
            ? text
            : text[..width];
    }

    private static bool ShouldShowDriveListForPath(string? directory, bool isWindows)
    {
        if (!isWindows || string.IsNullOrWhiteSpace(directory))
        {
            return false;
        }

        var trimmed = directory.TrimEnd('\\', '/');
        if (trimmed.Length != 2)
        {
            return false;
        }

        if (!char.IsLetter(trimmed[0]) || trimmed[1] != ':')
        {
            return false;
        }

        return directory.Length >= 3 && (directory[2] == '\\' || directory[2] == '/');
    }

    private static bool ShouldShowDriveListForPath(string? directory)
    {
        return ShouldShowDriveListForPath(directory, OperatingSystem.IsWindows());
    }

    private static bool TryLoadDriveListItems(out List<PathItem> items)
    {
        items = new List<PathItem>();
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (!drive.IsReady)
                {
                    continue;
                }

                var root = drive.RootDirectory.FullName;
                items.Add(new PathItem(root, root, true));
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (IOException)
            {
            }
        }

        if (items.Count == 0)
        {
            return false;
        }

        items.Sort((left, right) => StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name));
        return true;
    }

    private static int ClampSelectedIndex(int selectedIndex, int itemCount)
    {
        if (itemCount <= 0)
        {
            return 0;
        }

        if (selectedIndex < 0)
        {
            return 0;
        }

        return selectedIndex >= itemCount ? itemCount - 1 : selectedIndex;
    }

    private static bool IsValidCsvFileName(string fileName)
    {
        if (Path.IsPathRooted(fileName))
        {
            return false;
        }

        if (!fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (fileName.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }

        if (fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return false;
        }

        return fileName.IndexOf(Path.DirectorySeparatorChar) < 0
            && fileName.IndexOf(Path.AltDirectorySeparatorChar) < 0;
    }

    private sealed class ListingProgress : IProgress<PathPickerProgressInfo>
    {
        private PathPickerProgressInfo _latest = new() { Processed = 0, Total = -1 };

        public void Report(PathPickerProgressInfo value)
        {
            if (value is null)
            {
                return;
            }

            Volatile.Write(ref _latest, value);
        }

        public PathPickerProgressInfo Snapshot()
        {
            return Volatile.Read(ref _latest);
        }
    }

    private readonly record struct ListingRenderSnapshot(int Processed, int Total);

    private sealed class DirectoryListingResult
    {
        public DirectoryListingResult(
            List<PathItem> directories,
            List<PathItem> files,
            bool truncated,
            bool canceled,
            string? errorMessage)
        {
            Directories = directories;
            Files = files;
            Truncated = truncated;
            Canceled = canceled;
            ErrorMessage = errorMessage;
        }

        public List<PathItem> Directories { get; }

        public List<PathItem> Files { get; }

        public bool Truncated { get; }

        public bool Canceled { get; }

        public string? ErrorMessage { get; }

        public bool HadError => !string.IsNullOrWhiteSpace(ErrorMessage);

        public static DirectoryListingResult FromError(Exception ex)
        {
            var message = ex?.Message ?? "Failed to read directory.";
            return new DirectoryListingResult(
                new List<PathItem>(),
                new List<PathItem>(),
                truncated: false,
                canceled: false,
                errorMessage: message);
        }

        public static DirectoryListingResult CreateCanceled()
        {
            return new DirectoryListingResult(
                new List<PathItem>(),
                new List<PathItem>(),
                truncated: false,
                canceled: true,
                errorMessage: null);
        }
    }

    private sealed class PathItem
    {
        public PathItem(string name, string fullPath, bool isDirectory, bool isDriveListEntry = false)
        {
            Name = name;
            FullPath = fullPath;
            IsDirectory = isDirectory;
            IsDriveListEntry = isDriveListEntry;
        }

        public string Name { get; }

        public string FullPath { get; }

        public bool IsDirectory { get; }

        public bool IsDriveListEntry { get; }
    }
}

namespace Bare.Infrastructure.UI.Pickers;

public sealed class PathPickerOptions
{
    public string Title { get; init; } = string.Empty;

    public string InitialPath { get; init; } = string.Empty;

    public string Filter { get; init; } = "*.*";

    public PathPickerMode Mode { get; init; }

    public string? DefaultFileName { get; init; }

    public Func<string, bool>? ValidateSelection { get; init; }

    public Func<bool>? IsInputRedirected { get; init; }

    public CancellationToken CancellationToken { get; init; } = CancellationToken.None;
}

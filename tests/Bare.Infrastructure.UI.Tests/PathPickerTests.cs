using Bare.Infrastructure.UI.Pickers;
using Bare.Primitive.UI;

namespace Bare.Infrastructure.UI.Tests;

public sealed class PathPickerTests
{
    [Fact]
    public void Run_DirectoryMode_SelectCurrentDirectory_ReturnsAcceptedPath()
    {
        var root = CreateTempDirectory();
        try
        {
            var result = PathPicker.Run(
                new PathPickerOptions
                {
                    Title = "Pick directory",
                    InitialPath = root,
                    Mode = PathPickerMode.Directory,
                    IsInputRedirected = () => true
                },
                uiInput: new ScriptedUiInput(new[] { "S" }),
                uiKeyInput: new ScriptedUiKeyInput(Array.Empty<ConsoleKeyInfo>()),
                uiOutput: new InMemoryUiOutput(120, 30));

            Assert.True(result.Accepted);
            Assert.Equal(root, result.Path);
            Assert.False(result.Canceled);
        }
        finally
        {
            TryDeleteDirectory(root);
        }
    }

    [Fact]
    public void Run_FileMode_SelectWithPromptedFileName_ReturnsAcceptedPath()
    {
        var root = CreateTempDirectory();
        try
        {
            var result = PathPicker.Run(
                new PathPickerOptions
                {
                    Title = "Pick file",
                    InitialPath = root,
                    Mode = PathPickerMode.File,
                    DefaultFileName = "index.csv",
                    IsInputRedirected = () => true
                },
                uiInput: new ScriptedUiInput(new[] { "S", "report.csv" }),
                uiKeyInput: new ScriptedUiKeyInput(Array.Empty<ConsoleKeyInfo>()),
                uiOutput: new InMemoryUiOutput(120, 30));

            Assert.True(result.Accepted);
            Assert.Equal(Path.Combine(root, "report.csv"), result.Path);
            Assert.False(result.Canceled);
        }
        finally
        {
            TryDeleteDirectory(root);
        }
    }

    [Fact]
    public void Run_LineInput_Q_ReturnsCanceled()
    {
        var root = CreateTempDirectory();
        try
        {
            var result = PathPicker.Run(
                new PathPickerOptions
                {
                    InitialPath = root,
                    Mode = PathPickerMode.Directory,
                    IsInputRedirected = () => true
                },
                uiInput: new ScriptedUiInput(new[] { "Q" }),
                uiKeyInput: new ScriptedUiKeyInput(Array.Empty<ConsoleKeyInfo>()),
                uiOutput: new InMemoryUiOutput(120, 30));

            Assert.True(result.Canceled);
            Assert.False(result.Accepted);
        }
        finally
        {
            TryDeleteDirectory(root);
        }
    }

    private static string CreateTempDirectory()
    {
        var root = Path.Combine(Path.GetTempPath(), $"BareInfraUiPathPicker_{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        return root;
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch
        {
        }
    }
}

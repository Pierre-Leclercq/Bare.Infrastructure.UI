namespace Bare.Infrastructure.UI.Pickers;

internal sealed class PathPickerProgressInfo
{
    public int Processed { get; init; }

    public int Total { get; init; } = -1;
}

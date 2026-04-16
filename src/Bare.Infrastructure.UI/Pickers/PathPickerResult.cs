namespace Bare.Infrastructure.UI.Pickers;

public sealed class PathPickerResult
{
    public bool Accepted { get; init; }

    public bool Canceled { get; init; }

    public string? Path { get; init; }

    public string? ErrorMessage { get; init; }
}

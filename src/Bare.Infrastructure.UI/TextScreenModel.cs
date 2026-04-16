namespace Bare.Infrastructure.UI;

public sealed class TextScreenModel
{
    public string Header { get; init; } = string.Empty;
    public List<string> BodyLines { get; init; } = [];
    public List<string> FooterLines { get; init; } = [];
}

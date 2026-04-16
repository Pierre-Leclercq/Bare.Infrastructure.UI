using Bare.Infrastructure.Controls;
using Bare.Primitive.UI;

namespace Bare.Infrastructure.UI;

public sealed class SelectionMenu
{
    public int ReadSelection(IUiOutput output, IUiInput input, string title, IReadOnlyList<string> options)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(options);

        if (options.Count == 0)
        {
            throw new ArgumentException("At least one option is required.", nameof(options));
        }

        if (output.Width <= 0 || output.Height <= 0)
        {
            return -1;
        }

        RenderMenu(output, title, options);

        var raw = input.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(raw))
        {
            return -1;
        }

        int selected;
        if (raw.Length == 1 && MenuDigitParser.TryMap(raw[0], 1, options.Count, out var oneDigitSelection))
        {
            selected = oneDigitSelection;
        }
        else if (!int.TryParse(raw, out selected))
        {
            return -1;
        }

        if (selected < 1 || selected > options.Count)
        {
            return -1;
        }

        return selected - 1;
    }

    public int ReadSelection(IUiOutput output, IUiKeyInput keyInput, string title, IReadOnlyList<string> options)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(keyInput);
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(options);

        if (options.Count == 0)
        {
            throw new ArgumentException("At least one option is required.", nameof(options));
        }

        if (output.Width <= 0 || output.Height <= 0)
        {
            return -1;
        }

        RenderMenu(output, title, options);

        if (!keyInput.TryReadKey(out var keyInfo, intercept: true))
        {
            return -1;
        }

        if (keyInfo.Key is ConsoleKey.Escape)
        {
            return -1;
        }

        if (!MenuDigitParser.TryMap(keyInfo.KeyChar, 1, options.Count, out var selected))
        {
            return -1;
        }

        return selected - 1;
    }

    private static void RenderMenu(IUiOutput output, string title, IReadOnlyList<string> options)
    {
        var surfaceHeight = Math.Max(1, Math.Min(output.Height - 1, options.Count + 2));
        var surface = new TextSurface(output.Width, surfaceHeight);

        surface.Fill(' ');
        surface.SetText(0, 0, title);

        for (var i = 0; i < options.Count && i + 1 < surfaceHeight; i++)
        {
            surface.SetText(0, i + 1, $"{i + 1}. {options[i]}");
        }

        output.Clear();
        surface.RenderTo(output);

        if (surfaceHeight < output.Height)
        {
            output.WriteAt(0, surfaceHeight, "Choix: ");
        }
    }
}

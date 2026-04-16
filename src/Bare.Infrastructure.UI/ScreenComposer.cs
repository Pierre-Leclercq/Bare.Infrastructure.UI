using Bare.Primitive.UI;

namespace Bare.Infrastructure.UI;

public static class ScreenComposer
{
    public static void Render(ITextScreen screen, IUiOutput output)
    {
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(output);

        if (screen.ShouldClearBeforeRender)
        {
            output.Clear();
        }

        var model = screen.Build();

        output.WriteAt(0, 0, model.Header);

        var row = 2;
        foreach (var line in model.BodyLines)
        {
            output.WriteAt(0, row, line);
            row++;
        }

        row++;

        foreach (var line in model.FooterLines)
        {
            output.WriteAt(0, row, line);
            row++;
        }
    }

    public static void RenderToSurface(ITextScreen screen, InMemoryUiOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);
        Render(screen, output);
    }
}

using Bare.Primitive.UI;

namespace Bare.Infrastructure.UI.Tests;

public class ScreenComposerTests
{
    private sealed class FakeScreen(bool shouldClearBeforeRender, TextScreenModel model) : ITextScreen
    {
        public bool ShouldClearBeforeRender { get; } = shouldClearBeforeRender;

        public TextScreenModel Build() => model;
    }

    private sealed class FakeOutput(int width, int height) : IUiOutput
    {
        public int Width { get; } = width;
        public int Height { get; } = height;
        public bool Cleared { get; private set; }
        public List<(int Left, int Top, string Text)> Writes { get; } = [];

        public void Clear()
        {
            Cleared = true;
        }

        public void WriteAt(int left, int top, string text)
        {
            Writes.Add((left, top, text));
        }
    }

    [Fact]
    public void Render_Clears_Output_When_Requested()
    {
        var screen = new FakeScreen(true, new TextScreenModel { Header = "H" });
        var output = new FakeOutput(80, 25);

        ScreenComposer.Render(screen, output);

        Assert.True(output.Cleared);
    }

    [Fact]
    public void Render_Writes_Header_Body_And_Footer_In_Order()
    {
        var screen = new FakeScreen(false, new TextScreenModel
        {
            Header = "Header",
            BodyLines = ["B1", "B2"],
            FooterLines = ["F1"]
        });

        var output = new FakeOutput(80, 25);

        ScreenComposer.Render(screen, output);

        Assert.Equal((0, 0, "Header"), output.Writes[0]);
        Assert.Equal((0, 2, "B1"), output.Writes[1]);
        Assert.Equal((0, 3, "B2"), output.Writes[2]);
        Assert.Equal((0, 5, "F1"), output.Writes[3]);
    }

    [Fact]
    public void RenderToSurface_Writes_Content_To_InMemory_Output()
    {
        var screen = new FakeScreen(false, new TextScreenModel
        {
            Header = "Header",
            BodyLines = ["Body"],
            FooterLines = ["Footer"]
        });

        var output = new InMemoryUiOutput(12, 8);

        ScreenComposer.RenderToSurface(screen, output);

        Assert.Equal("Header      ", output.GetLine(0));
        Assert.Equal("Body        ", output.GetLine(2));
        Assert.Equal("Footer      ", output.GetLine(4));
    }
}

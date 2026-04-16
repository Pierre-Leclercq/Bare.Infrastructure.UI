using Bare.Primitive.UI;

namespace Bare.Infrastructure.UI.Tests;

public class SelectionMenuTests
{
    [Fact]
    public void ReadSelection_Returns_Selected_Index_When_Input_Is_Valid()
    {
        var output = new FakeOutput(80, 25);
        var input = new FakeInput("2");
        var sut = new SelectionMenu();

        var result = sut.ReadSelection(output, input, "Titre", ["A", "B", "C"]);

        Assert.Equal(1, result);
    }

    [Fact]
    public void ReadSelection_Returns_MinusOne_When_Input_Is_Invalid()
    {
        var output = new FakeOutput(80, 25);
        var input = new FakeInput("x");
        var sut = new SelectionMenu();

        var result = sut.ReadSelection(output, input, "Titre", ["A", "B"]);

        Assert.Equal(-1, result);
    }

    [Fact]
    public void ReadSelection_Returns_MinusOne_When_Input_Is_Empty()
    {
        var output = new FakeOutput(80, 25);
        var input = new FakeInput("   ");
        var sut = new SelectionMenu();

        var result = sut.ReadSelection(output, input, "Titre", ["A", "B"]);

        Assert.Equal(-1, result);
    }

    [Fact]
    public void ReadSelection_Uses_Single_Digit_Parser()
    {
        var output = new FakeOutput(80, 25);
        var input = new FakeInput("3");
        var sut = new SelectionMenu();

        var result = sut.ReadSelection(output, input, "Titre", ["A", "B", "C"]);

        Assert.Equal(2, result);
    }

    [Fact]
    public void ReadSelection_Returns_MinusOne_When_Choice_Out_Of_Range()
    {
        var output = new FakeOutput(80, 25);
        var input = new FakeInput("9");
        var sut = new SelectionMenu();

        var result = sut.ReadSelection(output, input, "Titre", ["A", "B", "C"]);

        Assert.Equal(-1, result);
    }

    [Fact]
    public void ReadSelection_KeyInput_Returns_Selected_Index_When_Key_Is_Valid()
    {
        var output = new FakeOutput(80, 25);
        var keyInput = new FakeKeyInput(new ConsoleKeyInfo('2', ConsoleKey.D2, false, false, false));
        var sut = new SelectionMenu();

        var result = sut.ReadSelection(output, keyInput, "Titre", ["A", "B", "C"]);

        Assert.Equal(1, result);
    }

    [Fact]
    public void ReadSelection_KeyInput_Returns_MinusOne_When_Escape_Is_Pressed()
    {
        var output = new FakeOutput(80, 25);
        var keyInput = new FakeKeyInput(new ConsoleKeyInfo('\u001b', ConsoleKey.Escape, false, false, false));
        var sut = new SelectionMenu();

        var result = sut.ReadSelection(output, keyInput, "Titre", ["A", "B", "C"]);

        Assert.Equal(-1, result);
    }

    [Fact]
    public void ReadSelection_KeyInput_Returns_MinusOne_When_No_Key_Available()
    {
        var output = new FakeOutput(80, 25);
        var keyInput = new FakeKeyInput();
        var sut = new SelectionMenu();

        var result = sut.ReadSelection(output, keyInput, "Titre", ["A", "B", "C"]);

        Assert.Equal(-1, result);
    }

    private sealed class FakeInput(string? value) : IUiInput
    {
        public string? ReadLine() => value;
    }

    private sealed class FakeOutput(int width, int height) : IUiOutput
    {
        public int Width { get; } = width;
        public int Height { get; } = height;

        public List<(int Left, int Top, string Text)> Writes { get; } = [];

        public void Clear()
        {
            Writes.Clear();
        }

        public void WriteAt(int left, int top, string text)
        {
            Writes.Add((left, top, text));
        }
    }

    private sealed class FakeKeyInput(params ConsoleKeyInfo[] keys) : IUiKeyInput
    {
        private readonly Queue<ConsoleKeyInfo> _keys = new(keys);

        public bool TryReadKey(out ConsoleKeyInfo keyInfo, bool intercept = true)
        {
            if (_keys.Count == 0)
            {
                keyInfo = default;
                return false;
            }

            keyInfo = _keys.Dequeue();
            return true;
        }
    }
}

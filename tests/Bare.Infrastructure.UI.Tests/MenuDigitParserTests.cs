namespace Bare.Infrastructure.UI.Tests;

public class MenuDigitParserTests
{
    [Theory]
    [InlineData('0', 0, 3, 0)]
    [InlineData('2', 0, 3, 2)]
    [InlineData('5', 1, 7, 5)]
    public void TryMap_Accepts_Digits_In_Range(char keyChar, int min, int max, int expected)
    {
        Assert.True(MenuDigitParser.TryMap(keyChar, min, max, out var selection));
        Assert.Equal(expected, selection);
    }

    [Theory]
    [InlineData('a', 0, 9)]
    [InlineData('0', 1, 9)]
    [InlineData('9', 0, 8)]
    public void TryMap_Rejects_Invalid_Input(char keyChar, int min, int max)
    {
        Assert.False(MenuDigitParser.TryMap(keyChar, min, max, out var selection));
        Assert.Equal(0, selection);
    }

    [Fact]
    public void TryMap_Escape_Maps_To_Zero_When_Allowed()
    {
        Assert.True(MenuDigitParser.TryMap('\u001b', 0, 5, out var selection));
        Assert.Equal(0, selection);
    }

    [Fact]
    public void TryMap_Escape_Is_Rejected_When_Min_Is_Greater_Than_Zero()
    {
        Assert.False(MenuDigitParser.TryMap('\u001b', 1, 5, out var selection));
        Assert.Equal(0, selection);
    }
}

namespace Bare.Infrastructure.UI;

public static class MenuDigitParser
{
    public static bool TryMap(char keyChar, int min, int max, out int selection)
    {
        selection = 0;

        if (keyChar == '\u001b')
        {
            return min == 0;
        }

        if (keyChar < '0' || keyChar > '9')
        {
            return false;
        }

        var value = keyChar - '0';
        if (value < min || value > max)
        {
            return false;
        }

        selection = value;
        return true;
    }
}

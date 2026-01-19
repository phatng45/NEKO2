using Watermelon.JellyMerge;

public static class Extensions
{
    public static bool IsColor(this ColorId color)
    {
        return (int)color >= (int)ColorId.Color1 && (int)color <= (int)ColorId.Color64;
    }

    public static bool IsSpaceOr(this ColorId color, ColorId spaceOr)
    {
        return color == ColorId.None || color == spaceOr;
    }
}
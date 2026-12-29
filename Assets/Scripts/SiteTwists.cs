using System;

/// <summary>Special rules for a building site. Several can be active at once.</summary>
[Flags]
public enum Twist
{
    None = 0,
    ShiftingSands = 1,  // blocks come from either side
    Khamaseen = 2,      // the block speeds up and slows down
    Hourglass = 4,      // limited passes before the block falls
    Mirage = 8          // the block vanishes for part of its path
}

/// <summary>
/// Decides which twists each pyramid uses: one new twist at a time, then pairs,
/// then the full Curse on every odd pyramid with an easier pair in between.
/// </summary>
public static class SiteTwists
{
    // The hardest mix. Mirage stays out: playtests found it unfair with two other twists.
    private const Twist Curse = Twist.ShiftingSands | Twist.Khamaseen | Twist.Hourglass;

    private static readonly Twist[] Introductions =
    {
        Twist.None, Twist.ShiftingSands, Twist.Khamaseen, Twist.Hourglass, Twist.Mirage,
        Twist.Khamaseen | Twist.Hourglass // the two favourites together
    };

    // Khamaseen with Mirage is left out here because it is too hard as a pair.
    private static readonly Twist[] Pairs =
    {
        Twist.ShiftingSands | Twist.Khamaseen,
        Twist.ShiftingSands | Twist.Hourglass,
        Twist.ShiftingSands | Twist.Mirage,
        Twist.Khamaseen | Twist.Hourglass,
        Twist.Hourglass | Twist.Mirage
    };

    // Used between Curses. Hourglass with Mirage is too hard with only two passes.
    private static readonly Twist[] LatePairs =
    {
        Twist.ShiftingSands | Twist.Khamaseen,
        Twist.ShiftingSands | Twist.Hourglass,
        Twist.ShiftingSands | Twist.Mirage,
        Twist.Khamaseen | Twist.Hourglass
    };

    /// <param name="roll">Any random whole number, zero or above.</param>
    public static Twist ForPyramid(int number, Twist previous, int roll)
    {
        if (number <= Introductions.Length) return Introductions[number - 1];
        if (number <= 8) return Pick(Pairs, previous, roll);
        if (number % 2 == 1) return Curse;
        return Pick(LatePairs, previous, roll);
    }

    // Never repeats the previous mix.
    private static Twist Pick(Twist[] options, Twist previous, int roll)
    {
        int index = roll % options.Length;
        if (options[index] == previous) index = (index + 1) % options.Length;
        return options[index];
    }

    public static string Title(Twist twist)
    {
        if (twist == Twist.None) return "";
        if (twist == Curse) return "Curse of the Pharaohs";

        string title = "";
        title = Append(title, twist, Twist.ShiftingSands, "Shifting Sands");
        title = Append(title, twist, Twist.Khamaseen, "Khamaseen");
        title = Append(title, twist, Twist.Hourglass, "Hourglass");
        title = Append(title, twist, Twist.Mirage, "Mirage");
        return title;
    }

    public static string Hint(Twist twist)
    {
        switch (twist)
        {
            case Twist.None: return "";
            case Twist.ShiftingSands: return "Blocks come from both sides";
            case Twist.Khamaseen: return "The wind changes the speed";
            case Twist.Hourglass: return "Drop before it turns red";
            case Twist.Mirage: return "Trust your timing";
            case Curse: return "Everything at once. Good luck!";
            default: return "Stay sharp!";
        }
    }

    private static string Append(string title, Twist active, Twist flag, string name)
    {
        if ((active & flag) == 0) return title;
        return title.Length == 0 ? name : title + " + " + name;
    }
}

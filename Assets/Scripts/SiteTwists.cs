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

/// <summary>Decides which twists each pyramid uses: one new twist at a time, then mixes.</summary>
public static class SiteTwists
{
    private const Twist All = Twist.ShiftingSands | Twist.Khamaseen | Twist.Hourglass | Twist.Mirage;

    private static readonly Twist[] Introductions =
    {
        Twist.None, Twist.ShiftingSands, Twist.Khamaseen, Twist.Hourglass, Twist.Mirage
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

    private static readonly Twist[] Triples =
    {
        Twist.ShiftingSands | Twist.Khamaseen | Twist.Hourglass,
        Twist.ShiftingSands | Twist.Hourglass | Twist.Mirage
    };

    /// <param name="roll">Any random whole number, zero or above.</param>
    public static Twist ForPyramid(int number, Twist previous, int roll)
    {
        if (number <= Introductions.Length) return Introductions[number - 1];
        if (number <= 8) return Pick(Pairs, previous, roll);
        if (number <= 11) return Pick(Triples, previous, roll);
        return All;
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
        if (twist == All) return "Curse of the Pharaohs";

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
            default: return "Stay sharp!";
        }
    }

    private static string Append(string title, Twist active, Twist flag, string name)
    {
        if ((active & flag) == 0) return title;
        return title.Length == 0 ? name : title + " + " + name;
    }
}

using System;
using UnityEngine;

public enum GoalKind { PerfectDrops, Pyramids, PerfectCapstones, Streak, ReachPyramid }

/// <summary>One goal per calendar day. The date picks it, so it needs no server.</summary>
public static class DailyGoal
{
    public const int Reward = 40;

    private const string DayKey = "GoalDay";
    private const string ProgressKey = "GoalProgress";
    private const string DoneKey = "GoalDone";

    // Three difficulty steps for each kind, in the same order as GoalKind.
    private static readonly int[][] Targets =
    {
        new[] { 15, 20, 25 },
        new[] { 4, 5, 6 },
        new[] { 2, 3, 3 },
        new[] { 3, 4, 4 },
        new[] { 3, 4, 4 }
    };

    public static GoalKind Kind { get; private set; }
    public static int Target { get; private set; }
    public static int Progress { get; private set; }
    public static bool Done { get; private set; }

    /// <summary>Loads today's goal. Safe to call often, and it also handles midnight.</summary>
    public static void Refresh()
    {
        Load((DateTime.Now.Date - new DateTime(2026, 1, 1)).Days);
    }

    public static void Load(int day)
    {
        int safeDay = Math.Max(0, day); // in case the phone's clock is wrong
        int kind = safeDay % Targets.Length;
        Kind = (GoalKind)kind;
        Target = Targets[kind][safeDay / Targets.Length % 3];

        if (PlayerPrefs.GetInt(DayKey, -1) != safeDay)
        {
            PlayerPrefs.SetInt(DayKey, safeDay);
            PlayerPrefs.SetInt(ProgressKey, 0);
            PlayerPrefs.SetInt(DoneKey, 0);
        }

        Progress = PlayerPrefs.GetInt(ProgressKey, 0);
        Done = PlayerPrefs.GetInt(DoneKey, 0) == 1;
    }

    /// <summary>For goals that add up over the day. Returns true at the moment the goal is finished.</summary>
    public static bool Add(GoalKind kind)
    {
        return kind == Kind && SetProgress(Progress + 1);
    }

    /// <summary>For goals that need one good moment, like a streak.</summary>
    public static bool Reach(GoalKind kind, int value)
    {
        return kind == Kind && value > Progress && SetProgress(value);
    }

    private static bool SetProgress(int value)
    {
        if (Done) return false;

        Progress = Math.Min(value, Target);
        Done = Progress >= Target;
        PlayerPrefs.SetInt(ProgressKey, Progress);
        PlayerPrefs.SetInt(DoneKey, Done ? 1 : 0);
        if (Done) PlayerProgress.AddCoins(Reward);
        return Done;
    }

    public static string Describe()
    {
        switch (Kind)
        {
            case GoalKind.PerfectDrops: return "Land " + Target + " perfect drops";
            case GoalKind.Pyramids: return "Finish " + Target + " pyramids";
            case GoalKind.PerfectCapstones: return "Place " + Target + " perfect capstones";
            case GoalKind.Streak: return "Get " + Target + " perfects in a row";
            default: return "Reach pyramid " + Target;
        }
    }
}

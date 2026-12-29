using UnityEngine;

/// <summary>Watches the game and moves the daily goal forward. StackGame adds this for you.</summary>
[RequireComponent(typeof(StackGame))]
public class GoalTracker : MonoBehaviour
{
    private const float NoticeSeconds = 2.5f;

    private StackGame game;
    private float noticeUntil = -1f;

    /// <summary>True for a moment after today's goal is finished.</summary>
    public bool ShowNotice { get { return Time.unscaledTime < noticeUntil; } }

    private void Awake()
    {
        game = GetComponent<StackGame>();
        DailyGoal.Refresh();
    }

    private void OnEnable()
    {
        game.Dropped += OnDropped;
        game.SiteStarted += OnSiteStarted;
    }

    private void OnDisable()
    {
        game.Dropped -= OnDropped;
        game.SiteStarted -= OnSiteStarted;
    }

    private void OnSiteStarted(SiteTheme theme, Transform site)
    {
        DailyGoal.Refresh();
        Check(DailyGoal.Reach(GoalKind.ReachPyramid, game.PyramidNumber));
    }

    private void OnDropped(DropKind kind, Transform block)
    {
        bool capstone = kind == DropKind.Capstone;
        bool perfect = kind == DropKind.Perfect || (capstone && game.Combo > 0);

        if (capstone) Check(DailyGoal.Add(GoalKind.Pyramids));
        if (!perfect) return;

        Check(DailyGoal.Add(GoalKind.PerfectDrops));
        Check(DailyGoal.Reach(GoalKind.Streak, game.Combo));
        if (capstone) Check(DailyGoal.Add(GoalKind.PerfectCapstones));
    }

    private void Check(bool finishedNow)
    {
        if (finishedNow) noticeUntil = Time.unscaledTime + NoticeSeconds;
    }
}

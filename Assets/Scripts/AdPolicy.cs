/// <summary>Decides when a full-screen ad is fair. It has no ad code, so it is easy to test and tune.</summary>
public class AdPolicy
{
    private const int FreeRuns = 3;             // a new player's first runs never show one
    private const int RunsBetweenAds = 3;
    private const float SecondsBetweenAds = 120f;

    private readonly bool everyRun;
    private int runsSinceAd;
    private float lastAdTime = -1000f;

    /// <summary>Every run ever finished on this device.</summary>
    public int TotalRuns { get; private set; }

    /// <param name="everyRun">For testing: ignore the limits and allow an ad after every run.</param>
    public AdPolicy(int totalRuns, bool everyRun = false)
    {
        this.everyRun = everyRun;
        TotalRuns = totalRuns;
    }

    public void RunFinished()
    {
        TotalRuns++;
        runsSinceAd++;
    }

    public bool IsDue(float now)
    {
        return everyRun || TotalRuns > FreeRuns && runsSinceAd >= RunsBetweenAds && now - lastAdTime >= SecondsBetweenAds;
    }

    /// <summary>Readable state for the log.</summary>
    public string Describe(float now)
    {
        return "run " + TotalRuns + " (needs more than " + FreeRuns + "), "
            + runsSinceAd + " of " + RunsBetweenAds + " runs since the last ad, "
            + (int)System.Math.Min(now - lastAdTime, 999f) + " of " + (int)SecondsBetweenAds + " seconds";
    }

    /// <summary>Rewarded ads count too, so nobody gets two ads in a row.</summary>
    public void AdShown(float now)
    {
        runsSinceAd = 0;
        lastAdTime = now;
    }
}

using UnityEngine;

/// <summary>
/// AdMob ad unit IDs. Google's test IDs are used until UseTestAds is false,
/// and always in the Editor and in development builds.
/// Clicking your own real ads can get an AdMob account suspended, so change this only for the store build.
/// </summary>
public static class AdIds
{
    public static readonly bool UseTestAds = true;

    // Paste the ad unit IDs from AdMob here. They contain a slash: ca-app-pub-.../...
    private const string AndroidRewarded = "ca-app-pub-8028638894871650/2695050594";
    private const string AndroidInterstitial = "ca-app-pub-8028638894871650/1737192148";
    private const string IosRewarded = "";
    private const string IosInterstitial = "";

#if UNITY_IOS
    public static string Rewarded { get { return Pick(IosRewarded, "ca-app-pub-3940256099942544/1712485313"); } }
    public static string Interstitial { get { return Pick(IosInterstitial, "ca-app-pub-3940256099942544/4411468910"); } }
#else
    public static string Rewarded { get { return Pick(AndroidRewarded, "ca-app-pub-3940256099942544/5224354917"); } }
    public static string Interstitial { get { return Pick(AndroidInterstitial, "ca-app-pub-3940256099942544/1033173712"); } }
#endif

    private static string Pick(string real, string test)
    {
        bool testing = UseTestAds || Debug.isDebugBuild || Application.isEditor;
        return testing || real.Length == 0 ? test : real;
    }
}

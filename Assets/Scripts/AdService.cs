using System;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

/// <summary>
/// The only script that talks to AdMob. StackGame adds it for you.
/// It asks for consent first, keeps one ad of each kind ready, and always calls back,
/// so the game never gets stuck when an ad fails or there is no internet.
/// </summary>
public class AdService : MonoBehaviour
{
    private const string TotalRunsKey = "TotalRuns";
    private const float AdLifetime = 3300f;        // Google's ads expire after an hour
    private const float RewardGrace = 0.3f;        // the reward can arrive just after the ad closes

    private AdPolicy policy;
    private bool started;

    private RewardedAd rewarded;
    private InterstitialAd interstitial;
    private Slot rewardedSlot = new Slot();
    private Slot interstitialSlot = new Slot();

    private bool earned;
    private float finishAt = -1f;
    private Action<bool> onRewardedDone;
    private Action<bool> onInterstitialDone;
    private readonly Queue<Action> waiting = new Queue<Action>();

    // Loading state for one kind of ad. Failed loads wait longer each time.
    private class Slot
    {
        public bool Loading;
        public float LoadedAt;
        public float NextTry;
        public int Failures;

        public void Failed(float now)
        {
            Loading = false;
            Failures++;
            NextTry = now + Mathf.Min(10f * Mathf.Pow(2f, Failures - 1), 300f);
        }

        public void Succeeded(float now)
        {
            Loading = false;
            Failures = 0;
            LoadedAt = now;
        }
    }

    /// <summary>True while an ad covers the game.</summary>
    public bool IsShowing { get { return onRewardedDone != null || onInterstitialDone != null; } }

    public bool RewardedReady { get { return !IsShowing && rewarded != null && rewarded.CanShowAd(); } }

    /// <summary>True where the law gives players a way to change their ad choices later.</summary>
    public bool NeedsPrivacyButton { get; private set; }

    private static float Now { get { return Time.realtimeSinceStartup; } }

    private void Awake()
    {
        // A development build with test ads shows a full-screen ad after every run, to make testing quick.
        bool everyRun = AdIds.UseTestAds && Debug.isDebugBuild && !Application.isEditor;
        policy = new AdPolicy(PlayerPrefs.GetInt(TotalRunsKey, 0), everyRun);
    }

    // ---------- Consent, then start ----------

    private void Start()
    {
        Debug.Log("[Ads] Checking consent.");
        ConsentInformation.Update(new ConsentRequestParameters(), updateError => OnMainThread(() =>
        {
            if (updateError != null)
            {
                Debug.LogWarning("[Ads] Consent check failed: " + updateError.Message);
                StartAds();
                return;
            }

            // Shows a form only where one is needed, for example in Europe.
            ConsentForm.LoadAndShowConsentFormIfRequired(formError => OnMainThread(() =>
            {
                if (formError != null) Debug.LogWarning("[Ads] Consent form failed: " + formError.Message);
                StartAds();
            }));
        }));
    }

    private void StartAds()
    {
        NeedsPrivacyButton = ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
        if (started) return;

        if (!ConsentInformation.CanRequestAds())
        {
            Debug.LogWarning("[Ads] Not started: consent is missing. Check the message under Privacy & messaging in AdMob.");
            return;
        }

        started = true;
        Debug.Log("[Ads] Starting" + (AdIds.UseTestAds ? " with test ads." : "."));

        MobileAds.SetiOSAppPauseOnBackground(true); // Android already pauses the game behind an ad
        MobileAds.SetRequestConfiguration(new RequestConfiguration { MaxAdContentRating = MaxAdContentRating.PG });
        MobileAds.Initialize(status => OnMainThread(() =>
        {
            LoadRewarded();
            LoadInterstitial();
        }));
    }

    public void ShowPrivacyChoices()
    {
        ConsentForm.ShowPrivacyOptionsForm(error => OnMainThread(() =>
        {
            if (error != null) Debug.LogWarning("[Ads] Privacy form failed: " + error.Message);
            StartAds();
        }));
    }

    private void Update()
    {
        RunWaiting();
        if (finishAt >= 0f && Now >= finishAt) FinishRewarded();
        if (!started || IsShowing) return;

        if (IsStale(rewarded != null, rewardedSlot)) LoadRewarded();
        if (IsStale(interstitial != null, interstitialSlot)) LoadInterstitial();
    }

    private static bool IsStale(bool hasAd, Slot slot)
    {
        if (slot.Loading) return false;
        if (hasAd) return Now - slot.LoadedAt > AdLifetime;
        return slot.NextTry > 0f && Now >= slot.NextTry;
    }

    // ---------- Rewarded ad ----------

    private void LoadRewarded()
    {
        if (rewarded != null) rewarded.Destroy();
        rewarded = null;
        rewardedSlot.Loading = true;

        RewardedAd.Load(AdIds.Rewarded, new AdRequest(), (ad, error) => OnMainThread(() =>
        {
            if (error != null || ad == null)
            {
                rewardedSlot.Failed(Now);
                Debug.LogWarning("[Ads] Rewarded ad did not load: " + error);
                return;
            }

            rewardedSlot.Succeeded(Now);
            rewarded = ad;
            Debug.Log("[Ads] Rewarded ad ready.");
            ad.OnAdFullScreenContentClosed += () => OnMainThread(() => finishAt = Now + RewardGrace);
            ad.OnAdFullScreenContentFailed += failure => OnMainThread(() => finishAt = Now);
        }));
    }

    /// <summary>Calls back exactly once, with true only if the player earned the reward.</summary>
    public void ShowRewarded(Action<bool> done)
    {
        if (!RewardedReady)
        {
            done(false);
            return;
        }

        earned = false;
        finishAt = -1f;
        onRewardedDone = done;
        rewarded.Show(reward => OnMainThread(() => earned = true));
    }

    private void FinishRewarded()
    {
        finishAt = -1f;
        Action<bool> done = onRewardedDone;
        onRewardedDone = null;
        if (earned) policy.AdShown(Now);
        LoadRewarded();
        if (done != null) done(earned);
    }

    // ---------- Full-screen ad between runs ----------

    private void LoadInterstitial()
    {
        if (interstitial != null) interstitial.Destroy();
        interstitial = null;
        interstitialSlot.Loading = true;

        InterstitialAd.Load(AdIds.Interstitial, new AdRequest(), (ad, error) => OnMainThread(() =>
        {
            if (error != null || ad == null)
            {
                interstitialSlot.Failed(Now);
                Debug.LogWarning("[Ads] Full-screen ad did not load: " + error);
                return;
            }

            interstitialSlot.Succeeded(Now);
            interstitial = ad;
            Debug.Log("[Ads] Full-screen ad ready.");
            ad.OnAdFullScreenContentClosed += () => OnMainThread(() => FinishInterstitial(true));
            ad.OnAdFullScreenContentFailed += failure => OnMainThread(() => FinishInterstitial(false));
        }));
    }

    /// <summary>
    /// Call when the player leaves the game over screen. Shows an ad only if one is due and ready.
    /// Calls back exactly once, with true if an ad was shown.
    /// </summary>
    public void RunFinished(Action<bool> done)
    {
        policy.RunFinished();
        PlayerPrefs.SetInt(TotalRunsKey, policy.TotalRuns);
        PlayerPrefs.Save();

        bool canShow = !IsShowing && interstitial != null && interstitial.CanShowAd();
        if (!canShow || !policy.IsDue(Now))
        {
            Debug.Log("[Ads] No full-screen ad: " + (canShow ? "not due yet, " : "not loaded, ") + policy.Describe(Now) + ".");
            done(false);
            return;
        }

        onInterstitialDone = done;
        interstitial.Show();
    }

    private void FinishInterstitial(bool shown)
    {
        Action<bool> done = onInterstitialDone;
        onInterstitialDone = null;
        if (shown) policy.AdShown(Now);
        LoadInterstitial();
        if (done != null) done(shown);
    }

    // ---------- Helpers ----------

    private void OnDestroy()
    {
        if (rewarded != null) rewarded.Destroy();
        if (interstitial != null) interstitial.Destroy();
    }

    // AdMob can call back on another thread, but Unity objects may only be touched on the main one.
    // So callbacks wait here until the next Update. This is our own queue because the plugin's
    // version starts only after MobileAds.Initialize, which is too late for the consent step.
    private void OnMainThread(Action action)
    {
        lock (waiting) waiting.Enqueue(action);
    }

    private void RunWaiting()
    {
        while (true)
        {
            Action action;
            lock (waiting)
            {
                if (waiting.Count == 0) return;
                action = waiting.Dequeue();
            }

            action();
        }
    }
}

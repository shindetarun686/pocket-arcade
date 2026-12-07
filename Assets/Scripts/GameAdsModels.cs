using System;

namespace PocketArcade
{
    // Ads core (added 2026-12-04). Pure C#: no UnityEngine and no Google Mobile
    // Ads types, written in C# 5 so Tests/Test-GameAds.ps1 compiles it directly.
    // The AdMob implementation is PocketArcadeApp.AdMob.cs (Android players with
    // the plugin only); everywhere else the NullAdService below is used.
    //
    // Product rules (user decisions, 2026-12-04):
    //  - Free hints / undos / extra lives are used first; a rewarded ad is offered
    //    only once they run out (and for SAVE ME offers).
    //  - With no ad loaded (offline, or no fill) the rewarded button is greyed out;
    //    the reward is never granted without a completed ad.
    //  - Interstitials only at natural breaks (after a level or game ends), at
    //    most every Nth break and a minimum time apart, never in the first app
    //    session and never after the remove-ads purchase.

    public interface IAdService
    {
        // False where no ad SDK is present (Editor, WebGL, Windows, tests): the
        // offline rewards are then granted directly, as before ads existed.
        bool Enabled { get; }
        // A rewarded ad is loaded and can be shown now.
        bool RewardedReady { get; }
        // The remove-ads purchase is owned: no interstitials.
        bool AdsRemoved { get; }
        // Raised (on the main thread) whenever RewardedReady may have changed.
        event Action AvailabilityChanged;
        // Shows a rewarded ad; `finished(true)` after the ad closed with the
        // reward earned, `finished(false)` otherwise (skipped, failed, not ready).
        void ShowRewarded(Action<bool> finished);
        // Shows an interstitial if one is loaded; `closed` runs after it closes.
        // Returns false (and does not call `closed`) when nothing was shown.
        bool TryShowInterstitial(Action closed);
        // Regulated regions (EEA/UK): the app must offer a privacy-options entry.
        bool PrivacyOptionsRequired { get; }
        void ShowPrivacyOptions(Action done);
    }

    public sealed class NullAdService : IAdService
    {
        public static readonly NullAdService Instance = new NullAdService();
        public bool Enabled { get { return false; } }
        public bool RewardedReady { get { return false; } }
        public bool AdsRemoved { get { return false; } }
        public event Action AvailabilityChanged { add { } remove { } }
        public void ShowRewarded(Action<bool> finished) { if (finished != null) finished(false); }
        public bool TryShowInterstitial(Action closed) { return false; }
        public bool PrivacyOptionsRequired { get { return false; } }
        public void ShowPrivacyOptions(Action done) { if (done != null) done(); }
    }

    public enum RewardedGateAction { Grant, ShowAd, Unavailable }

    public static class RewardedGate
    {
        // needsAd: the free allowance is used up (the button shows the video badge).
        // adsEnabled: an ad SDK is present; without one the reward stays free.
        public static RewardedGateAction Decide(bool needsAd, bool adsEnabled, bool rewardedReady)
        {
            if (!needsAd || !adsEnabled) return RewardedGateAction.Grant;
            return rewardedReady ? RewardedGateAction.ShowAd : RewardedGateAction.Unavailable;
        }

        // Whether a button with this state is enabled (greyed out otherwise).
        public static bool ButtonEnabled(bool needsAd, bool adsEnabled, bool rewardedReady)
        {
            return Decide(needsAd, adsEnabled, rewardedReady) != RewardedGateAction.Unavailable;
        }
    }

    // Interstitial frequency: show at a break only when every condition holds.
    public sealed class InterstitialPolicy
    {
        public readonly int BreaksPerAd;
        public readonly double MinSecondsBetween;
        private int _breaksSinceAd;
        private double _lastShown = double.NegativeInfinity;

        public InterstitialPolicy(int breaksPerAd, double minSecondsBetween)
        {
            BreaksPerAd = Math.Max(1, breaksPerAd);
            MinSecondsBetween = Math.Max(0, minSecondsBetween);
        }

        public int BreaksSinceAd { get { return _breaksSinceAd; } }

        // Call once per finished level / game. `now` is a monotonic clock in
        // seconds (app time since launch). Returns true when an interstitial
        // should be shown for this break.
        public bool OnBreak(double now, bool firstSession, bool adsRemoved)
        {
            if (adsRemoved || firstSession) return false;
            _breaksSinceAd++;
            if (_breaksSinceAd < BreaksPerAd) return false;
            if (now - _lastShown < MinSecondsBetween) return false;
            return true;
        }

        // Call when an interstitial was actually shown, so the count restarts.
        public void MarkShown(double now)
        {
            _breaksSinceAd = 0;
            _lastShown = now;
        }
    }

    // Process-wide access point; the default discards everything.
    public static class GameAds
    {
        private static IAdService _service = NullAdService.Instance;
        // Every 3rd finished level / game, at least 3 minutes apart.
        public static readonly InterstitialPolicy Interstitials = new InterstitialPolicy(3, 180);

        public static IAdService Service { get { return _service; } }
        public static void Configure(IAdService service) { _service = service ?? NullAdService.Instance; }
    }
}

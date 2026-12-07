$ErrorActionPreference = 'Stop'
# Compiles the ads core (GameAdsModels.cs) with Windows PowerShell's C# 5
# compiler and checks the product rules the user chose on 2026-12-04: free
# uses first, a rewarded ad only once they run out, nothing granted without a
# finished ad (greyed out when none is loaded), builds without an ad SDK keep
# the free grant, and light interstitials (every 3rd break, 3 minutes apart,
# never in the first session or after remove-ads). No Unity or AdMob is used.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\GameAdsModels.cs')

$checks = @'
namespace PocketArcade.Tests
{
    using System;

    public sealed class FakeAds : IAdService
    {
        public bool IsEnabled = true, Ready, Removed, Privacy, Earn = true;
        public int RewardedShows, InterstitialShows, Listeners;
        public bool Enabled { get { return IsEnabled; } }
        public bool RewardedReady { get { return Ready; } }
        public bool AdsRemoved { get { return Removed; } }
        public event Action AvailabilityChanged { add { Listeners++; } remove { Listeners--; } }
        public void ShowRewarded(Action<bool> finished) { RewardedShows++; finished(Ready && Earn); }
        public bool TryShowInterstitial(Action closed) { InterstitialShows++; if (closed != null) closed(); return true; }
        public bool PrivacyOptionsRequired { get { return Privacy; } }
        public void ShowPrivacyOptions(Action done) { if (done != null) done(); }
    }

    public static class GameAdsChecks
    {
        private static int _count;
        private static void Check(bool condition, string message)
        {
            _count++;
            if (!condition) throw new Exception("FAIL: " + message);
        }

        public static string Run()
        {
            // Rewarded gate truth table.
            foreach (bool enabled in new[] { false, true })
            foreach (bool needsAd in new[] { false, true })
            foreach (bool ready in new[] { false, true })
            {
                var action = RewardedGate.Decide(needsAd, enabled, ready);
                var expected = !needsAd || !enabled ? RewardedGateAction.Grant : ready ? RewardedGateAction.ShowAd : RewardedGateAction.Unavailable;
                Check(action == expected, "gate needsAd=" + needsAd + " enabled=" + enabled + " ready=" + ready);
                Check(RewardedGate.ButtonEnabled(needsAd, enabled, ready) == (expected != RewardedGateAction.Unavailable), "button state");
            }
            Check(RewardedGate.Decide(false, true, false) == RewardedGateAction.Grant, "free use never needs an ad, even offline");
            Check(RewardedGate.Decide(true, true, false) == RewardedGateAction.Unavailable, "no ad loaded: greyed, nothing granted");
            Check(RewardedGate.Decide(true, false, false) == RewardedGateAction.Grant, "no ad SDK (Editor/WebGL): granted as before");

            // Null service: disabled, never ready, never shows.
            var none = NullAdService.Instance;
            Check(!none.Enabled && !none.RewardedReady && !none.AdsRemoved && !none.PrivacyOptionsRequired, "null service flags");
            bool? result = null; none.ShowRewarded(r => result = r);
            Check(result == false, "null service reports no reward");
            Check(!none.TryShowInterstitial(() => { throw new Exception("closed must not run"); }), "null interstitial");
            bool done = false; none.ShowPrivacyOptions(() => done = true); Check(done, "null privacy options completes");
            Action listener = () => { }; none.AvailabilityChanged += listener; none.AvailabilityChanged -= listener;

            // Configure / default.
            Check(GameAds.Service == NullAdService.Instance, "default service");
            var fake = new FakeAds();
            GameAds.Configure(fake); Check(GameAds.Service == fake, "configured service");
            GameAds.Configure(null); Check(GameAds.Service == NullAdService.Instance, "null resets to the discarding service");

            // Interstitial policy: every 3rd break, >= 180 s apart.
            Check(GameAds.Interstitials.BreaksPerAd == 3 && GameAds.Interstitials.MinSecondsBetween == 180, "default frequency");
            var policy = new InterstitialPolicy(3, 180);
            Check(!policy.OnBreak(10, false, false) && !policy.OnBreak(20, false, false), "first two breaks: no ad");
            Check(policy.OnBreak(30, false, false), "third break: ad");
            policy.MarkShown(30);
            Check(policy.BreaksSinceAd == 0, "count restarts after an ad");
            Check(!policy.OnBreak(40, false, false) && !policy.OnBreak(50, false, false), "two more breaks: no ad");
            Check(!policy.OnBreak(60, false, false), "third break but only 30 s later: no ad");
            Check(!policy.OnBreak(209, false, false), "still under 3 minutes");
            Check(policy.OnBreak(210, false, false), "3 minutes later: ad");
            // Not shown (nothing loaded): the next break may try again.
            Check(policy.OnBreak(211, false, false), "an ad that was not shown is retried at the next break");

            var first = new InterstitialPolicy(3, 180);
            for (int i = 0; i < 10; i++) Check(!first.OnBreak(1000 + i * 300, true, false), "never in the first session");
            Check(first.BreaksSinceAd == 0, "first-session breaks are not counted");
            var removed = new InterstitialPolicy(3, 180);
            for (int i = 0; i < 10; i++) Check(!removed.OnBreak(1000 + i * 300, false, true), "never after remove-ads");
            var every = new InterstitialPolicy(0, -5);
            Check(every.BreaksPerAd == 1 && every.MinSecondsBetween == 0, "bounds clamp");
            Check(every.OnBreak(0, false, false), "1 per break when configured so");

            return "PASS: " + _count + " ads assertions (rewarded gate, greyed state, null service, interstitial frequency, first session, remove-ads).";
        }
    }
}
'@

Add-Type -TypeDefinition ($source + "`n" + $checks) -Language CSharp
[PocketArcade.Tests.GameAdsChecks]::Run()

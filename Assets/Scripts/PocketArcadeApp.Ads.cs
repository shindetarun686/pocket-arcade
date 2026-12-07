using System;
using System.Collections;
using UnityEngine;

namespace PocketArcade
{
    // Unity wiring for ads (added 2026-12-04). Decisions live in GameAdsModels.cs;
    // the Google Mobile Ads implementation is PocketArcadeApp.AdMob.cs, compiled
    // only into Android players built with POCKET_ARCADE_ADMOB. Everywhere else
    // GameAds.Service is the NullAdService (Enabled = false), so every reward
    // below is granted directly and nothing changes in the Editor, WebGL,
    // Windows or the UI tests.
    public sealed partial class PocketArcadeApp
    {
        // True during the very first app session in AdMob builds (set by
        // ConfigureAdMob): no interstitials then.
        private bool _adsFirstSession;

        partial void ConfigureAdMob();

        private static bool AdsEnabled { get { return GameAds.Service.Enabled; } }

        // A reward behind a video badge or SAVE ME. needsAd: the free allowance
        // is used up. Without an ad SDK, or while a free use remains, `grant`
        // runs at once; otherwise a rewarded ad must be watched to the end.
        // With no ad loaded nothing is granted and the player is told why.
        private void WithRewardedAd(bool needsAd, Action grant)
        {
            var ads = GameAds.Service;
            switch (RewardedGate.Decide(needsAd, ads.Enabled, ads.RewardedReady))
            {
                case RewardedGateAction.Grant:
                    grant();
                    return;
                case RewardedGateAction.Unavailable:
                    Play(Sfx.Bad);
                    Toast("No video available - try again online");
                    return;
            }
            int session = _screenSession;
            ads.ShowRewarded(earned =>
            {
                if (session != _screenSession) return;
                if (earned) grant();
                else Toast("Watch the whole video to get the reward");
            });
        }

        // Greys a rewarded-ad button out (and back) as ads load or run out.
        // The button stays tappable so a tap can explain why nothing happens.
        private static void MarkRewardedButton(GameObject button)
        {
            if (button == null || !AdsEnabled) return;
            UiMotion.Ensure<RewardedAdAvailability>(button);
        }

        // ---- Interstitials ---------------------------------------------------

        // Called when a new attempt starts after a finished one (next level,
        // play again, new deal): the natural break between two games.
        private void AdsOnBreak()
        {
            var ads = GameAds.Service;
            if (!ads.Enabled) return;
            if (!GameAds.Interstitials.OnBreak(Time.realtimeSinceStartup, _adsFirstSession, ads.AdsRemoved)) return;
            StartCoroutine(AdsInterstitialSoon(_screenSession));
        }

        private IEnumerator AdsInterstitialSoon(int session)
        {
            // Let the new board appear first, so the ad never covers a result.
            yield return new WaitForSecondsRealtime(.6f);
            if (session != _screenSession) yield break;
            if (GameAds.Service.TryShowInterstitial(null)) GameAds.Interstitials.MarkShown(Time.realtimeSinceStartup);
        }
    }

    // Keeps one rewarded-ad button's look in step with ad availability.
    public sealed class RewardedAdAvailability : MonoBehaviour
    {
        private CanvasGroup _group;

        private void OnEnable()
        {
            _group = UiMotion.Ensure<CanvasGroup>(gameObject);
            GameAds.Service.AvailabilityChanged += Refresh;
            Refresh();
        }

        private void OnDisable() { GameAds.Service.AvailabilityChanged -= Refresh; }

        private void Refresh()
        {
            if (_group == null) return;
            var ads = GameAds.Service;
            _group.alpha = RewardedGate.ButtonEnabled(true, ads.Enabled, ads.RewardedReady) ? 1f : .45f;
        }
    }
}

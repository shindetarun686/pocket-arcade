#if POCKET_ARCADE_ADMOB && UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace PocketArcade
{
    // Google Mobile Ads bridge (added 2026-12-04). Compiled only into Android
    // players built with POCKET_ARCADE_ADMOB, which the Android build routes set
    // when the official Google Mobile Ads Unity plugin is installed (see
    // BuildPocketArcade.AdMobAndroidDefines). Product rules are in
    // GameAdsModels.cs; this file only talks to the SDK.
    //
    // Order (Google's UMP guidance): consent information is requested at every
    // launch, the consent form is shown where required (EEA/UK), and the ads
    // SDK starts only once ConsentInformation.CanRequestAds() is true.
    public sealed partial class PocketArcadeApp
    {
        private const string AdsLaunchCountKey = "ads.launches";

        partial void ConfigureAdMob()
        {
            int launches = PlayerPrefs.GetInt(AdsLaunchCountKey, 0);
            _adsFirstSession = launches == 0;
            PlayerPrefs.SetInt(AdsLaunchCountKey, launches < int.MaxValue ? launches + 1 : launches);
            PlayerPrefs.Save();
            var service = gameObject.AddComponent<AdMobAdService>();
            GameAds.Configure(service);
            service.Begin();
        }
    }

    public sealed class AdMobAdService : MonoBehaviour, IAdService
    {
#if POCKET_ARCADE_ADS_LIVE
        // Pocket Arcade ad units (AdMob account, created 2026-12-04).
        private const string RewardedUnitId = "ca-app-pub-8036107250917300/6140850901";
        private const string InterstitialUnitId = "ca-app-pub-8036107250917300/9154027055";
#else
        // Google's public test units: development builds never serve live ads.
        private const string RewardedUnitId = "ca-app-pub-3940256099942544/5224354917";
        private const string InterstitialUnitId = "ca-app-pub-3940256099942544/1033173712";
#endif
        private const float MaxRetrySeconds = 120f;

        // SDK and UMP callbacks may arrive on a Java thread: everything is
        // queued and run from Update on Unity's main thread.
        private readonly object _gate = new object();
        private readonly List<Action> _pending = new List<Action>();
        private readonly List<Action> _running = new List<Action>();

        private bool _consentRequested, _started;
        private RewardedAd _rewarded;
        private InterstitialAd _interstitial;
        private bool _rewardedLoading, _interstitialLoading;
        private int _rewardedFailures, _interstitialFailures;
        private Action<bool> _rewardedFinished;
        private bool _rewardedEarned;

        public event Action AvailabilityChanged;

        public bool Enabled { get { return true; } }
        public bool AdsRemoved { get { return false; } } // remove-ads purchase: not implemented yet
        public bool RewardedReady { get { return _rewarded != null && _rewardedFinished == null && _rewarded.CanShowAd(); } }

        public bool PrivacyOptionsRequired
        {
            get
            {
                try { return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required; }
                catch (Exception) { return false; }
            }
        }

        public void Begin()
        {
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            RequestConsent();
        }

        private void Post(Action action) { lock (_gate) _pending.Add(action); }

        private void Update()
        {
            lock (_gate)
            {
                if (_pending.Count == 0) return;
                _running.AddRange(_pending); _pending.Clear();
            }
            foreach (var action in _running)
            {
                try { action(); }
                catch (Exception error) { Debug.LogWarning("PocketArcade ads: " + error.GetType().Name + " in callback."); }
            }
            _running.Clear();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) return;
            // Back in the app (perhaps online again): retry what is missing now.
            if (!_started) RequestConsent();
            else { _rewardedFailures = _interstitialFailures = 0; LoadRewarded(); LoadInterstitial(); }
        }

        private void Changed() { if (AvailabilityChanged != null) AvailabilityChanged(); }

        // ---- Consent (UMP) ---------------------------------------------------

        private void RequestConsent()
        {
            if (_consentRequested) return;
            _consentRequested = true;
            try
            {
                // Consent given in an earlier session may already allow ads.
                StartIfAllowed();
                ConsentInformation.Update(new ConsentRequestParameters(), updateError => Post(() =>
                {
                    if (updateError != null)
                    {
                        Debug.LogWarning("PocketArcade ads: consent update failed (" + updateError.ErrorCode + "): " + updateError.Message);
                        // Usually offline: try again on the next resume.
                        _consentRequested = false;
                        StartIfAllowed();
                        return;
                    }
                    ConsentForm.LoadAndShowConsentFormIfRequired(formError => Post(() =>
                    {
                        if (formError != null) Debug.LogWarning("PocketArcade ads: consent form error (" + formError.ErrorCode + "): " + formError.Message);
                        StartIfAllowed(); Changed();
                    }));
                }));
            }
            catch (Exception)
            {
                _consentRequested = false;
                Debug.LogWarning("PocketArcade ads: consent check could not start.");
            }
        }

        public void ShowPrivacyOptions(Action done)
        {
            try
            {
                ConsentForm.ShowPrivacyOptionsForm(error => Post(() => { StartIfAllowed(); Changed(); if (done != null) done(); }));
            }
            catch (Exception)
            {
                if (done != null) done();
            }
        }

        private void StartIfAllowed()
        {
            if (_started || !ConsentInformation.CanRequestAds()) return;
            _started = true;
            MobileAds.Initialize(status => Post(() => { LoadRewarded(); LoadInterstitial(); }));
        }

        // ---- Rewarded ----------------------------------------------------------

        private void LoadRewarded()
        {
            if (!_started || _rewardedLoading || _rewarded != null) return;
            _rewardedLoading = true;
            RewardedAd.Load(RewardedUnitId, new AdRequest(), (ad, error) => Post(() =>
            {
                _rewardedLoading = false;
                if (error != null || ad == null)
                {
                    StartCoroutine(Retry(++_rewardedFailures, LoadRewarded));
                    return;
                }
                _rewardedFailures = 0;
                _rewarded = ad;
                ad.OnAdFullScreenContentClosed += () => Post(() => FinishRewarded(ad));
                ad.OnAdFullScreenContentFailed += failure => Post(() => { _rewardedEarned = false; FinishRewarded(ad); });
                Changed();
            }));
        }

        public void ShowRewarded(Action<bool> finished)
        {
            if (!RewardedReady)
            {
                if (finished != null) finished(false);
                return;
            }
            _rewardedFinished = finished ?? (earned => { });
            _rewardedEarned = false;
            Changed();
            _rewarded.Show(reward => Post(() => _rewardedEarned = true));
        }

        private void FinishRewarded(RewardedAd ad)
        {
            if (ad != _rewarded) return;
            var finished = _rewardedFinished;
            bool earned = _rewardedEarned;
            _rewardedFinished = null; _rewardedEarned = false;
            _rewarded = null;
            ad.Destroy();
            Changed();
            LoadRewarded();
            if (finished != null) finished(earned);
        }

        // ---- Interstitial ------------------------------------------------------

        private void LoadInterstitial()
        {
            if (!_started || _interstitialLoading || _interstitial != null) return;
            _interstitialLoading = true;
            InterstitialAd.Load(InterstitialUnitId, new AdRequest(), (ad, error) => Post(() =>
            {
                _interstitialLoading = false;
                if (error != null || ad == null)
                {
                    StartCoroutine(Retry(++_interstitialFailures, LoadInterstitial));
                    return;
                }
                _interstitialFailures = 0;
                _interstitial = ad;
            }));
        }

        public bool TryShowInterstitial(Action closed)
        {
            var ad = _interstitial;
            if (ad == null || !ad.CanShowAd()) return false;
            _interstitial = null;
            Action done = () =>
            {
                ad.Destroy();
                LoadInterstitial();
                if (closed != null) closed();
            };
            bool fired = false;
            ad.OnAdFullScreenContentClosed += () => Post(() => { if (!fired) { fired = true; done(); } });
            ad.OnAdFullScreenContentFailed += failure => Post(() => { if (!fired) { fired = true; done(); } });
            ad.Show();
            return true;
        }

        // 5 s, 10 s, 20 s ... up to 2 minutes between failed loads (offline, no fill).
        private IEnumerator Retry(int failures, Action load)
        {
            float wait = Mathf.Min(MaxRetrySeconds, 5f * Mathf.Pow(2f, Mathf.Clamp(failures - 1, 0, 6)));
            yield return new WaitForSecondsRealtime(wait);
            load();
        }
    }
}
#endif

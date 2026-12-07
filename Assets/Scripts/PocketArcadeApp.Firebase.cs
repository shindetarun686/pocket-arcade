#if POCKET_ARCADE_FIREBASE && UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
using UnityEngine;

namespace PocketArcade
{
    // Firebase Analytics bridge (added 2026-12-03). Compiled only into Android
    // players built with POCKET_ARCADE_FIREBASE, which the Android build routes
    // set when the official Firebase Unity SDK is installed (see
    // BuildPocketArcade.FirebaseAndroidDefines). Event logic, duplicate
    // protection and pause-aware timing stay in GameSessionTracker; this only
    // forwards the already-normalised events.
    public sealed partial class PocketArcadeApp
    {
        partial void ConfigureFirebaseAnalytics()
        {
            // Install the queueing sink first: events logged while Firebase
            // checks its Google Play services dependencies wait in the bounded
            // queue (FirebaseAnalyticsSink) and are flushed in order on Attach.
            var sink = new FirebaseAnalyticsSink();
            PocketArcadeAnalytics.Configure(sink);
            try
            {
                FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
                {
                    if (task.IsFaulted || task.IsCanceled || task.Result != DependencyStatus.Available)
                    {
                        // Gameplay continues; events stay queued (oldest dropped past the limit).
                        Debug.LogWarning("PocketArcade analytics: Firebase is unavailable (" +
                            (task.IsFaulted ? "error" : task.IsCanceled ? "cancelled" : task.Result.ToString()) + ").");
                        return;
                    }
                    FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                    sink.Attach(DispatchToFirebase);
                });
            }
            catch (Exception)
            {
                Debug.LogWarning("PocketArcade analytics: Firebase initialisation could not start.");
            }
        }

        // Firebase stores events on the device and uploads them when a network
        // is available, so offline play loses nothing and never waits.
        private static void DispatchToFirebase(string name, IList<KeyValuePair<string, object>> parameters)
        {
            var converted = new Parameter[parameters.Count];
            for (int i = 0; i < converted.Length; i++)
            {
                var pair = parameters[i];
                if (pair.Value is long) converted[i] = new Parameter(pair.Key, (long)pair.Value);
                else if (pair.Value is double) converted[i] = new Parameter(pair.Key, (double)pair.Value);
                else converted[i] = new Parameter(pair.Key, Convert.ToString(pair.Value, CultureInfo.InvariantCulture));
            }
            FirebaseAnalytics.LogEvent(name, converted);
        }
    }
}
#endif

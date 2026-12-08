using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

namespace PocketArcade
{
    // Daily local reminder (Unity Mobile Notifications). Android builds only;
    // elsewhere the choice is saved and nothing is scheduled.
    public sealed partial class PocketArcadeApp
    {
        private const string ReminderOnKey = "home.reminder", ReminderHourKey = "home.reminderHour";

        private void SetDailyReminder(bool on, int hour)
        {
            PlayerPrefs.SetInt(ReminderOnKey, on ? 1 : 0);
            PlayerPrefs.SetInt(ReminderHourKey, hour);
            PlayerPrefs.Save();
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidNotificationCenter.CancelAllScheduledNotifications();
            if (!on) return;
            // Android 13+ asks the player once; a refusal simply shows nothing.
            new PermissionRequest();
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(
                "daily", "Daily reminder", "A once-a-day nudge to play", Importance.Default));
            var first = DateTime.Today.AddHours(hour);
            if (first <= DateTime.Now) first = first.AddDays(1);
            var note = new AndroidNotification("Pocket Arcade", Loc.T("Your grape misses you!"), first);
            note.RepeatInterval = TimeSpan.FromDays(1);
            AndroidNotificationCenter.SendNotification(note, "daily");
#endif
        }
    }
}

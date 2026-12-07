using System;
using System.Collections.Generic;
using System.Globalization;

namespace PocketArcade
{
    // Later Firebase integration point (added 2026-12-03). Deliberately free
    // of Firebase SDK types: the Firebase package and google-services.json are
    // not installed yet. Once they are, a small Unity-side adapter attaches a
    // dispatcher that forwards each normalized event to
    // Firebase.Analytics.FirebaseAnalytics.LogEvent (see the continuation
    // notes). Until then events wait in a bounded queue and are flushed on
    // Attach, so events from before Firebase finishes its asynchronous
    // initialisation are not lost. C# 5 so the PowerShell tests compile it.
    public delegate void AnalyticsEventDispatcher(string name, IList<KeyValuePair<string, object>> parameters);

    public sealed class FirebaseAnalyticsSink : IAnalyticsSink
    {
        // GA4 / Firebase Analytics collection limits.
        public const int MaxNameLength = 40;
        public const int MaxStringValueLength = 100;
        public const int MaxParameters = 25;
        public const int DefaultQueueLimit = 200;

        private static readonly string[] ReservedPrefixes = { "firebase_", "google_", "ga_" };

        private readonly Queue<KeyValuePair<string, IList<KeyValuePair<string, object>>>> _pending =
            new Queue<KeyValuePair<string, IList<KeyValuePair<string, object>>>>();
        private readonly int _queueLimit;
        private AnalyticsEventDispatcher _dispatcher;
        private int _dropped, _rejected;

        public FirebaseAnalyticsSink() : this(DefaultQueueLimit) { }

        public FirebaseAnalyticsSink(int queueLimit) { _queueLimit = Math.Max(0, queueLimit); }

        public bool IsAttached { get { return _dispatcher != null; } }
        public int PendingCount { get { return _pending.Count; } }
        // Oldest queued events discarded because the queue was full.
        public int DroppedCount { get { return _dropped; } }
        // Events refused because their name breaks the Firebase naming rules.
        public int RejectedCount { get { return _rejected; } }

        public void Attach(AnalyticsEventDispatcher dispatcher)
        {
            _dispatcher = dispatcher;
            if (dispatcher == null) return;
            while (_pending.Count > 0)
            {
                var queued = _pending.Dequeue();
                Dispatch(queued.Key, queued.Value);
            }
        }

        public void Detach() { _dispatcher = null; }

        public void LogEvent(string name, IDictionary<string, object> parameters)
        {
            if (!IsValidName(name)) { _rejected++; return; }
            var normalized = Normalize(parameters);
            if (_dispatcher != null) { Dispatch(name, normalized); return; }
            if (_queueLimit == 0) { _dropped++; return; }
            while (_pending.Count >= _queueLimit) { _pending.Dequeue(); _dropped++; }
            _pending.Enqueue(new KeyValuePair<string, IList<KeyValuePair<string, object>>>(name, normalized));
        }

        private void Dispatch(string name, IList<KeyValuePair<string, object>> parameters)
        {
            try { _dispatcher(name, parameters); }
            catch (Exception) { }
        }

        // Event / parameter names: 1-40 characters, a letter first, then
        // letters, digits or underscores, and no reserved prefix.
        public static bool IsValidName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength) return false;
            if (!IsAsciiLetter(name[0])) return false;
            for (int i = 1; i < name.Length; i++)
            {
                char c = name[i];
                if (!IsAsciiLetter(c) && !(c >= '0' && c <= '9') && c != '_') return false;
            }
            foreach (var prefix in ReservedPrefixes)
                if (name.StartsWith(prefix, StringComparison.Ordinal)) return false;
            return true;
        }

        private static bool IsAsciiLetter(char c) { return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'); }

        // Firebase accepts string, long and double values. Booleans become
        // 1 / 0, integers long, reals double, strings at most 100 characters.
        // Null values and invalid names are dropped; at most 25 parameters,
        // in ordinal key order so the selection is deterministic.
        public static IList<KeyValuePair<string, object>> Normalize(IDictionary<string, object> parameters)
        {
            var result = new List<KeyValuePair<string, object>>();
            if (parameters == null) return result;
            var keys = new List<string>(parameters.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach (var key in keys)
            {
                if (result.Count >= MaxParameters) break;
                if (!IsValidName(key)) continue;
                object value = NormalizeValue(parameters[key]);
                if (value != null) result.Add(new KeyValuePair<string, object>(key, value));
            }
            return result;
        }

        public static object NormalizeValue(object value)
        {
            if (value == null) return null;
            if (value is bool) return (bool)value ? 1L : 0L;
            if (value is long) return value;
            if (value is int || value is short || value is byte || value is sbyte || value is ushort || value is uint)
                return Convert.ToInt64(value, CultureInfo.InvariantCulture);
            if (value is ulong) { ulong u = (ulong)value; return u > long.MaxValue ? (object)long.MaxValue : (long)u; }
            if (value is float || value is double || value is decimal)
            {
                double d = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                return double.IsNaN(d) || double.IsInfinity(d) ? null : (object)d;
            }
            if (value is Enum) value = value.ToString();
            string text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
            return text.Length > MaxStringValueLength ? text.Substring(0, MaxStringValueLength) : text;
        }
    }
}

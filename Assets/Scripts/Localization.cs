using System;
using UnityEngine;

namespace PocketArcade
{
    // Runtime localisation. PlayerPrefs "settings.language" holds "system"
    // (default: follow Application.systemLanguage, English when unsupported)
    // or one of the original app's language codes. Texts come only from the
    // original LocalizationData (Resources/Localization/strings.txt); anything
    // without an original translation stays English.
    public static class Loc
    {
        public const string PrefKey = "settings.language";
        public const string SystemSetting = "system";

        // The original Settings language dropdown, in its fixed order
        // ("Dont change order in Dropdown"): option text + flag sprite.
        public static readonly string[] PickerCodes = { "system", "en", "pt", "de", "it", "es", "fr", "ru", "ja", "id", "zh", "ko" };
        public static readonly string[] PickerNames = { "System Language", "English", "Portugues", "Deutsch", "Italiano", "Español", "Français", "Русский", "日本語", "Indonesia", "中文", "한국어" };
        public static readonly string[] PickerFlags = { "Flag_World", "Flag_USA-UK", "Flag_Portugal", "Flag_Germany", "Flag_Italy", "Flag_Spain", "Flag_France", "Flag_Russia", "Flag_Japan", "Flag_Indonesia", "Flag_China", "Flag_Korea" };

        // Raised after the language changes so open screens can rebuild.
        public static event Action Changed;

        private static LocTable _table;
        private static string _current;

        private static LocTable Table
        {
            get
            {
                if (_table == null)
                {
                    var asset = Resources.Load<TextAsset>("Localization/strings");
                    _table = LocTable.Parse(asset != null ? asset.text : "");
                }
                return _table;
            }
        }

        public static string Setting
        {
            get
            {
                string value = PlayerPrefs.GetString(PrefKey, SystemSetting);
                return Array.IndexOf(PickerCodes, value) >= 0 ? value : SystemSetting;
            }
        }

        // Language currently shown ("en", "pt", ...).
        public static string Current
        {
            get
            {
                if (_current == null) _current = LocTable.Resolve(Setting, Application.systemLanguage.ToString());
                return _current;
            }
        }

        public static int PickerIndex { get { return Mathf.Max(0, Array.IndexOf(PickerCodes, Setting)); } }

        public static void SetLanguage(string setting)
        {
            if (Array.IndexOf(PickerCodes, setting) < 0) setting = SystemSetting;
            PlayerPrefs.SetString(PrefKey, setting); PlayerPrefs.Save();
            string before = _current;
            _current = null;
            Debug.Log("Localization setting=" + setting + " language=" + Current);
            if (Changed != null && before != Current) Changed();
        }

        public static string T(string english) { return Table.Translate(english, Current); }

        public static string Format(string english, params object[] args) { return string.Format(T(english), args); }

        // "Level 12" etc. with the translated word.
        public static string Numbered(string english, int number) { return T(english) + " " + number; }

        // Languages whose text needs the CJK fallback fonts (tighter line
        // height, no forced upper-casing).
        public static bool IsCjk { get { string c = Current; return c == "ja" || c == "zh" || c == "ko"; } }
    }
}

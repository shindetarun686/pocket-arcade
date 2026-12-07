using System;
using System.Collections.Generic;
using System.Text;

namespace PocketArcade
{
    // Pure localisation logic (C# 5; also compiled by Tests/Test-Localization.ps1).
    // The table is generated from the ORIGINAL app's LocalizationData by
    // analysis-input/reference/resources/build_localization_table.py: tab
    // separated "key en pt de it es fr ru ja id zh ko source". Column order is
    // the original's (verified with the "Settings" term). Missing or empty
    // translations fall back to the English text that was asked for.
    public sealed class LocTable
    {
        public static readonly string[] Codes = { "en", "pt", "de", "it", "es", "fr", "ru", "ja", "id", "zh", "ko" };
        private readonly Dictionary<string, string[]> _rows = new Dictionary<string, string[]>();

        public int Count { get { return _rows.Count; } }

        public static int IndexOf(string code)
        {
            for (int i = 0; i < Codes.Length; i++) if (Codes[i] == code) return i;
            return -1;
        }

        public static LocTable Parse(string text)
        {
            var table = new LocTable();
            if (string.IsNullOrEmpty(text)) return table;
            var lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#' || line.StartsWith("key\t", StringComparison.Ordinal)) continue;
                var cells = line.Split('\t');
                if (cells.Length < 1 + Codes.Length) continue;
                var values = new string[Codes.Length];
                for (int c = 0; c < Codes.Length; c++) values[c] = Unescape(cells[1 + c]);
                string key = Normalize(Unescape(cells[0]));
                if (key.Length > 0 && !table._rows.ContainsKey(key)) table._rows.Add(key, values);
            }
            return table;
        }

        public static string Unescape(string value)
        {
            if (value.IndexOf('\\') < 0) return value;
            var builder = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '\\' && i + 1 < value.Length)
                {
                    char n = value[++i];
                    builder.Append(n == 'n' ? '\n' : n == 't' ? '\t' : n);
                }
                else builder.Append(c);
            }
            return builder.ToString();
        }

        // Whitespace (including manual line breaks) collapses to one space;
        // case-insensitive; zero-width spaces ignored.
        public static string Normalize(string text)
        {
            if (text == null) return "";
            var builder = new StringBuilder(text.Length);
            bool space = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '​') continue;
                if (char.IsWhiteSpace(c)) { space = builder.Length > 0; continue; }
                if (space) { builder.Append(' '); space = false; }
                builder.Append(char.ToLowerInvariant(c));
            }
            return builder.ToString();
        }

        public bool TryGet(string english, string code, out string value)
        {
            value = null;
            int column = IndexOf(code);
            string[] row;
            if (column < 0 || english == null || !_rows.TryGetValue(Normalize(english), out row)) return false;
            if (string.IsNullOrEmpty(row[column])) return false;
            value = row[column];
            if (IsAllCaps(english) && !IsAllCaps(row[0])) value = UpperOutsideTags(value);
            return true;
        }

        // Lookup with fallbacks: exact term (case/whitespace-insensitive, ALL
        // CAPS requests give upper-cased translations), then "<term> <number>"
        // (e.g. "Level 12"), then the English text unchanged.
        public string Translate(string english, string code)
        {
            if (string.IsNullOrEmpty(english) || code == null || code == "en") return english;
            string value;
            if (TryGet(english, code, out value)) return value.Replace("​", "");
            int space = english.LastIndexOf(' ');
            if (space > 0 && space < english.Length - 1 && IsNumber(english.Substring(space + 1)))
            {
                string prefix = english.Substring(0, space);
                if (TryGet(prefix, code, out value)) return value.Replace("​", "") + english.Substring(space);
            }
            return english;
        }

        private static bool IsNumber(string text)
        {
            if (text.Length == 0) return false;
            for (int i = 0; i < text.Length; i++) if (!char.IsDigit(text[i]) && text[i] != '/') return false;
            return true;
        }

        public static bool IsAllCaps(string text)
        {
            bool letter = false, inTag = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '<') inTag = true; else if (c == '>') { inTag = false; continue; }
                if (inTag || !char.IsLetter(c)) continue;
                letter = true;
                if (char.IsLower(c)) return false;
            }
            return letter;
        }

        // Rich-text tags (<color=#DF1B00>) keep their spelling.
        public static string UpperOutsideTags(string text)
        {
            var builder = new StringBuilder(text.Length);
            bool inTag = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '<') inTag = true;
                builder.Append(inTag ? c : char.ToUpperInvariant(c));
                if (c == '>') inTag = false;
            }
            return builder.ToString();
        }

        // UnityEngine.SystemLanguage name -> supported code (English otherwise).
        // Inferred: the original's own mapping code was not inspected.
        public static string MapSystemLanguage(string systemLanguage)
        {
            switch (systemLanguage)
            {
                case "Portuguese": return "pt";
                case "German": return "de";
                case "Italian": return "it";
                case "Spanish": return "es";
                case "French": return "fr";
                case "Russian": return "ru";
                case "Japanese": return "ja";
                case "Indonesian": return "id";
                case "Chinese": case "ChineseSimplified": case "ChineseTraditional": return "zh";
                case "Korean": return "ko";
                default: return "en";
            }
        }

        // Saved setting ("system" or a code) -> language actually shown.
        public static string Resolve(string setting, string systemLanguage)
        {
            if (setting != null && setting != "system" && IndexOf(setting) >= 0) return setting;
            return MapSystemLanguage(systemLanguage);
        }
    }
}

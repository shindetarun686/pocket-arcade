$ErrorActionPreference = 'Stop'
# Compiles the pure localisation logic with Windows PowerShell's C# 5 compiler
# and checks it against the generated original-string table.
$projectRoot = Split-Path $PSScriptRoot -Parent
$source = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\LocalizationModels.cs')
$table = [IO.File]::ReadAllText((Join-Path $projectRoot 'Assets\Resources\Localization\strings.txt'), [Text.Encoding]::UTF8)
$pages = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\HowToPlayPages.cs')
$checks = @'
namespace PocketArcade.Tests
{
    using System;
    public static class LocalizationChecks
    {
        public static int Assertions;
        static void Check(bool value, string message) { Assertions++; if (!value) throw new Exception(message); }
        static void Same(string actual, string expected, string message) { Check(actual == expected, message + " (got '" + actual + "', expected '" + expected + "')"); }

        public static int Run(string tsv, string firstPage)
        {
            var t = LocTable.Parse(tsv);
            Check(t.Count >= 300, "table must hold the generated rows");
            Check(LocTable.Codes.Length == 11 && LocTable.Codes[0] == "en" && LocTable.Codes[1] == "pt" && LocTable.Codes[9] == "zh" && LocTable.Codes[10] == "ko", "original column order");
            // Original "Settings" term in every column.
            string[] settings = { "Settings", "Configurações", "Einstellungen", "Impostazioni", "Ajustes", "Paramètres", "Настройки", "設定", "Pengaturan", "設定", "설정" };
            for (int i = 0; i < settings.Length; i++) Same(t.Translate("Settings", LocTable.Codes[i]), settings[i], "Settings/" + LocTable.Codes[i]);
            Same(t.Translate("SETTINGS", "de"), "EINSTELLUNGEN", "all-caps request upper-cases the translation");
            Same(t.Translate("Volume", "ja"), "ボリューム", "Volume ja");
            Same(t.Translate("Dark Mode", "fr"), "Mode sombre", "Dark Mode fr");
            Same(t.Translate("Language", "ko"), "언어", "Language ko");
            Same(t.Translate("Level 12", "pt"), "Nível 12", "numbered level");
            Same(t.Translate("LEVEL FAILED", "it"), "LIVELLO FALLITO", "caps level failed");
            Same(t.Translate("How to play", "es"), "Cómo jugar", "how to play es");
            Same(t.Translate("No thanks", "de"), t.Translate("No Thanks", "de"), "alias row");
            Check(t.Translate("Play vs. Bot", "it").StartsWith(t.Translate("Play vs.", "it")), "composite row");
            Same(t.Translate("Not an original string at all", "ja"), "Not an original string at all", "unknown text stays English");
            Same(t.Translate("Settings", "en"), "Settings", "English is identity");
            Same(t.Translate("Settings", "xx"), "Settings", "unknown code stays English");
            Same(t.Translate("", "ja"), "", "empty");
            Check(t.Translate("Tap 'Save Me' to receive an\nextra life to finish the level", "ru") != "Tap 'Save Me' to receive an\nextra life to finish the level", "line breaks are whitespace-insensitive");
            Check(t.Translate(firstPage, "pt") != firstPage, "first How to play page has an original translation");
            Check(t.Translate("Great!", "ko") != "Great!", "praise word translated");
            string caps = LocTable.UpperOutsideTags("tap <color=#FF5F57>undo</color> now");
            Same(caps, "TAP <color=#FF5F57>UNDO</color> NOW", "tags keep their spelling");
            Check(LocTable.IsAllCaps("NEXT LEVEL") && !LocTable.IsAllCaps("Next level") && !LocTable.IsAllCaps("123"), "caps detection");
            Same(LocTable.Normalize("  Level\n Failed "), "level failed", "normalisation");
            // System language resolution.
            Same(LocTable.Resolve("system", "Japanese"), "ja", "system -> ja");
            Same(LocTable.Resolve("system", "ChineseTraditional"), "zh", "system -> zh (traditional)");
            Same(LocTable.Resolve("system", "ChineseSimplified"), "zh", "system -> zh (simplified)");
            Same(LocTable.Resolve("system", "Dutch"), "en", "unsupported system language -> English");
            Same(LocTable.Resolve("system", "Unknown"), "en", "unknown -> English");
            Same(LocTable.Resolve("ko", "English"), "ko", "explicit choice wins");
            Same(LocTable.Resolve("xx", "German"), "de", "invalid setting behaves like system");
            Same(LocTable.Resolve(null, "Portuguese"), "pt", "missing setting behaves like system");
            return Assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks) -Language CSharp
$first = [regex]::Match($pages, '"108_FILL", new\[\] \{ "([^"]+)"').Groups[1].Value
$count = [PocketArcade.Tests.LocalizationChecks]::Run($table, $first)
Write-Output ("PASS: " + $count + " localization assertions")

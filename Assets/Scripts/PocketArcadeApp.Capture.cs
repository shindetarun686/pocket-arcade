using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace PocketArcade
{
    // Visual review helper. Only runs when the player is started with
    // `-pocketarcade-capture <folder>`: it visits the launcher, every game,
    // settings and a sample result overlay, saves a PNG of each, then quits.
    public sealed partial class PocketArcadeApp
    {
        private bool _capturing;

        private void Start()
        {
            if (TryStartReferenceCapture()) return;
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-pocketarcade-capture");
            if (at < 0 || at + 1 >= args.Length) return;
            _capturing = true;
            StartCoroutine(CaptureTour(args[at + 1]));
        }

        private IEnumerator CaptureTour(string folder)
        {
            Directory.CreateDirectory(folder);
            yield return new WaitForSeconds(1f);
            yield return Snap(folder, "00_launcher");
            int n = 1;
            foreach (var game in PlayableGames())
            {
                game.Open();
                yield return new WaitForSeconds(1.4f);
                var help = _root.Find("HelpOverlay"); if (help != null) Destroy(help.gameObject);
                yield return null;
                yield return Snap(folder, (n++).ToString("00") + "_" + game.Id);
            }
            ShowSettings();
            yield return new WaitForSeconds(.6f);
            yield return Snap(folder, "21_settings");
            ShowSudoku();
            yield return new WaitForSeconds(.4f);
            ShowResult(true, "Solved!", "Easy puzzle complete.", new[] { new Stat("Time", "4:12", true), new Stat("Mistakes", "1"), new Stat("Best", "4:12") }, "NEW GAME", ShowLauncher);
            yield return new WaitForSeconds(1.2f);
            yield return Snap(folder, "22_result");
            ShowHelp("How to play", HelpFor("99_WATERSORT"), "99_WATERSORT");
            yield return new WaitForSeconds(.6f);
            yield return Snap(folder, "23_help");
            Application.Quit();
        }

        private IEnumerator Snap(string folder, string name)
        {
            yield return new WaitForEndOfFrame();
            var texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + ".bmp"), EncodeBmp(texture.GetPixels32(), texture.width, texture.height));
            Destroy(texture);
        }

        // Minimal 24-bit BMP writer (the image-conversion module is not part of
        // this project). Unity pixel rows are bottom-up, matching BMP order.
        private static byte[] EncodeBmp(Color32[] pixels, int width, int height)
        {
            int stride = (width * 3 + 3) & ~3, size = 54 + stride * height;
            var data = new byte[size];
            void Int(int offset, int value) { data[offset] = (byte)value; data[offset + 1] = (byte)(value >> 8); data[offset + 2] = (byte)(value >> 16); data[offset + 3] = (byte)(value >> 24); }
            data[0] = (byte)'B'; data[1] = (byte)'M'; Int(2, size); Int(10, 54); Int(14, 40); Int(18, width); Int(22, height);
            data[26] = 1; data[28] = 24; Int(34, stride * height);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var p = pixels[y * width + x]; int at = 54 + y * stride + x * 3;
                data[at] = p.b; data[at + 1] = p.g; data[at + 2] = p.r;
            }
            return data;
        }
    }
}

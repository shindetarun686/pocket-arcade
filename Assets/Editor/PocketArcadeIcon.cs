using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace PocketArcade.Editor
{
    public static class PocketArcadeIcon
    {
        // Code-native rendering of Assets/Brand/AppIcon.svg, avoiding an SVG
        // import dependency in the shipped game project.
        public static void Configure()
        {
            const string assetPath = "Assets/Brand/AppIcon.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (texture == null)
            {
                texture = new Texture2D(512, 512, TextureFormat.RGBA32, false);
                texture.name = "Pocket Arcade";
                var colors = new Color32[512 * 512];
                var green = new Color32(64, 99, 64, 255);
                var lime = new Color32(215, 232, 173, 255);
                for (var y = 0; y < 512; y++)
                for (var x = 0; x < 512; x++)
                {
                    var color = InRoundRect(x, y, 0, 0, 512, 108) ? green : new Color32(0, 0, 0, 0);
                    if (InRoundRect(x, y, 124, 124, 108, 24) || InRoundRect(x, y, 280, 124, 108, 24) ||
                        InRoundRect(x, y, 124, 280, 108, 24) || InRoundRect(x, y, 280, 280, 108, 24)) color = lime;
                    colors[y * 512 + x] = color;
                }
                texture.SetPixels32(colors);
                texture.Apply();
                AssetDatabase.CreateAsset(texture, assetPath);
            }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { texture }, IconKind.Any);
        }

        private static bool InRoundRect(float x, float y, float left, float bottom, float size, float radius)
        {
            if (x < left || y < bottom || x >= left + size || y >= bottom + size) return false;
            var centerX = Mathf.Clamp(x, left + radius, left + size - radius);
            var centerY = Mathf.Clamp(y, bottom + radius, bottom + size - radius);
            return (x - centerX) * (x - centerX) + (y - centerY) * (y - centerY) <= radius * radius;
        }
    }
}

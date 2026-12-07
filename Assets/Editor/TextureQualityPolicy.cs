using System;
using UnityEditor;
using UnityEngine;

namespace PocketArcade.Editor
{
    // One import policy for every runtime UI texture (original icons, sprites,
    // posters, cards). Measured 2026-11-27 (UIReview/quality-20261127/report.md):
    // the 0.5.8 APK stored 98 of these as ETC2 RGBA8 and nine Sliding Puzzle
    // pictures as ETC1 RGB4 (blocky, banded), 166 as uncompressed RGBA32
    // (dimensions not a multiple of 4 cannot be ETC2), and capped 1200/1227-px
    // sources at 1024. Most icons are drawn at 0.2-0.8x of their source size,
    // so they shimmered without mipmaps.
    //
    // Policy:
    //   Android  ASTC 4x4 (8 bpp, any size, near-lossless for flat UI art)
    //   WebGL    BC7 on desktop browsers (8 bpp, near-lossless); non-multiple-of-4
    //            sources stay RGBA32, unsupported browsers decompress
    //   Default  CompressedHQ (Windows capture builds: BC7)
    //   Max size 2048, so no source is downscaled at import.
    //   Mipmaps  Kaiser-filtered chain for anything >= 96 px, bilinear (nearest
    //            mip) filtering: a texture drawn at >= 0.71x keeps sampling the
    //            full-resolution level, smaller draws use the matching mip
    //            instead of aliasing. ignoreMipmapLimit keeps UI at full
    //            resolution on any quality level.
    // Readability, sRGB, transparency and NPOT handling are unchanged: no
    // runtime code reads these textures' pixels.
    public static class TextureQualityPolicy
    {
        public const int Version = 3;
        private const int MaxSize = 2048;
        private const int MipmapThreshold = 96;

        private static readonly string[] Roots =
        {
            "Assets/Resources/ReferenceUI/",
            "Assets/Resources/ReferencePosters/",
            "Assets/Resources/PingPong/"
        };

        public static bool Applies(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return false;
            foreach (var root in Roots)
                if (assetPath.StartsWith(root, StringComparison.Ordinal)) return true;
            return false;
        }

        // Writes the policy into the importer. Returns true when anything changed.
        public static bool Apply(TextureImporter importer)
        {
            if (importer == null) return false;
            int width, height;
            importer.GetSourceTextureWidthAndHeight(out width, out height);
            bool mipmaps = Mathf.Max(width, height) >= MipmapThreshold;
            bool changed = false;

            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; changed = true; }
            if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
            if (importer.alphaSource != TextureImporterAlphaSource.FromInput) { importer.alphaSource = TextureImporterAlphaSource.FromInput; changed = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
            if (!importer.sRGBTexture) { importer.sRGBTexture = true; changed = true; }
            if (importer.isReadable) { importer.isReadable = false; changed = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }
            if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; changed = true; }
            if (importer.anisoLevel != 1) { importer.anisoLevel = 1; changed = true; }
            if (importer.mipmapEnabled != mipmaps) { importer.mipmapEnabled = mipmaps; changed = true; }
            if (mipmaps)
            {
                if (importer.mipmapFilter != TextureImporterMipFilter.KaiserFilter) { importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter; changed = true; }
                if (importer.borderMipmap) { importer.borderMipmap = false; changed = true; }
                if (importer.mipMapsPreserveCoverage) { importer.mipMapsPreserveCoverage = false; changed = true; }
                if (Math.Abs(importer.mipMapBias) > .001f) { importer.mipMapBias = 0; changed = true; }
                if (!importer.ignoreMipmapLimit) { importer.ignoreMipmapLimit = true; changed = true; }
            }
            if (importer.streamingMipmaps) { importer.streamingMipmaps = false; changed = true; }
            if (importer.maxTextureSize != MaxSize) { importer.maxTextureSize = MaxSize; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.CompressedHQ) { importer.textureCompression = TextureImporterCompression.CompressedHQ; changed = true; }
            if (importer.crunchedCompression) { importer.crunchedCompression = false; changed = true; }

            changed |= Platform(importer, "Android", TextureImporterFormat.ASTC_4x4);
            changed |= Platform(importer, "WebGL", TextureImporterFormat.BC7);
            return changed;
        }

        private static bool Platform(TextureImporter importer, string platform, TextureImporterFormat format)
        {
            var settings = importer.GetPlatformTextureSettings(platform);
            if (settings.overridden && settings.format == format && settings.maxTextureSize == MaxSize &&
                settings.compressionQuality == 50 && !settings.crunchedCompression) return false;
            settings.name = platform;
            settings.overridden = true;
            settings.format = format;
            settings.maxTextureSize = MaxSize;
            settings.compressionQuality = 50;
            settings.crunchedCompression = false;
            settings.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SetPlatformTextureSettings(settings);
            return true;
        }

        // Idempotent: reimports only textures whose settings differ. Called by
        // the build entry points so every build uses the same import policy.
        public static void EnsureAll()
        {
            int checkedCount = 0, updated = 0;
            foreach (var root in Roots)
            {
                string folder = root.TrimEnd('/');
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null) continue;
                    checkedCount++;
                    if (!Apply(importer)) continue;
                    importer.SaveAndReimport();
                    updated++;
                }
            }
            Debug.Log("PocketArcade texture quality policy v" + Version + ": " + checkedCount + " UI textures checked, " + updated + " reimported (Android ASTC 4x4, WebGL BC7, max 2048, mipmaps >= " + MipmapThreshold + " px).");
        }
    }
}

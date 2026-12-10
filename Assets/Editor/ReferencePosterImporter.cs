using UnityEditor;

namespace PocketArcade.Editor
{
    // Posters are 1024x1024 flat squares (approved 2026-12-10); screens mask the corners.
    // All UI texture settings (format, size, mipmaps) come from
    // TextureQualityPolicy so imports and build-time checks agree.
    public sealed class ReferencePosterImporter : AssetPostprocessor
    {
        // Bumped with the policy so existing imports refresh.
        public override uint GetVersion() { return (uint)TextureQualityPolicy.Version; }

        private void OnPreprocessTexture()
        {
            if (!TextureQualityPolicy.Applies(assetPath)) return;
            TextureQualityPolicy.Apply((TextureImporter)assetImporter);
        }
    }
}

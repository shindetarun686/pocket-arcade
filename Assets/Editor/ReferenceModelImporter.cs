using UnityEditor;

namespace PocketArcade.Editor
{
    // Original packaged geometry, exported independently as OBJ, is read by the
    // UI renderer. No original behaviours/scripts or materials are imported.
    public sealed class ReferenceModelImporter : AssetPostprocessor
    {
        public static void EnsureReadable()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/ReferenceModels" }))
            {
                var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as ModelImporter;
                if (importer != null && !importer.isReadable) { importer.isReadable = true; importer.SaveAndReimport(); }
            }
        }

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Resources/ReferenceModels/")) return;
            var model = assetImporter as ModelImporter;
            if (model == null) return;
            model.isReadable = true;
            model.importAnimation = false;
            model.materialImportMode = ModelImporterMaterialImportMode.None;
            model.importCameras = false;
            model.importLights = false;
        }
    }
}

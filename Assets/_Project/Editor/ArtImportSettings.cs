using UnityEditor;
using UnityEngine;

namespace WastelandDominion.EditorTools
{
    /// <summary>
    /// Deterministic import settings for the CC0 art shipped in Resources.
    ///
    /// The terrain painter reads pixel data at runtime (GetPixels), which requires Read/Write
    /// enabled. That flag lives in the .meta importer settings, not in code, so it is applied
    /// here instead of being a step someone has to remember to click.
    /// </summary>
    public class ArtImportSettings : AssetPostprocessor
    {
        const string ArtRoot = "Assets/_Project/Resources/Art/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot)) return;

            TextureImporter importer = (TextureImporter)assetImporter;

            // Guard against clobbering a designer's manual tweak on every reimport.
            if (importer.userData == "wd-art-v1") return;

            importer.textureType = TextureImporterType.Default;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = 512;
            importer.mipmapEnabled = true;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;

            // Required by the terrain painter: it multiplies this texture into the albedo at runtime.
            importer.isReadable = true;

            importer.userData = "wd-art-v1";
            Debug.Log("[WD][ART] import configurado: " + assetPath);
        }
    }
}

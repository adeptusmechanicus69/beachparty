using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Polymorph.EditorTools
{
    /// <summary>
    /// Any PNG in Assets/Resources/Characters, VFX or UI is imported as crisp pixel art:
    /// Sprite, Point filter, no compression, no mipmaps, NO power-of-two resize, 64 PPU.
    /// Wrongly imported files are fixed automatically after scripts compile,
    /// or manually with the menu BEACH PARTY SWARM > Fix Art Import.
    /// </summary>
    public class PolymorphArtImporter : AssetPostprocessor
    {
        static bool IsArt(string path)
        {
            string p = path.Replace('\\', '/');
            return p.EndsWith(".png") &&
                   (p.Contains("/Resources/Characters/") || p.Contains("/Resources/VFX/") || p.Contains("/Resources/UI/") || p.Contains("/Resources/Props/"));
        }

        static void Apply(TextureImporter ti)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 4096;
            ti.spritePixelsPerUnit = 64;
        }

        static bool IsCorrect(TextureImporter ti) =>
            ti.textureType == TextureImporterType.Sprite &&
            ti.filterMode == FilterMode.Point &&
            ti.npotScale == TextureImporterNPOTScale.None &&
            ti.textureCompression == TextureImporterCompression.Uncompressed &&
            ti.maxTextureSize >= 4096 &&
            !ti.mipmapEnabled;

        // the pixel font: no anti-aliasing, so every glyph pixel stays a hard square
        void OnPreprocessAsset()
        {
            if (assetImporter is TrueTypeFontImporter fi && assetPath.Replace('\\', '/').Contains("/Resources/UI/"))
            {
                fi.fontRenderingMode = FontRenderingMode.HintedRaster;
                fi.fontTextureCase = FontTextureCase.Dynamic;
                fi.characterPadding = 1;
            }
        }

        // long music tracks stream from disk instead of being decompressed into RAM (there are several variants)
        void OnPreprocessAudio()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.Contains("/Resources/Audio/") || !System.IO.Path.GetFileName(p).StartsWith("bgm_")) return;
            var ai = (AudioImporter)assetImporter;
            var st = ai.defaultSampleSettings;
            st.loadType = AudioClipLoadType.Streaming;
            st.compressionFormat = AudioCompressionFormat.Vorbis;
            st.quality = 0.6f;
            ai.defaultSampleSettings = st;
            ai.loadInBackground = true;
        }

        void OnPreprocessTexture()
        {
            if (!IsArt(assetPath)) return;
            Apply((TextureImporter)assetImporter);
        }

        [InitializeOnLoadMethod]
        static void AutoFix() => EditorApplication.delayCall += () => Fix(false);

        [MenuItem("BEACH PARTY SWARM/Fix Art Import")]
        static void FixMenu() => Fix(true);

        static void Fix(bool force)
        {
            var paths = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources" })
                .Select(AssetDatabase.GUIDToAssetPath).Where(IsArt).ToList();
            int n = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var p in paths)
                {
                    if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
                    if (!force && IsCorrect(ti)) continue;
                    Apply(ti);
                    ti.SaveAndReimport();
                    n++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            if (n > 0 || force) Debug.Log($"[BEACH PARTY SWARM] Re-imported {n} art textures as pixel-art sprites.");
        }
    }
}

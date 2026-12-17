using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Game.Editor
{
    // Import settings of the battle art and the catalog that the game reads it from.
    internal sealed class BattleArtImport : AssetPostprocessor
    {
        private const string ArtRoot = "Assets/MythicalWars/Art/";
        private const string CatalogPath = "Assets/MythicalWars/Art/BattleArt.asset";

        public override uint GetVersion()
        {
            return 3;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot))
                return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            // Unity does not compress textures of such sizes when they have mip levels.
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            var fullCardArt = assetPath.StartsWith(ArtRoot + "CardIllustrations/", System.StringComparison.Ordinal);
            importer.textureCompression = fullCardArt ? TextureImporterCompression.Uncompressed
                : TextureImporterCompression.CompressedHQ;
            if (fullCardArt)
                importer.maxTextureSize = 4096;
            importer.spritePixelsPerUnit = 100;
            if (assetPath == ArtRoot + "Board/panel.png" || assetPath == ArtRoot + "Board/frame.png")
                importer.spriteBorder = new Vector4(24, 24, 24, 24);
        }

        [MenuItem("Mythical Wars/Rebuild art")]
        private static void Rebuild()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BattleArt>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<BattleArt>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.SetEntries(AssetDatabase.FindAssets("t:Sprite", new[] { ArtRoot.TrimEnd('/') })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, System.StringComparer.Ordinal)
                .Select(path => new KeyValuePair<string, Sprite>(
                    Path.ChangeExtension(path.Substring(ArtRoot.Length), null), AssetDatabase.LoadAssetAtPath<Sprite>(path))));
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }
    }
}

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
        private const string MapRoot = ArtRoot + "Map/";

        public override uint GetVersion()
        {
            return 4;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot))
                return;
            var importer = (TextureImporter)assetImporter;
            if (assetPath.StartsWith(MapRoot))
            {
                PreprocessMap(importer);
                return;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            // Unity does not compress textures of such sizes when they have mip levels.
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.spritePixelsPerUnit = 100;
            if (assetPath == ArtRoot + "Board/panel.png" || assetPath == ArtRoot + "Board/frame.png")
                importer.spriteBorder = new Vector4(24, 24, 24, 24);
        }

        // The world map is drawn by its own shaders: the masks and the flow are data, not colour, and none of it is
        // compressed, so the flow and the lights are not smeared (LivingMapEditor.cs:12-43 of the prototype).
        private void PreprocessMap(TextureImporter importer)
        {
            var name = Path.GetFileNameWithoutExtension(assetPath);
            var data = name == "living_map_mask" || name == "living_map_flow";
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            if (data)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
                importer.alphaIsTransparency = false;
                return;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.spritePixelsPerUnit = 100;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = name == "living_map_ship" ? (int)SpriteAlignment.BottomCenter : (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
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

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Game.Editor
{
    // Import settings of the sounds and the bank that the game plays them from.
    internal sealed class SoundImport : AssetPostprocessor
    {
        private const string SoundRoot = "Assets/MythicalWars/Sound/";
        private const string BankPath = "Assets/MythicalWars/Sound/SoundBank.asset";

        public override uint GetVersion()
        {
            return 3;
        }

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(SoundRoot))
                return;
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = true;
            importer.loadInBackground = false;
            importer.ambisonic = false;
            // Clips are short: decompressed once on load, they start without a delay.
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = .6f;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            // Normalized as Unity does by default: some clips of the sets are nearly silent. No public property for it;
            // set explicitly, so that a clip imported once without it gets it back.
            var serialized = new SerializedObject(importer);
            serialized.FindProperty("m_Normalize").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("Mythical Wars/Rebuild sound")]
        private static void Rebuild()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<SoundBank>();
                AssetDatabase.CreateAsset(bank, BankPath);
            }
            bank.SetEntries(AssetDatabase.FindAssets("t:AudioClip", new[] { SoundRoot.TrimEnd('/') })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(path => (Path: path, Name: Path.GetFileNameWithoutExtension(path)))
                .Where(clip => clip.Name.LastIndexOf('-') > 0)
                .GroupBy(clip => clip.Name.Substring(0, clip.Name.LastIndexOf('-')))
                .OrderBy(group => group.Key, System.StringComparer.Ordinal)
                .Select(group => new KeyValuePair<string, AudioClip[]>(group.Key, group
                    .OrderBy(clip => int.TryParse(clip.Name.Substring(clip.Name.LastIndexOf('-') + 1), out var number) ? number : int.MaxValue)
                    .Select(clip => AssetDatabase.LoadAssetAtPath<AudioClip>(clip.Path))
                    .ToArray())));
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
        }
    }
}

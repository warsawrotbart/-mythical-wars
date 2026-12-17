#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Game
{
    internal static class StoryDialoguePrefabBuilder
    {
        private const string Root = "Assets/MythicalWars/Resources/Story/SC03/";

        [MenuItem("Mythical Wars/Story/Rebuild Dialogue Panel")]
        public static void Build()
        {
            var textures = Array.ConvertAll(WarriorIntro.PanelArt,
                name => AssetDatabase.LoadAssetAtPath<Texture2D>(Root + name + ".png"));
            if (Array.Exists(textures, texture => texture == null))
                throw new InvalidOperationException("Missing SC-03 dialogue panel textures.");

            var parent = new GameObject("Dialogue build", typeof(RectTransform));
            try
            {
                var panel = StoryDialoguePanel.BuildLayout(parent.transform, textures);
                if (PrefabUtility.SaveAsPrefabAsset(panel.gameObject, Root + "DialoguePanel.prefab") == null)
                    throw new InvalidOperationException("Could not save SC-03 DialoguePanel.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(parent);
            }
        }
    }
}
#endif

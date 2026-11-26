using System;
using TMPro;
using UnityEngine;

namespace MythicalWars.Game
{
    internal static class SettingsPanel
    {
        public const float Height = 356;

        public static void Create(Transform parent, BattleArt art, float x, float y, float width)
        {
            Switch(parent, art, x, y, width, () => "Темп: " + (GameSettings.Fast ? "быстрый" : "обычный"), () => GameSettings.Fast = !GameSettings.Fast);
            Switch(parent, art, x, y + 116, width, () => "Движение: " + (GameSettings.ReducedMotion ? "меньше" : "полное"),
                () => GameSettings.ReducedMotion = !GameSettings.ReducedMotion);
            Switch(parent, art, x, y + 232, width, () => SoundCues.VolumeLabel(GameSettings.Volume),
                () => GameSettings.Volume = SoundCues.NextVolume(GameSettings.Volume));
        }

        private static void Switch(Transform parent, BattleArt art, float x, float y, float width, Func<string> text, Action toggle)
        {
            TextMeshProUGUI label = null;
            label = Ui.Button("Switch", parent, art["Board/panel"], Ui.Dark, text(), 40, x, y, width, 96, () =>
            {
                toggle();
                label.text = text();
            }).GetComponentInChildren<TextMeshProUGUI>();
        }
    }
}

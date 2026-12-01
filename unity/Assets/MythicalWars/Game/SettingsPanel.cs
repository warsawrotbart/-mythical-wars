using System;
using TMPro;
using UnityEngine;

namespace MythicalWars.Game
{
    internal static class SettingsPanel
    {
        public const float Height = 472;

        public static void Create(Transform parent, BattleArt art, float x, float y, float width, Action onLanguageChanged = null)
        {
            string Pace() => GameSettings.Fast
                ? CardLocalization.Text("Темп: быстрый", "Тэмп: хуткі", "Tempo: szybkie", "Pace: fast")
                : CardLocalization.Text("Темп: обычный", "Тэмп: звычайны", "Tempo: normalne", "Pace: normal");
            string Motion() => GameSettings.ReducedMotion
                ? CardLocalization.Text("Движение: меньше", "Рух: менш", "Animacje: ograniczone", "Motion: reduced")
                : CardLocalization.Text("Движение: полное", "Рух: поўны", "Animacje: pełne", "Motion: full");
            string Volume()
            {
                var volume = GameSettings.Volume;
                return volume == 0
                    ? CardLocalization.Text("Звук: выкл", "Гук: выкл", "Dźwięk: wył.", "Sound: off")
                    : CardLocalization.Text($"Звук: {volume}%", $"Гук: {volume}%", $"Dźwięk: {volume}%", $"Sound: {volume}%");
            }

            var pace = Switch(parent, art, x, y, width, Pace, () => GameSettings.Fast = !GameSettings.Fast);
            var motion = Switch(parent, art, x, y + 116, width, Motion, () => GameSettings.ReducedMotion = !GameSettings.ReducedMotion);
            var sound = Switch(parent, art, x, y + 232, width, Volume,
                () => GameSettings.Volume = SoundCues.NextVolume(GameSettings.Volume));
            if (onLanguageChanged != null)
                Switch(parent, art, x, y + 348, width, LanguageLabel, () =>
                {
                    CardLocalization.NextLanguage();
                    pace.text = Pace();
                    motion.text = Motion();
                    sound.text = Volume();
                    onLanguageChanged();
                });
        }

        private static string LanguageLabel() =>
            CardLocalization.Text("Язык", "Мова", "Język", "Language") + ": " + CardLocalization.LanguageName;

        private static TextMeshProUGUI Switch(Transform parent, BattleArt art, float x, float y, float width, Func<string> text, Action toggle)
        {
            TextMeshProUGUI label = null;
            label = Ui.Button("Switch", parent, art["Board/panel"], Ui.Dark, text(), 40, x, y, width, 96, () =>
            {
                toggle();
                label.text = text();
            }).GetComponentInChildren<TextMeshProUGUI>();
            return label;
        }
    }
}

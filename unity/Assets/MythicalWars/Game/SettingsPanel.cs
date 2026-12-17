using System;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal static class SettingsPanel
    {
        public const float Height = 472;

        public static void Create(Transform parent, BattleArt art, float x, float y, float width, Action onLanguageChanged = null)
        {
            string Pace() => GameSettings.Cinematic
                ? CardLocalization.Text("Темп: плавный ×0,75", "Тэмп: павольны ×0,75", "Tempo: wolne ×0,75", "Pace: cinematic ×0.75")
                : GameSettings.Fast
                ? CardLocalization.Text("Темп: быстрый ×1,5", "Тэмп: хуткі ×1,5", "Tempo: szybkie ×1,5", "Pace: fast ×1.5")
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

            var pace = Switch(parent, art, x, y, width, Pace, GameSettings.CyclePace);
            var motion = Switch(parent, art, x, y + 75, width, Motion, () => GameSettings.ReducedMotion = !GameSettings.ReducedMotion);
            var sound = Switch(parent, art, x, y + 150, width, Volume,
                () => GameSettings.Volume = SoundCues.NextVolume(GameSettings.Volume));
            string Music() => GameSettings.MusicEnabled
                ? CardLocalization.Text("Музыка: вкл", "Музыка: укл", "Muzyka: wł.", "Music: on")
                : CardLocalization.Text("Музыка: выкл", "Музыка: выкл", "Muzyka: wył.", "Music: off");
            string MusicVolume() => CardLocalization.Text("Громкость музыки", "Гучнасць музыкі", "Głośność muzyki", "Music volume")
                + $" · {GameSettings.MusicVolume}%";
            var panel = Ui.Window("Music volume panel", parent, art["Board/panel"], x, y + 299, width, 76);
            var volumeLabel = Ui.Text("Music volume", panel, MusicVolume(), 23, 18, 8, width - 36, 27, Ui.Gold);
            var sliderArea = Ui.Panel("Music slider", panel, null, Color.clear, 24, 37, width - 48, 28, true).rectTransform;
            var track = Ui.Panel("Track", sliderArea, null, new Color(.21f, .14f, .08f), 9, 9, width - 66, 10, true);
            var fill = Ui.Panel("Volume fill", track.transform, null, Ui.Gold, 0, 0, width - 66, 10);
            var handleArea = Ui.Rect("Handle area", sliderArea, 9, 14, width - 66, 0);
            var handle = Ui.Image("Volume handle", handleArea, EffectSprites.Disc, -6, -8, 12, 16, true);
            handle.color = Ui.Gold;
            var slider = sliderArea.gameObject.AddComponent<Slider>();
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(GameSettings.MusicVolume);
            void Fill(float value)
            {
                fill.rectTransform.sizeDelta = new Vector2((width - 66) * value / 100f, 10);
                Ui.Place(fill.rectTransform, 0, 0);
            }
            Fill(slider.value);
            slider.onValueChanged.AddListener(value =>
            {
                Fill(value);
                GameSettings.SetMusic(GameSettings.MusicEnabled, Mathf.RoundToInt(value));
                volumeLabel.text = MusicVolume();
            });
            TextMeshProUGUI language = null;
            void SetMusicPanel(bool animate)
            {
                var open = GameSettings.MusicEnabled;
                Tween.StopAll(panel);
                panel.gameObject.SetActive(open);
                panel.localScale = Vector3.one;
                if (open && animate && !GameSettings.ReducedMotion)
                {
                    panel.localScale = new Vector3(1, .2f, 1);
                    Tween.ScaleY(panel, 1, .18f, Ease.OutCubic, useUnscaledTime: true);
                }
                if (language != null)
                    Ui.Place((RectTransform)language.transform.parent, x, y + (open ? 383 : 300));
            }
            var music = Switch(parent, art, x, y + 225, width, Music, () =>
            {
                GameSettings.SetMusic(!GameSettings.MusicEnabled, GameSettings.MusicVolume);
                SetMusicPanel(true);
            });
            if (onLanguageChanged != null)
                language = Switch(parent, art, x, y + 383, width, LanguageLabel, () =>
                {
                    CardLocalization.NextLanguage();
                    pace.text = Pace();
                    motion.text = Motion();
                    sound.text = Volume();
                    music.text = Music();
                    volumeLabel.text = MusicVolume();
                    onLanguageChanged();
                });
            SetMusicPanel(false);
        }

        private static string LanguageLabel() =>
            CardLocalization.Text("Язык", "Мова", "Język", "Language") + ": " + CardLocalization.LanguageName;

        private static TextMeshProUGUI Switch(Transform parent, BattleArt art, float x, float y, float width, Func<string> text, Action toggle)
        {
            TextMeshProUGUI label = null;
            label = Ui.Button("Switch", parent, art["Board/panel"], Ui.Dark, text(), 32, x, y, width, 66, () =>
            {
                toggle();
                label.text = text();
            }).GetComponentInChildren<TextMeshProUGUI>();
            return label;
        }
    }
}

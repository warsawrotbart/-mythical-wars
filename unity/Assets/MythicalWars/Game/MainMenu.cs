using System;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal static class MainMenu
    {
        private const float X = 150;
        private const float Width = 620;

        public static void Show(RectTransform stage, BattleArt art, Action onPlay, Action onQuit)
        {
            Backdrop.Create(stage, art);
            Title(stage);
            var main = Ui.Rect("Main", stage, 0, 0, Ui.Width, Ui.Height);
            var settings = Ui.Rect("Settings", stage, 0, 0, Ui.Width, Ui.Height);
            SettingsPanel.Create(settings, art, X, 520, Width);
            Item(settings, "Назад", 520 + SettingsPanel.Height, 0, () =>
            {
                settings.gameObject.SetActive(false);
                main.gameObject.SetActive(true);
            });
            settings.gameObject.SetActive(false);
            Item(main, "Играть", 520, 0, onPlay);
            Item(main, "Настройки", 620, 1, () =>
            {
                main.gameObject.SetActive(false);
                settings.gameObject.SetActive(true);
            });
            Item(main, "Выход", 720, 2, onQuit);
        }

        private static void Title(RectTransform stage)
        {
            var title = Ui.Rect("Title", stage, 0, 0, Ui.Width, Ui.Height);
            Ui.Title("Name", title, "Мифические\nвойны", 128, X, 130, 800, 270).alignment = TextAlignmentOptions.Left;
            var line = Ui.Line(title, X - 110, 424, 760);
            Ui.PopIn(title, title.gameObject.AddComponent<CanvasGroup>());
            if (GameSettings.ReducedMotion)
                return;
            line.rectTransform.localScale = new Vector3(0, 1, 1);
            Tween.ScaleX(line.rectTransform, 1, 1.2f, Ease.OutCubic);
        }

        // Only words: the line lights up under the pointer.
        private static void Item(RectTransform parent, string text, float y, int index, Action onClick)
        {
            var zone = Ui.Panel(text, parent, null, Color.clear, X, y, Width, 88, true);
            var button = zone.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => onClick());
            var label = Ui.Title("Label", zone.transform, text, 58, 0, 0, Width, 84);
            label.alignment = TextAlignmentOptions.Left;
            var line = Ui.Line(zone.transform, -120, 84, Width, new Color(.35f, .27f, .17f));
            zone.gameObject.AddComponent<ButtonMotion>().Bind(button, label, line);
            Ui.PopIn(zone.transform, zone.gameObject.AddComponent<CanvasGroup>(), .35f + index * .12f);
        }
    }
}

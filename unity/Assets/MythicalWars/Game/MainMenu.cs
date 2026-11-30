using System;
using System.Collections.Generic;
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

        private const float Top = 480;
        private const float Step = 84;
        private static string Abandon() => CardLocalization.Text(
            "Незаконченная партия будет брошена.", "Няскончаная партыя будзе пакінутая.",
            "Niedokończona partia zostanie porzucona.", "Your unfinished game will be abandoned.");

        private static string StartNew() => CardLocalization.Text("Начать новую", "Пачаць новую", "Rozpocznij nową", "Start a new game");
        private static string GameTitle() => CardLocalization.Text("Мифические\nвойны", "Міфічныя\nвойны", "Mityczne\nwojny", "Mythical\nWars");

        // With an unfinished battle "continue" comes first, and a new battle asks to abandon it; the collection keeps it.
        public static void Show(RectTransform stage, BattleArt art, Action onContinue, Action onPlay, Action onTraining, Action onCollection,
            Action onQuit, string notice)
        {
            Backdrop.Create(stage, art);
            var title = Title(stage);
            var labels = new List<(TextMeshProUGUI Label, Func<string> Text)>();
            void AddItem(RectTransform parent, Func<string> text, float y, int order, Action click)
            {
                labels.Add((Item(parent, text(), y, order, click), text));
            }

            void RefreshLanguage()
            {
                title.text = GameTitle();
                foreach (var (label, text) in labels)
                    label.text = text();
            }
            var main = Ui.Rect("Main", stage, 0, 0, Ui.Width, Ui.Height);
            var settings = Ui.Rect("Settings", stage, 0, 0, Ui.Width, Ui.Height);
            SettingsPanel.Create(settings, art, X, 410, Width, RefreshLanguage);
            AddItem(settings, () => CardLocalization.Text("Назад", "Назад", "Wróć", "Back"), 410 + SettingsPanel.Height, 0, () =>
            {
                settings.gameObject.SetActive(false);
                main.gameObject.SetActive(true);
            });
            settings.gameObject.SetActive(false);
            var index = 0;
            if (onContinue != null)
            {
                AddItem(main, () => CardLocalization.Text("Продолжить", "Працягнуць", "Kontynuuj", "Continue"), Top, index++, onContinue);
                var play = onPlay;
                var training = onTraining;
                onPlay = () => Confirm(stage, art, Abandon(), StartNew(), play);
                onTraining = () => Confirm(stage, art, Abandon(), StartNew(), training);
            }
            AddItem(main, () => CardLocalization.Text("Играть", "Гуляць", "Graj", "Play"), Top + index * Step, index++, onPlay);
            AddItem(main, () => CardLocalization.Text("Тренировочный бой", "Трэніровачны бой", "Walka treningowa", "Training battle"), Top + index * Step, index++, onTraining);
            AddItem(main, () => CardLocalization.Text("Коллекция", "Калекцыя", "Kolekcja", "Collection"), Top + index * Step, index++, onCollection);
            AddItem(main, () => CardLocalization.Text("Настройки", "Налады", "Ustawienia", "Settings"), Top + index * Step, index++, () =>
            {
                main.gameObject.SetActive(false);
                settings.gameObject.SetActive(true);
            });
            AddItem(main, () => CardLocalization.Text("Выход", "Выхад", "Wyjdź", "Quit"), Top + index * Step, index, onQuit);
            if (notice != null)
                Ui.Text("Notice", stage, notice, 26, X, 1000, 1620, 72, Ui.Gold, TextAlignmentOptions.Left);
        }

        // The one confirmation window of the game.
        public static void Confirm(RectTransform stage, BattleArt art, string question, string action, Action onConfirm)
        {
            var shade = Ui.Panel("Confirm", stage, null, new Color(0, 0, 0, .72f), 0, 0, Ui.Width, Ui.Height, true);
            EscapeClose.Add(shade.gameObject, () => UnityEngine.Object.Destroy(shade.gameObject));
            var window = Ui.Rect("Window", shade.transform, 0, 0, Ui.Width, Ui.Height);
            Ui.Window("Panel", window, art["Board/panel"], 560, 360, 800, 340);
            // The question may hold a deck name: tags in it are not markup.
            Ui.Text("Question", window, question, 40, 600, 410, 720, 110).richText = false;
            Ui.Line(window, 620, 540, 680);
            Ui.Button("Confirm", window, art["Board/panel"], Ui.Chosen, action, 40, 610, 570, 340, 96, () =>
            {
                UnityEngine.Object.Destroy(shade.gameObject);
                onConfirm();
            });
            Ui.Button("Cancel", window, art["Board/panel"], Ui.Dark, CardLocalization.Text("Отмена", "Скасаваць", "Anuluj", "Cancel"), 40, 970, 570, 340, 96,
                () => UnityEngine.Object.Destroy(shade.gameObject));
            Ui.PopIn(window, window.gameObject.AddComponent<CanvasGroup>());
        }

        private static TextMeshProUGUI Title(RectTransform stage)
        {
            var title = Ui.Rect("Title", stage, 0, 0, Ui.Width, Ui.Height);
            var label = Ui.Title("Name", title, GameTitle(), 128, X, 130, 800, 270);
            label.alignment = TextAlignmentOptions.Left;
            var line = Ui.Line(title, X - 110, 424, 760);
            Ui.PopIn(title, title.gameObject.AddComponent<CanvasGroup>());
            if (GameSettings.ReducedMotion)
                return label;
            line.rectTransform.localScale = new Vector3(0, 1, 1);
            Tween.ScaleX(line.rectTransform, 1, 1.2f, Ease.OutCubic);
            return label;
        }

        // Only words: the line lights up under the pointer.
        private static TextMeshProUGUI Item(RectTransform parent, string text, float y, int index, Action onClick)
        {
            var zone = Ui.Panel(text, parent, null, Color.clear, X, y, Width, 80, true);
            var button = zone.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => onClick());
            var label = Ui.Title("Label", zone.transform, text, 54, 0, 0, Width, 76);
            label.alignment = TextAlignmentOptions.Left;
            var line = Ui.Line(zone.transform, -120, 76, Width, new Color(.35f, .27f, .17f));
            zone.gameObject.AddComponent<ButtonMotion>().Bind(button, label, line);
            Ui.PopIn(zone.transform, zone.gameObject.AddComponent<CanvasGroup>(), .35f + index * .12f);
            return label;
        }
    }
}

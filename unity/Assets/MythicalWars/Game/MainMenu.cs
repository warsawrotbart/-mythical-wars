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
        private const float X = 16;
        private const float Width = 577;
        private static bool _opened;
        private static string Abandon() => CardLocalization.Text(
            "Незаконченная партия будет брошена.", "Няскончаная партыя будзе пакінутая.",
            "Niedokończona partia zostanie porzucona.", "Your unfinished game will be abandoned.");

        private static string StartNew() => CardLocalization.Text("Начать новую", "Пачаць новую", "Rozpocznij nową", "Start a new game");
        private static string GameTitle() => CardLocalization.Text("Мифические\nвойны", "Міфічныя\nвойны", "Mityczne\nwojny", "Mythical\nWars");

        // With an unfinished battle "continue" comes first, and a new battle asks to abandon it; the collection keeps it.
        public static void Show(RectTransform stage, BattleArt art, Action onContinue, Action onPlay, Action onTraining, Action onCollection,
            Action onStory, Action onQuit, string notice)
        {
            Backdrop.Create(stage, art, true);
            var host = Ui.Rect("Hanging menu", stage, 65, 20, 692, 1038);
            var sheet = LinenKit.Sheet(host, 0, 0, 692);
            var title = LinenKit.Heading(sheet, GameTitle(), new Rect(14, 4, 581, 184));
            title.fontSize = title.fontSizeMax = 88;
            for (int i = -4; i <= 4; i++)
                Diamond(sheet, 304 + i * 26, 209, i == 0 ? 20 : i % 2 == 0 ? 11 : 6, LinenKit.Wine);
            var step = onContinue == null ? 92 : 81;
            const int Top = 250;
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
            var main = Ui.Rect("Main", sheet, 0, 0, 609, 893);
            var settings = Ui.Rect("Settings", sheet, 0, 0, 609, 893);
            SettingsPanel.Create(settings, art, X, 251, Width, RefreshLanguage);
            AddItem(settings, () => CardLocalization.Text("Назад", "Назад", "Wróć", "Back"), 251 + SettingsPanel.Height, 0, () =>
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
            AddItem(main, () => CardLocalization.Text("Сюжет", "Сюжэт", "Fabuła", "Story"), Top + index * step, index++, onStory);
            AddItem(main, () => CardLocalization.Text("Вольный бой", "Вольны бой", "Wolna bitwa", "Free Battle"), Top + index * step, index++, onPlay);
            AddItem(main, () => CardLocalization.Text("Тренировочный бой", "Трэніровачны бой", "Walka treningowa", "Training battle"), Top + index * step, index++, onTraining);
            AddItem(main, () => CardLocalization.Text("Коллекция", "Калекцыя", "Kolekcja", "Collection"), Top + index * step, index++, onCollection);
            AddItem(main, () => CardLocalization.Text("Настройки", "Налады", "Ustawienia", "Settings"), Top + index * step, index++, () =>
            {
                main.gameObject.SetActive(false);
                settings.gameObject.SetActive(true);
            });
            AddItem(main, () => CardLocalization.Text("Выход", "Выхад", "Wyjdź", "Quit"), Top + index * step, index, onQuit);
            if (notice != null)
                {
                var strip = Ui.Panel("Message", stage, null, new Color(0, 0, 0, .8f), 774, 941, 1110, 102);
                Ui.Text("Notice", strip.transform, notice, 26, 20, 5, 1070, 92, Ui.Gold);
            }
            if (!_opened && !GameSettings.ReducedMotion)
                Unroll(host);
            _opened = true;
        }

        // The one confirmation window of the game.
        public static GameObject Confirm(RectTransform stage, BattleArt art, string question, string action, Action onConfirm)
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
            return shade.gameObject;
        }

        private static void Unroll(RectTransform host)
        {
            var mask = host.gameObject.AddComponent<RectMask2D>();
            var group = host.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = group.interactable = false;
            var fold = Ui.Rect("Fold", host, 48, 0, 596, 30);
            Ui.Panel("Shadow", fold, null, new Color32(63, 35, 18, 180), 0, 0, 596, 30);
            Ui.Panel("Roll", fold, null, new Color32(193, 153, 101, 255), 0, 4, 596, 20);
            Ui.Panel("Light", fold, null, new Color32(238, 210, 165, 255), 0, 8, 596, 6);
            void Reveal(float height)
            {
                mask.padding = new Vector4(0, 1038 - height, 0, 0);
                Ui.Place(fold, 48, height - 30);
                fold.localScale = new Vector3(1, Mathf.Clamp01((1038 - height) / 85), 1);
            }
            Reveal(115);
            Tween.Custom(host, 115, 1038, 1.4f, (_, value) => Reveal(value), Ease.InOutSine,
                startDelay: .25f).OnComplete(() =>
                {
                    if (!host) return;
                    mask.enabled = false;
                    fold.gameObject.SetActive(false);
                    group.blocksRaycasts = group.interactable = true;
                });
        }

        private static void Diamond(Transform parent, float x, float y, float size, Color color)
        {
            var mark = Ui.Panel("Stitch", parent, null, color, x - size / 2, y - size / 2, size, size);
            mark.transform.localRotation = Quaternion.Euler(0, 0, 45);
        }

        private static TextMeshProUGUI Item(RectTransform parent, string text, float y, int index, Action onClick)
        {
            var zone = Ui.Panel(text, parent, null, Color.clear, X, y, Width, 80, true);
            var button = zone.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => onClick());
            var band = Ui.Panel("Band", zone.transform, null, new Color32(104, 23, 28, 232), 0, 3, Width, 74);
            Diamond(band.transform, 30, 37, 12, LinenKit.Cream);
            Diamond(band.transform, Width - 30, 37, 12, LinenKit.Cream);
            var label = LinenKit.Heading(zone.transform, text, new Rect(50, 0, Width - 100, 80));
            label.fontSize = label.fontSizeMax = 46;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            void Highlight()
            {
                foreach (Transform row in parent)
                {
                    var ribbon = row.Find("Band");
                    if (!ribbon) continue;
                    bool active = row == zone.transform;
                    ribbon.gameObject.SetActive(active);
                    row.Find("Heading").GetComponent<TextMeshProUGUI>().color = active ? LinenKit.Cream : LinenKit.Ink;
                }
            }
            band.gameObject.SetActive(false);
            if (index == 0) Highlight();
            var trigger = zone.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var hover = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
            hover.callback.AddListener(_ => Highlight());
            trigger.triggers.Add(hover);
            return label;
        }
    }
}

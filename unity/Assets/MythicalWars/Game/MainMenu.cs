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
        internal static string Abandon() => CardLocalization.Text(
            "Незаконченная партия будет брошена.", "Няскончаная партыя будзе пакінутая.",
            "Niedokończona partia zostanie porzucona.", "Your unfinished game will be abandoned.");

        internal static string StartNew() => CardLocalization.Text("Начать новую", "Пачаць новую", "Rozpocznij nową", "Start a new game");
        private static string GameTitle() => CardLocalization.Text("Мифические\nвойны", "Міфічныя\nвойны", "Mityczne\nwojny", "Mythical\nWars");

        // The banner hangs from a forged bar behind the name and the items; its tail is cut in the sprite.
        private const float BannerX = 96, BannerWidth = 800, BannerHeight = 1040, BannerHem = 4;
        private const float BarY = 36, BarWidth = 860, BarHeight = 18, BarRivet = 24;
        private static readonly Color BannerCloth = new Color32(58, 43, 26, 235);
        private static readonly Color BannerBar = new Color32(52, 38, 22, 255);

        // An item: a rhombus before the words, a ribbon under them.
        private const float GemSize = 16, GemGlow = 44, LabelX = 34;
        private const float RibbonX = -26, RibbonY = 6, RibbonReach = 52, RibbonHeight = 64, RibbonEnd = 48;

        // With an unfinished battle "continue" comes first, and a free battle asks to abandon it; the map and the collection keep it.
        public static void Show(RectTransform stage, BattleArt art, Action onContinue, Action onPlay, Action onFreeBattle, Action onCollection,
            Action onQuit, string notice)
        {
            Backdrop.Create(stage, art);
            Banner(stage);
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
                var freeBattle = onFreeBattle;
                onFreeBattle = () => Confirm(stage, art, Abandon(), StartNew(), freeBattle);
            }
            AddItem(main, () => CardLocalization.Text("Играть", "Гуляць", "Graj", "Play"), Top + index * Step, index++, onPlay);
            // The free battle has no translations yet.
            AddItem(main, () => "Вольный бой", Top + index * Step, index++, onFreeBattle);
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
            Ui.Divider(window, 620, 540, 680);
            Ui.Button("Confirm", window, art["Board/panel"], Ui.Chosen, action, 40, 610, 570, 340, 96, () =>
            {
                UnityEngine.Object.Destroy(shade.gameObject);
                onConfirm();
            });
            Ui.Button("Cancel", window, art["Board/panel"], Ui.Dark, CardLocalization.Text("Отмена", "Скасаваць", "Anuluj", "Cancel"), 40, 970, 570, 340, 96,
                () => UnityEngine.Object.Destroy(shade.gameObject));
            Ui.PopIn(window, window.gameObject.AddComponent<CanvasGroup>());
        }

        // Cloth on a gold hem, hanging from a bar with a rivet at each end. It stands still.
        private static void Banner(RectTransform stage)
        {
            var banner = Ui.Rect("Banner", stage, 0, 0, Ui.Width, Ui.Height);
            Sliced(Ui.Panel("Hem", banner, EffectSprites.Pennant, new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, .45f), BannerX - BannerHem, 0,
                BannerWidth + BannerHem * 2, BannerHeight + BannerHem));
            var cloth = Sliced(Ui.Panel("Cloth", banner, EffectSprites.Pennant, BannerCloth, BannerX, 0, BannerWidth, BannerHeight));
            // The grain is cut by the cloth: in the cut of the tail it would lie on the dark.
            cloth.gameObject.AddComponent<Mask>();
            Ui.Panel("Grain", cloth.transform, EffectSprites.Grain, new Color(1, 1, 1, .025f), 0, 0, BannerWidth, BannerHeight).type = Image.Type.Tiled;
            var barX = BannerX + (BannerWidth - BarWidth) / 2;
            Ui.Panel("Bar", banner, null, BannerBar, barX, BarY, BarWidth, BarHeight);
            // The borders of the bar meet in its middle.
            Sliced(Ui.Panel("Forged", banner, EffectSprites.Forged, Ui.Bronze, barX, BarY, BarWidth, BarHeight)).pixelsPerUnitMultiplier =
                EffectSprites.Forged.border.y * 2 / BarHeight;
            var rivetY = BarY + (BarHeight - BarRivet) / 2;
            Ui.Panel("Rivet", banner, EffectSprites.Rivet, Ui.GoldLit, barX - BarRivet / 4, rivetY, BarRivet, BarRivet);
            Ui.Panel("Rivet", banner, EffectSprites.Rivet, Ui.GoldLit, barX + BarWidth - BarRivet * 3 / 4, rivetY, BarRivet, BarRivet);
        }

        private static TextMeshProUGUI Title(RectTransform stage)
        {
            var title = Ui.Rect("Title", stage, 0, 0, Ui.Width, Ui.Height);
            var label = Ui.Heading("Name", title, GameTitle(), 128, X, 130, 800, 270);
            label.alignment = TextAlignmentOptions.Left;
            var line = Ui.Divider(title, BannerX + 30, 424, BannerWidth - 60);
            Ui.PopIn(title, title.gameObject.AddComponent<CanvasGroup>());
            if (GameSettings.ReducedMotion)
                return label;
            line.rectTransform.localScale = new Vector3(0, 1, 1);
            Tween.ScaleX(line.rectTransform, 1, 1.2f, Ease.OutCubic);
            return label;
        }

        // Words over a line: under the pointer a ribbon comes up, the rhombus before them lights up and they step aside.
        private static TextMeshProUGUI Item(RectTransform parent, string text, float y, int index, Action onClick)
        {
            var zone = Ui.Panel(text, parent, null, Color.clear, X, y, Width, 80, true);
            var button = zone.gameObject.AddComponent<PlateButton>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => onClick());
            var ribbon = Sliced(Ui.Panel("Ribbon", zone.transform, EffectSprites.Ribbon, Color.clear, RibbonX, RibbonY, Width + RibbonReach, RibbonHeight));
            // Pressed, the straight part of the ribbon sinks; its cut ends stay.
            var inset = Sliced(Ui.Panel("Inset", zone.transform, EffectSprites.Inset, Color.clear, RibbonX + RibbonEnd, RibbonY,
                Width + RibbonReach - RibbonEnd * 2, RibbonHeight));
            inset.enabled = false;
            var line = Ui.Line(zone.transform, RibbonX, 76, Width + RibbonReach, ButtonLook.MenuLine);
            var content = Ui.Rect("Content", zone.transform, 0, 0, Width, 80);
            var gem = Ui.Panel("Gem", content, EffectSprites.Gem, ButtonLook.MenuGem, 0, RibbonY + (RibbonHeight - GemSize) / 2, GemSize, GemSize);
            Ui.Light("Glow", gem.transform, EffectSprites.Dot, Color.clear, (GemSize - GemGlow) / 2, (GemSize - GemGlow) / 2, GemGlow, GemGlow);
            var label = Ui.Title("Label", content, text, 54, LabelX, 0, Width - LabelX, 76);
            label.alignment = TextAlignmentOptions.Left;
            zone.gameObject.AddComponent<ButtonMotion>().Bind(button, ButtonKind.MenuItem, label, line, ribbon, content, gem, null, inset);
            Ui.PopIn(zone.transform, zone.gameObject.AddComponent<CanvasGroup>(), .35f + index * .12f);
            return label;
        }

        private static Image Sliced(Image image)
        {
            image.type = Image.Type.Sliced;
            return image;
        }
    }
}

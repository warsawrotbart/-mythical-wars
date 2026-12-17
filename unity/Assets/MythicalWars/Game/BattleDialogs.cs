using System;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Battle;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal static class BattleDialogs
    {
        private const float CardWidth = 190;

        public static void Mulligan(RectTransform stage, BattleArt art, IReadOnlyList<HandCard> hand, Action<List<string>> onConfirm,
            string notice = null)
        {
            var dialog = Window(stage, CardLocalization.Text("Начальная замена карт", "Пачатковая замена карт", "Wymiana kart początkowych", "Starting hand"), CardLocalization.Text("Нажмите на карты, которые хотите заменить", "Націсніце на карты, якія хочаце замяніць", "Kliknij karty, które chcesz wymienić", "Select the cards you want to replace"));
            Sound.Play(Sfx.Open);
            if (notice != null)
                Ui.Text("Notice", dialog, notice, 26, 160, 232, 1600, 96, Ui.Gold, TextAlignmentOptions.Center);
            var selected = new HashSet<string>();
            var x = 960 - (hand.Count * 250 - 30) / 2f;
            foreach (var card in hand)
            {
                var view = CardView.Create(dialog, art, card.CardId, card.Uid, 220);
                Ui.Place(view.Rect, x, 340);
                Ui.PopIn(view.Rect, view.gameObject.AddComponent<CanvasGroup>(), x / 6000);
                x += 250;
                if (card.IsCoin)
                    continue;
                view.Pointer.Clicked = () =>
                {
                    if (!selected.Add(card.Uid))
                        selected.Remove(card.Uid);
                    view.Glow(selected.Contains(card.Uid) ? Ui.Red : (Color?)null);
                };
            }
            Ui.Button("Confirm", dialog, art["Board/panel"], Ui.Chosen, CardLocalization.Text("Начать бой", "Пачаць бой", "Rozpocznij walkę", "Start battle"), 44, 735, 800, 450, 100, () =>
            {
                UnityEngine.Object.Destroy(dialog.gameObject);
                onConfirm(selected.ToList());
            });
        }

        // The answer is the reason of a refusal: the dialog stays open with what was chosen. Null choices mean a cancel.
        public static void Choose(RectTransform stage, BattleArt art, ChoiceSpec spec, Func<IReadOnlyDictionary<string, IReadOnlyList<string>>, string> onConfirm)
        {
            var dialog = Window(stage, spec.Title, "");
            Sound.Play(Sfx.Open);
            var problem = Ui.Text("Problem", dialog, "", 28, 160, 880, 1600, 44, Ui.Red);
            var selected = spec.Steps.ToDictionary(step => step.Key, step => new List<string>());
            Button confirm = null;
            void Check()
            {
                confirm.interactable = spec.Steps.All(step => selected[step.Key].Count >= step.Min && selected[step.Key].Count <= step.Max);
            }
            var y = 190f;
            foreach (var step in spec.Steps)
            {
                Ui.Text("Step", dialog, step.Title, 28, 160, y, 1600, 50, Color.white);
                var gap = Math.Min(CardWidth + 24, 1640f / Math.Max(1, step.Options.Count));
                var x = 960 - (gap * (step.Options.Count - 1) + CardWidth) / 2;
                var views = new Dictionary<string, CardView>();
                foreach (var option in step.Options)
                {
                    var view = CardView.Create(dialog, art, option.CardId, option.Id, spec.Steps.Count > 1 ? 150 : CardWidth);
                    Ui.Place(view.Rect, x, y + 56);
                    x += gap;
                    Ui.Text("Detail", view.transform, option.Detail, 16, 0, view.Rect.sizeDelta.y, view.Rect.sizeDelta.x, 40, Ui.Gold);
                    views.Add(option.Id, view);
                    var locked = step.Key != "fernOrder" && step.Min == step.Options.Count;
                    if (locked)
                        Toggle(step, selected[step.Key], option, views);
                    view.Pointer.Clicked = () =>
                    {
                        if (!locked)
                            Toggle(step, selected[step.Key], option, views);
                        Check();
                    };
                }
                y += spec.Steps.Count > 1 ? 340 : 420;
            }
            confirm = Ui.Button("Confirm", dialog, art["Board/panel"], Ui.Chosen, CardLocalization.Text("Выбрать", "Выбраць", "Wybierz", "Choose"), 36, 720, 930, 240, 80, () =>
            {
                problem.text = CardLocalization.Label(onConfirm(selected.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<string>)pair.Value.ToList())) ?? "");
                if (problem.text == "")
                    UnityEngine.Object.Destroy(dialog.gameObject);
                else
                    Sound.Play(Sfx.Denied);
            });
            Ui.Button("Cancel", dialog, art["Board/panel"], Ui.Dark, CardLocalization.Text("Отмена", "Скасаваць", "Anuluj", "Cancel"), 36, 980, 930, 240, 80, () =>
            {
                UnityEngine.Object.Destroy(dialog.gameObject);
                onConfirm(null);
            });
            Check();
        }

        private static void Toggle(ChoiceStep step, List<string> chosen, ChoiceOption option, Dictionary<string, CardView> views)
        {
            if (!chosen.Remove(option.Id))
            {
                if (step.Max == 1)
                    chosen.Clear();
                if (step.DistinctCardIds)
                    chosen.RemoveAll(id => step.Options.First(other => other.Id == id).CardId == option.CardId);
                if (chosen.Count < step.Max)
                    chosen.Add(option.Id);
            }
            foreach (var view in views)
            {
                var index = chosen.IndexOf(view.Key);
                view.Value.Glow(index >= 0 ? Ui.Green : (Color?)null);
                if (step.Key == "fernOrder")
                {
                    var detail = view.Value.transform.Find("Detail").GetComponent<TMPro.TextMeshProUGUI>();
                    detail.text = index < 0 ? "" : (index + 1).ToString();
                }
            }
        }

        public static void Result(RectTransform stage, BattleArt art, BattleWinner winner, Action onAgain, Action onMenu, Action onChooseDecks = null)
        {
            var title = winner == BattleWinner.Player ? CardLocalization.Text("Победа", "Перамога", "Zwycięstwo", "Victory") : winner == BattleWinner.Opponent ? CardLocalization.Text("Поражение", "Паражэнне", "Porażka", "Defeat") : CardLocalization.Text("Ничья", "Нічыя", "Remis", "Draw");
            var dialog = Window(stage, "", "");
            Sound.Play(winner == BattleWinner.Player ? Sfx.Victory : Sfx.Defeat);
            var color = winner == BattleWinner.Player ? Ui.Gold : Ui.Red;
            var label = Ui.Title("Result", dialog, title, 190, 160, 320, 1600, 230, color);
            foreach (var line in new[] { Ui.Line(dialog, 360, 320, 1200, color), Ui.Line(dialog, 360, 566, 1200, color) })
                if (!GameSettings.ReducedMotion)
                {
                    line.rectTransform.localScale = new Vector3(0, 1, 1);
                    Tween.ScaleX(line.rectTransform, 1, 1.1f, Ease.OutCubic);
                }
            if (!GameSettings.ReducedMotion)
                Tween.Custom(40f, 12f, 1.4f, value => label.characterSpacing = value, Ease.OutCubic);
            var hasDecks = onChooseDecks != null;
            Ui.Button("Again", dialog, art["Board/panel"], hasDecks ? Ui.Dark : Ui.Chosen,
                CardLocalization.Text("Ещё раз", "Яшчэ раз", "Zagraj ponownie", "Play again"), 44,
                hasDecks ? 340 : 560, 640, 380, 100, onAgain);
            if (hasDecks)
                Ui.Button("Decks", dialog, art["Board/panel"], Ui.Chosen,
                    CardLocalization.Text("Выбрать колоду", "Выбраць калоду", "Wybierz talię", "Choose a deck"), 40,
                    770, 640, 380, 100, onChooseDecks);
            Ui.Button("Menu", dialog, art["Board/panel"], Ui.Dark,
                CardLocalization.Text("В меню", "У меню", "Do menu", "Back to menu"), 44,
                hasDecks ? 1200 : 980, 640, 380, 100, onMenu);
        }

        public static void CampaignResult(RectTransform stage, BattleArt art, string title, string message,
            bool won, string button, Action onContinue)
        {
            var dialog = Window(stage, "", "");
            Sound.Play(won ? Sfx.Victory : Sfx.Defeat);
            Ui.Title("Result", dialog, title, 128, 160, 290, 1600, 190, won ? Ui.Gold : Ui.Red);
            Ui.Text("CampaignProgress", dialog, message, 42, 250, 500, 1420, 172);
            Ui.Button("Continue", dialog, art["Board/panel"], Ui.Chosen, button, 42, 735, 720, 450, 96, onContinue);
        }

        private static RectTransform Window(RectTransform stage, string title, string hint)
        {
            var shade = Ui.Panel("Dialog", stage, null, new Color(.02f, .018f, .015f, .86f), 0, 0, Ui.Width, Ui.Height, true);
            Ui.Title("Title", shade.transform, title, 64, 160, 80, 1600, 100);
            var group = shade.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            Tween.Alpha(group, 1, Motion.Window, useUnscaledTime: true);
            Ui.Text("Hint", shade.transform, hint, 28, 160, 180, 1600, 50, Color.white, TextAlignmentOptions.Center);
            return shade.rectTransform;
        }
    }
}

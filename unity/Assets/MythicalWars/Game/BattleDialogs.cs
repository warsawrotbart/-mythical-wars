using System;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Battle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal static class BattleDialogs
    {
        private const float CardWidth = 190;

        public static void Mulligan(RectTransform stage, BattleArt art, IReadOnlyList<HandCard> hand, Action<List<string>> onConfirm)
        {
            var dialog = Window(stage, "Начальная замена карт", "Нажмите на карты, которые хотите заменить");
            var selected = new HashSet<string>();
            var x = 960 - (hand.Count * 250 - 30) / 2f;
            foreach (var card in hand)
            {
                var view = CardView.Create(dialog, art, card.CardId, card.Uid, 220);
                Ui.Place(view.Rect, x, 340);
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
            Ui.Button("Confirm", dialog, art["Board/panel"], new Color32(34, 92, 48, 245), "Начать бой", 40, 760, 800, 400, 90, () =>
            {
                UnityEngine.Object.Destroy(dialog.gameObject);
                onConfirm(selected.ToList());
            });
        }

        // The answer is the reason of a refusal: the dialog stays open with what was chosen. Null choices mean a cancel.
        public static void Choose(RectTransform stage, BattleArt art, ChoiceSpec spec, Func<IReadOnlyDictionary<string, IReadOnlyList<string>>, string> onConfirm)
        {
            var dialog = Window(stage, spec.Title, "");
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
                    var locked = step.Min == step.Options.Count;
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
            confirm = Ui.Button("Confirm", dialog, art["Board/panel"], new Color32(34, 92, 48, 245), "Выбрать", 36, 720, 930, 240, 80, () =>
            {
                problem.text = onConfirm(selected.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<string>)pair.Value.ToList())) ?? "";
                if (problem.text == "")
                    UnityEngine.Object.Destroy(dialog.gameObject);
            });
            Ui.Button("Cancel", dialog, art["Board/panel"], Ui.Dark, "Отмена", 36, 980, 930, 240, 80, () =>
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
                view.Value.Glow(chosen.Contains(view.Key) ? Ui.Green : (Color?)null);
        }

        public static void Result(RectTransform stage, BattleArt art, BattleWinner winner, Action onAgain, Action onMenu)
        {
            var title = winner == BattleWinner.Player ? "Победа!" : winner == BattleWinner.Opponent ? "Поражение" : "Ничья";
            var dialog = Window(stage, "", "");
            Ui.Text("Result", dialog, title, 130, 260, 340, 1400, 180, winner == BattleWinner.Player ? Ui.Gold : Ui.Red);
            Ui.Button("Again", dialog, art["Board/panel"], new Color32(34, 92, 48, 245), "Ещё раз", 44, 560, 620, 380, 100, onAgain);
            Ui.Button("Menu", dialog, art["Board/panel"], Ui.Dark, "В меню", 44, 980, 620, 380, 100, onMenu);
        }

        private static RectTransform Window(RectTransform stage, string title, string hint)
        {
            var shade = Ui.Panel("Dialog", stage, null, new Color(0, 0, 0, .78f), 0, 0, Ui.Width, Ui.Height, true);
            Ui.Text("Title", shade.transform, title, 52, 160, 90, 1600, 80, Ui.Gold);
            Ui.Text("Hint", shade.transform, hint, 28, 160, 180, 1600, 50, Color.white, TextAlignmentOptions.Center);
            return shade.rectTransform;
        }
    }
}

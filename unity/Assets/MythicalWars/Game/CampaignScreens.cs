using System;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal static class CampaignScreens
    {
        public static void Camp(RectTransform stage, BattleArt art, CardData data, CampaignRun run, Action back)
        {
            var camp = Ui.Rect("HeroCamp", stage, 0, 0, Ui.Width, Ui.Height);
            Ui.Panel("Background", camp, null, Color.black, 0, 0, Ui.Width, Ui.Height, true);
            var backdrop = Ui.Rect("CampArt", camp, 0, 0, Ui.Width, Ui.Height).gameObject.AddComponent<RawImage>();
            QuestPopupArt.Cover(backdrop, Resources.Load<Texture2D>("Story/Camp/CampBackground"));
            backdrop.raycastTarget = false;
            Ui.Panel("HeaderShade", camp, EffectSprites.Shade, new Color(.035f, .025f, .02f, .82f), 0, 0, 970, 220);
            Ui.Title("CampTitle", camp, CardLocalization.Text("Лагерь Яромира", "Лагер Яраміра", "Obóz Jaromira", "Yaromir’s camp"),
                65, 82, 68, 680, 110, Ui.Gold).alignment = TextAlignmentOptions.Left;
            var navigation = Ui.Rect("CampNavigation", camp, 0, 0, Ui.Width, Ui.Height);
            RectTransform editor = null;

            void CloseCamp()
            {
                if (editor != null || !camp.gameObject.activeSelf)
                    return;
                camp.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(camp.gameObject);
                back();
            }

            void OpenEditor()
            {
                if (editor != null)
                    return;
                navigation.gameObject.SetActive(false);
                editor = Ui.Rect("CampDeckEditor", camp, 0, 0, Ui.Width, Ui.Height);
                Ui.Panel("EditorShade", editor, null, new Color(.02f, .015f, .012f, .68f), 0, 0, Ui.Width, Ui.Height, true);
                void CloseEditor()
                {
                    if (editor == null)
                        return;
                    editor.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(editor.gameObject);
                    editor = null;
                    navigation.gameObject.SetActive(true);
                }
                EscapeClose.Add(editor.gameObject, CloseEditor);
                EditDeck(editor, art, data, run, CloseEditor);
            }

            Ui.Button("EditDeck", navigation, art["Board/panel"], Ui.Chosen, CardLocalization.Text(
                "Коллекция и колода", "Калекцыя і калода", "Kolekcja i talia", "Collection and deck"),
                34, 1115, 735, 432, 82, OpenEditor);
            Ui.Button("Map", navigation, art["Board/panel"], Ui.Dark, CardLocalization.Text(
                "На карту", "На карту", "Na mapę", "Back to map"), 32, 82, 948, 270, 70, CloseCamp);
            EscapeClose.Add(camp.gameObject, CloseCamp);
        }

        public static void Reward(RectTransform stage, BattleArt art, CampaignRun run, Action next)
        {
            var quest = run.PendingReward;
            var options = run.RewardOptions(quest);
            Backdrop.Create(stage, art);
            Ui.Title("Reward", stage, CardLocalization.Text("Награда за победу", "Узнагарода за перамогу", "Nagroda za zwycięstwo", "Victory reward"), 74, 160, 88, 1600, 94, Ui.Gold);
            Ui.Text("Quest", stage, quest.Title + CardLocalization.Text(" · Выполнено", " · Выканана", " · Ukończono", " · Completed"), 33, 160, 183, 1600, 56);
            Ui.Text("Instruction", stage, CardLocalization.Text("Выберите одну карту из колоды противника.", "Абярыце адну карту з калоды праціўніка.", "Wybierz jedną kartę z talii przeciwnika.", "Choose one card from the opponent’s deck."), 29, 160, 246, 1600, 50);
            var notice = Ui.Text("Notice", stage, "", 26, 160, 946, 1600, 55, Ui.Gold);
            for (var i = 0; i < options.Count; i++)
            {
                var card = options[i];
                float x = 960 - options.Count * 326 / 2f + i * 326 + 23;
                var view = CardView.Create(stage, art, card.CardId, card.CardId, 280);
                Ui.Place(view.Rect, x, 354);
                view.Pointer.RightClicked = () => CardZoom.Show(stage, art, card);
                Ui.Button("Claim", stage, art["Board/panel"], Ui.Chosen, CardLocalization.Text("Забрать", "Забраць", "Odbierz", "Claim"), 34, x, 835, 280, 70, () =>
                {
                    if (run.Claim(card))
                        next();
                    else
                        notice.text = CardLocalization.Text("Не удалось сохранить награду. Попробуйте ещё раз.", "Не ўдалося захаваць узнагароду. Паспрабуйце яшчэ раз.", "Nie udało się zapisać nagrody. Spróbuj ponownie.", "Could not save the reward. Try again.");
                });
            }
        }

        private static void EditDeck(RectTransform stage, BattleArt art, CardData data, CampaignRun run, Action back)
        {
            Ui.Title("Title", stage, CardLocalization.Text("Колода кампании", "Калода кампаніі", "Talia kampanii", "Campaign deck"), 70, 60, 67, 1200, 92, Ui.Gold).alignment = TextAlignmentOptions.Left;
            Ui.Text("Controls", stage, CardLocalization.Text("Левый клик — добавить карту. Правый клик — убрать.", "Левы клік дадае карту, правы прыбірае.", "Lewy przycisk dodaje kartę, prawy ją usuwa.", "Left-click to add a card. Right-click to remove it."), 28, 62, 187, 1200, 66, Ui.Pale, TextAlignmentOptions.Left);
            var current = run.PlayerDeck;
            var draft = current.Cards.ToDictionary(entry => entry.CardId, entry => entry.Count);
            var status = Ui.Text("DeckCount", stage, "", 45, 1369, 125, 480, 64, Ui.Gold, TextAlignmentOptions.Left);
            var summary = Ui.Text("DeckList", stage, "", 26, 1380, 209, 458, 540, Ui.Pale, TextAlignmentOptions.TopLeft);
            var notice = Ui.Text("DeckNotice", stage, "", 25, 1370, 757, 483, 72, Ui.Gold);
            var grid = CardGrid.Create(stage, art);
            var save = Ui.Button("Save", stage, art["Board/panel"], Ui.Chosen, CardLocalization.Text("Сохранить колоду", "Захаваць калоду", "Zapisz talię", "Save deck"), 32, 1370, 845, 480, 73, Save);
            Ui.Button("Back", stage, art["Board/panel"], Ui.Dark, CardLocalization.Text("В лагерь", "У лагер", "Do obozu", "Back to camp"), 32, 1370, 933, 480, 68, back);
            var catalog = run.Collection;
            var limits = catalog.ToDictionary(card => card.CardId, run.DeckLimit);
            grid.Copies = card => draft.GetValueOrDefault(card.CardId);
            grid.Refused = card => grid.Copies(card) >= limits[card.CardId] || draft.Values.Sum() >= DeckRules.DeckSize;
            grid.Clicked = card =>
            {
                if (grid.Refused(card))
                    return;
                draft[card.CardId] = grid.Copies(card) + 1;
                Refresh();
            };
            grid.RightClicked = card =>
            {
                var count = grid.Copies(card);
                if (count > 0)
                {
                    draft[card.CardId] = count - 1;
                    Refresh();
                }
            };
            grid.Show(catalog);
            Refresh();

            DeckEntry[] Entries() => draft.Where(pair => pair.Value > 0)
                .Select(pair => new DeckEntry(pair.Key, pair.Value)).ToArray();

            void Refresh()
            {
                var entries = Entries();
                status.text = $"{DeckRules.Total(entries)} / {DeckRules.DeckSize}";
                summary.text = string.Join("\n", entries.OrderBy(entry => CardLocalization.Title(data.CardsById[entry.CardId]))
                    .Select(entry => $"{entry.Count} × {CardLocalization.Title(data.CardsById[entry.CardId])}"));
                save.interactable = DeckRules.Check(current.ClassId, entries, data).Ok;
                notice.text = "";
                grid.Refresh();
            }

            void Save()
            {
                if (run.SaveDeck(Entries()))
                    back();
                else
                    notice.text = CardLocalization.Text("Не удалось сохранить колоду.", "Не ўдалося захаваць калоду.", "Nie udało się zapisać talii.", "Could not save the deck.");
            }
        }
    }
}



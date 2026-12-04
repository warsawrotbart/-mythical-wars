using System;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Cards;
using MythicalWars.Engine.Saves;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // The decks panel of the collection (deckgame.js:415-529): the list, a new deck and the open deck.
    // A deck of the player is written at once after each change; a ready deck of the data is only looked at and copied.
    internal sealed class DeckEditor
    {
        private const float X = 1370;
        private const float Width = 490;
        private const float RowStep = 76;
        private const float RowHeight = 69;
        private const float GroupHeight = 40;
        private const float ListView = 736;
        private const float LineStep = 46;
        private const float LineHeight = 44;
        private const float ContentsView = 450;
        private const int MaxName = 60;
        private const int MaxReasons = 4;
        // The fill of the open deck: a groove right of its state line.
        private const float FillX = 1680, FillY = 230, FillWidth = 180, FillHeight = 8;
        private const float CostSize = 36;
        private static string NewName => CardLocalization.Label("Новая колода");
        private static string NoName => CardLocalization.Label("Без названия");
        private static string WriteFailed => CardLocalization.Label("Не удалось сохранить колоду.");
        private static string DeleteFailed => CardLocalization.Label("Ошибка удаления из хранилища.");

        // A new deck takes a class that has a hero in the data.
        private static readonly (string ClassId, CardClass Class)[] NewClasses =
        {
            ("Воин", CardClass.Warrior),
            ("Чернокнижник", CardClass.Warlock),
            ("Некромант", CardClass.Necromancer),
            ("Хранитель леса", CardClass.ForestKeeper)
        };

        private readonly RectTransform _stage;
        private readonly BattleArt _art;
        private readonly CardData _data;
        private readonly SaveStore _store;
        private readonly Action<string> _tell;
        private readonly Action _onDeck;
        private readonly Action _onCards;
        private readonly RectTransform _panel;
        private readonly List<Deck> _ready;
        private readonly List<Deck> _own;
        private Deck _open;
        private TextMeshProUGUI _state;
        private Image _fill;
        private TextMeshProUGUI _verdict;
        private TextMeshProUGUI _reasons;
        private RectTransform _contents;
        private RectTransform _lines;
        private ListScroll _scroll;

        // onDeck: a deck was opened or closed; onCards: the cards of the open deck changed.
        public DeckEditor(RectTransform stage, BattleArt art, CardData data, SaveStore store, Action<string> tell, Action onDeck, Action onCards)
        {
            _stage = stage;
            _art = art;
            _data = data;
            _store = store;
            _tell = tell;
            _onDeck = onDeck;
            _onCards = onCards;
            Ui.Window("Decks", stage, art["Board/panel"], 1350, 136, 530, 932);
            _panel = Ui.Rect("Deck Panel", stage, 0, 0, Ui.Width, Ui.Height);
            _ready = data.Decks.OrderBy(deck => DeckScreen.Presentation(art, deck.DeckId).Name == null)
                .Select(deck => new Deck(deck, false)).ToList();
            _own = store.LoadDecks().Select(deck => new Deck(deck, true)).ToList();
            List();
        }

        // The class of the open deck of the player; null when none is open or the open one is a ready deck.
        public string ClassId => _open != null && _open.Own ? _open.ClassId : null;

        public int Copies(CardDefinition card)
        {
            if (ClassId == null)
                return 0;
            foreach (var entry in _open.Cards)
                if (entry.CardId == card.CardId)
                    return entry.Count;
            return 0;
        }

        public bool Refused(CardDefinition card)
        {
            return ClassId != null && Refusal(card) != "";
        }

        // A card that cannot be added tells why, in the words of deck-model.js.
        public void Add(CardDefinition card)
        {
            var refusal = Refusal(card);
            if (refusal != "")
                _tell(refusal);
            else
                Change(DeckRules.WithAdded(_open.Cards, card.CardId));
        }

        private string Refusal(CardDefinition card)
        {
            return DeckRules.AddRefusal(_open.ClassId, _open.Cards, card.CardId, _data);
        }

        private void ShowList()
        {
            List();
            _onDeck();
        }

        private void List()
        {
            Ui.Clear(_panel);
            _open = null;
            Ui.Heading("Title", _panel, CardLocalization.Text("Колоды", "Калоды", "Talie", "Decks"), 48, X, 150, Width, 70).alignment = TextAlignmentOptions.Left;
            var window = Ui.Panel("Deck List", _panel, null, Color.clear, X, 232, Width, ListView, true);
            window.gameObject.AddComponent<RectMask2D>();
            SortOwn();
            var height = 2 * GroupHeight + (_ready.Count + _own.Count) * RowStep;
            var rows = Ui.Rect("Rows", window.transform, 0, 0, Width, height);
            var y = 0f;
            foreach (var (title, decks) in new[] { (CardLocalization.Text("Готовые колоды", "Гатовыя калоды", "Gotowe talie", "Preset decks"), _ready), (CardLocalization.Text("Свои колоды", "Свае калоды", "Własne talie", "My decks"), _own) })
            {
                Ui.Text(title, rows, title, 26, 0, y, Width, GroupHeight, Ui.Gold, TextAlignmentOptions.Left);
                y += GroupHeight;
                foreach (var deck in decks)
                {
                    Row(rows, deck, y);
                    y += RowStep;
                }
            }
            window.gameObject.AddComponent<ListScroll>().Bind(rows, height - (RowStep - RowHeight), ListView, RowStep, 0);
            Ui.Button("New", _panel, _art["Board/panel"], Ui.Dark, NewName, 34, X, 984, Width, 70, ChooseClass);
        }

        // By name, as the web list; equal names keep the order of the files, new decks after them.
        private void SortOwn()
        {
            var sorted = DeckNames.Sorted(_own, deck => deck.Name);
            _own.Clear();
            _own.AddRange(sorted);
        }

        private void Row(RectTransform rows, Deck deck, float y)
        {
            var check = DeckRules.Check(deck.ClassId, deck.Cards, _data);
            var button = Ui.Button(deck.DeckId, rows, _art["Board/panel"], Ui.Dark, "", 28, 0, y, Width, RowHeight, () => Open(deck));
            var presentation = DeckScreen.Presentation(_art, deck.DeckId);
            var portrait = presentation.Portrait ?? HeroArt.Portrait(_art, deck.Class, false);
            Ui.Image("Hero", button.transform, portrait, 13, 7, 55, 55).preserveAspect = true;
            Plain(Ui.Text("Name", button.transform, presentation.Name ?? deck.Name, 26, 82, 4, Width - 98, 34, Ui.Pale, TextAlignmentOptions.Left));
            var description = presentation.Quest ?? CardLocalization.Label(deck.ClassId);
            Plain(Ui.Text("State", button.transform, description, 20, 82, 36, Width - 165, 27,
                check.Ok ? Ui.Gold : Ui.Red, TextAlignmentOptions.Left));
            Ui.Text("Count", button.transform, check.Total + "/" + DeckRules.DeckSize, 20, Width - 79, 36, 63, 27,
                check.Ok ? Ui.Pale : Ui.Red, TextAlignmentOptions.Right);
        }

        // A name is shown as typed: tags in it are not markup.
        private static void Plain(TextMeshProUGUI label)
        {
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.richText = false;
        }

        private void ChooseClass()
        {
            var shade = Ui.Panel("New Deck", _stage, null, new Color(0, 0, 0, .72f), 0, 0, Ui.Width, Ui.Height, true);
            EscapeClose.Add(shade.gameObject, () => UnityEngine.Object.Destroy(shade.gameObject));
            var window = Ui.Rect("Window", shade.transform, 0, 0, Ui.Width, Ui.Height);
            Ui.Window("Panel", window, _art["Board/panel"], 610, 300, 700, 575);
            Ui.Title("Title", window, CardLocalization.Text("Класс новой колоды", "Клас новай калоды", "Klasa nowej talii", "New deck class"), 44, 650, 314, 620, 70);
            for (var i = 0; i < NewClasses.Length; i++)
            {
                var item = NewClasses[i];
                var button = Ui.Button(item.ClassId, window, _art["Board/panel"], Ui.Dark, CardLocalization.Label(item.ClassId), 36, 660, 400 + i * 100, 600, 84, () =>
                {
                    UnityEngine.Object.Destroy(shade.gameObject);
                    Create(item.ClassId, item.Class);
                });
                Ui.Image("Hero", button.transform, HeroArt.Portrait(_art, item.Class, false), 12, 10, 64, 64).preserveAspect = true;
            }
            Ui.Button("Cancel", window, _art["Board/panel"], Ui.Dark, CardLocalization.Text("Отмена", "Скасаваць", "Anuluj", "Cancel"), 32, 810, 800, 300, 64,
                () => UnityEngine.Object.Destroy(shade.gameObject));
            Ui.PopIn(window, window.gameObject.AddComponent<CanvasGroup>());
        }

        private void Create(string classId, CardClass cardClass)
        {
            var deck = new Deck(SaveStore.NewDeckId(), NewName, classId, cardClass, Array.Empty<DeckEntry>(), true, false);
            _own.Add(deck);
            Save(deck);
            Open(deck);
        }

        private void Open(Deck deck)
        {
            Ui.Clear(_panel);
            _open = deck;
            if (deck.Own)
            {
                var field = Ui.Input("Name", _panel, X, 150, Width, 60, 28, NoName, MaxName);
                field.SetTextWithoutNotify(deck.Name);
                field.onEndEdit.AddListener(text => Rename(field, text));
            }
            else
            {
                Plain(Ui.Text("Name", _panel, deck.Name, 28, X, 150, Width, 60, Ui.Pale, TextAlignmentOptions.Left));
            }
            _state = Ui.Text("State", _panel, "", 26, X, 216, Width, 36, Ui.Pale, TextAlignmentOptions.Left);
            Ui.Trough(_panel, FillX, FillY, FillWidth, FillHeight);
            _fill = Ui.Panel("Fill", _panel, null, Ui.Gold, FillX, FillY, FillWidth, FillHeight);
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Horizontal;
            _fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _fill.fillAmount = 0;
            _verdict = Ui.Text("Verdict", _panel, "", 28, X, 256, Width, 40, Ui.Green, TextAlignmentOptions.Left);
            _reasons = Ui.Text("Reasons", _panel, "", 22, X, 298, Width, 128, Ui.Pale, TextAlignmentOptions.TopLeft);
            _contents = Ui.Panel("Contents", _panel, null, Color.clear, X, 436, Width, ContentsView, true).rectTransform;
            _contents.gameObject.AddComponent<RectMask2D>();
            _scroll = _contents.gameObject.AddComponent<ListScroll>();
            _lines = null;
            if (deck.Own)
            {
                Ui.Button("Copy", _panel, _art["Board/panel"], Ui.Dark, CardLocalization.Text("Копировать", "Капіяваць", "Kopiuj", "Copy"), 30, X, 900, 240, 64, () => Copy(deck));
                Ui.Button("Delete", _panel, _art["Board/panel"], Ui.Dark, CardLocalization.Text("Удалить", "Выдаліць", "Usuń", "Delete"), 30, X + 250, 900, 240, 64, () => Delete(deck));
            }
            else
            {
                Ui.Button("Copy", _panel, _art["Board/panel"], Ui.Dark, CardLocalization.Text("Копировать в свои", "Капіяваць у свае", "Kopiuj do własnych", "Copy to my decks"), 30, X, 900, Width, 64, () => Copy(deck));
            }
            Ui.Button("To List", _panel, _art["Board/panel"], Ui.Dark, CardLocalization.Text("К списку колод", "Да спіса калод", "Wróć do talii", "Back to decks"), 34, X, 982, Width, 70, ShowList);
            Refresh();
            _onDeck();
        }

        private void Refresh()
        {
            var check = DeckRules.Check(_open.ClassId, _open.Cards, _data);
            _state.text = _open.ClassId + " · " + check.Total + "/" + DeckRules.DeckSize;
            Fill(check.Total);
            _verdict.text = check.Ok ? CardLocalization.Text("Колода соответствует проверяемым ограничениям", "Калода адпавядае абмежаванням", "Talia spełnia wymagania", "Deck meets the requirements") : CardLocalization.Text("Колода ещё не готова", "Калода яшчэ не гатовая", "Talia nie jest jeszcze gotowa", "Deck is not ready");
            _verdict.color = check.Ok ? Ui.Green : Ui.Red;
            var lines = check.Errors.Take(MaxReasons).Select(CardLocalization.Label).ToList();
            if (check.Errors.Count > MaxReasons)
                lines.Add(CardLocalization.Label("…и ещё ") + (check.Errors.Count - MaxReasons));
            // The web shows its warning under a ready deck only.
            if (!_open.Own)
                lines.AddRange(check.Warnings.Select(warning =>
                    "<size=20><color=#" + ColorUtility.ToHtmlStringRGB(Ui.Bronze) + ">" + warning + "</color></size>"));
            _reasons.text = string.Join("\n", lines);
            Contents();
        }

        // The share of the deck that is filled; over the size it is full.
        internal static float FillShare(int total, int size)
        {
            return Mathf.Clamp01((float)total / size);
        }

        // More cards than the deck takes turn the bar red. Less motion sets it at once.
        private void Fill(int total)
        {
            _fill.color = total > DeckRules.DeckSize ? Ui.Red : Ui.Gold;
            var share = FillShare(total, DeckRules.DeckSize);
            Tween.StopAll(_fill);
            if (GameSettings.ReducedMotion)
                _fill.fillAmount = share;
            else
                Tween.Custom(_fill, _fill.fillAmount, share, Motion.Lift, (fill, value) => fill.fillAmount = value, Ease.OutCubic, useUnscaledTime: true);
        }

        // The cards of the open deck by cost and name; a card that is not in the data goes last.
        private void Contents()
        {
            if (_lines != null)
                UnityEngine.Object.Destroy(_lines.gameObject);
            var entries = _open.Cards
                .Select(entry => (Entry: entry, Card: _data.CardsById.TryGetValue(entry.CardId, out var card) ? card : null))
                .OrderBy(item => item.Card == null)
                .ThenBy(item => item.Card, DeckRules.Order)
                .ThenBy(item => item.Entry.CardId, StringComparer.Ordinal)
                .ToList();
            _lines = Ui.Rect("Lines", _contents, 0, 0, Width, Math.Max(1, entries.Count) * LineStep);
            if (entries.Count == 0)
                Ui.Text("Empty", _lines, CardLocalization.Text("Пока нет карт. Нажимайте на карты слева.", "Пакуль няма карт. Націскайце на карты злева.", "Brak kart. Kliknij karty po lewej.", "No cards yet. Click cards on the left."), 22, 0, 0, Width, 88, Ui.Pale);
            for (var i = 0; i < entries.Count; i++)
                Line(entries[i].Entry, entries[i].Card, i * LineStep);
            _scroll.Bind(_lines, entries.Count * LineStep - (LineStep - LineHeight), ContentsView, LineStep, _scroll.First);
        }

        private void Line(DeckEntry entry, CardDefinition card, float y)
        {
            var line = Ui.Panel(entry.CardId, _lines, _art["Board/panel"], Ui.Dark, 0, y, Width, LineHeight, true);
            line.type = Image.Type.Sliced;
            var cost = Ui.Plate("Cost", line.transform, 30, LineHeight / 2, CostSize, Ui.Steel);
            Ui.Number("Value", cost, card?.CostValue?.ToString() ?? "—", 22, 0, -1, CostSize, CostSize);
            Ui.Text("Name", line.transform, card == null ? CardLocalization.Text("Карта отсутствует", "Карта адсутнічае", "Brak karty", "Card missing") : CardLocalization.Title(card), 22, 62, 0, Width - 140, LineHeight, Ui.Pale, TextAlignmentOptions.Left)
                .textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Text("Count", line.transform, "×" + entry.Count, 24, Width - 74, 0, 62, LineHeight, Ui.Gold, TextAlignmentOptions.Right);
            var pointer = line.gameObject.AddComponent<PointerRelay>();
            if (_open.Own)
                pointer.Clicked = () => Change(DeckRules.WithRemoved(_open.Cards, entry.CardId));
            else if (card != null)
                pointer.Clicked = () => CardZoom.Show(_stage, _art, card);
            if (card != null)
                pointer.RightClicked = () => CardZoom.Show(_stage, _art, card);
        }

        private void Change(IReadOnlyList<DeckEntry> cards)
        {
            _open.Cards = cards;
            Save(_open);
            Refresh();
            _onCards();
        }

        private void Rename(TMP_InputField field, string text)
        {
            var name = text.Trim();
            if (name.Length == 0)
                name = NoName;
            field.SetTextWithoutNotify(name);
            if (name == _open.Name)
                return;
            _open.Name = name;
            Save(_open);
        }

        // A copy is a deck of the player with the same class and cards.
        private void Copy(Deck deck)
        {
            var name = deck.Name + CardLocalization.Text(" · копия", " · копія", " · kopia", " · copy");
            if (name.Length > MaxName)
                name = name.Substring(0, MaxName);
            var copy = new Deck(SaveStore.NewDeckId(), name, deck.ClassId, deck.Class, deck.Cards, true, false);
            _own.Add(copy);
            Save(copy);
            Open(copy);
        }

        private void Delete(Deck deck)
        {
            MainMenu.Confirm(_stage, _art, CardLocalization.Text(
                $"Удалить колоду «{deck.Name}»? Карты останутся в библиотеке.",
                $"Выдаліць калоду «{deck.Name}»? Карты застануцца ў бібліятэцы.",
                $"Usunąć talię „{deck.Name}”? Karty pozostaną w bibliotece.",
                $"Delete the deck “{deck.Name}”? Its cards will stay in the library."), CardLocalization.Text("Удалить", "Выдаліць", "Usuń", "Delete"), () =>
            {
                // A deck that was never written has no file: it only leaves the list.
                if (deck.Written && !_store.DeleteDeck(deck.DeckId))
                {
                    _tell(DeleteFailed);
                    return;
                }
                _own.Remove(deck);
                ShowList();
            });
        }

        // A failed write keeps the change on the screen; the next change writes the deck again.
        private void Save(Deck deck)
        {
            if (_store.SaveDeck(deck.DeckId, deck.Name, deck.ClassId, deck.Cards) == null)
                _tell(WriteFailed);
            else
                deck.Written = true;
        }

        private sealed class Deck
        {
            public Deck(string deckId, string name, string classId, CardClass cardClass, IReadOnlyList<DeckEntry> cards, bool own, bool written)
            {
                Written = written;
                DeckId = deckId;
                Name = name;
                ClassId = classId;
                Class = cardClass;
                Cards = cards;
                Own = own;
            }

            public Deck(DeckDefinition deck, bool own) : this(deck.DeckId, deck.Name, deck.ClassId, deck.Class, deck.Cards, own, true)
            {
            }

            public string DeckId { get; }
            public string Name { get; set; }
            public string ClassId { get; }
            public CardClass Class { get; }
            public IReadOnlyList<DeckEntry> Cards { get; set; }
            public bool Own { get; }

            // Read from the disk or written at least once: it has a file to delete.
            public bool Written { get; set; }
        }
    }
}

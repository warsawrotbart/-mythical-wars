using System;
using MythicalWars.Engine.Battle;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // Everything on the field except cards, creatures and heroes: the layout of battlefield_layout_v02.json.
    internal sealed class BattleField
    {
        private static readonly float[] ManaY = { 830, 132 };
        private static readonly float[] DeckY = { 800, 40 };

        private readonly BattleArt _art;
        private readonly Image _night;
        private readonly Image _dial;
        private readonly RectTransform _pointer;
        private readonly TextMeshProUGUI _clock;
        private readonly TextMeshProUGUI _log;
        private TextMeshProUGUI _toast;
        private readonly TextMeshProUGUI _endTurnLabel;
        private readonly TextMeshProUGUI _menuLabel;
        private readonly Button _endTurn;
        private readonly Image[][] _mana = new Image[2][];
        private readonly Image[][] _manaLight = new Image[2][];
        private readonly Ambience _ambience;
        private readonly TextMeshProUGUI[] _manaText = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[] _deckText = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[] _zones = new TextMeshProUGUI[2];
        private Glow _endTurnGlow;
        private readonly int[] _shownMana = new int[2];
        private int? _shownTime;
        private Tween _toastTween;

        public BattleField(RectTransform stage, BattleArt art, Action onEndTurn, Action onMenu, Action onEmptyClick)
        {
            _art = art;
            var field = Ui.Image("FieldDay", stage, art["Board/field_day"], 0, 0, Ui.Width, Ui.Height, true);
            field.gameObject.AddComponent<PointerRelay>().Clicked = onEmptyClick;
            _night = Ui.Image("FieldNight", stage, art["Board/field_night"], 0, 0, Ui.Width, Ui.Height);
            _ambience = Ambience.Create(stage);
            Ui.Image("Divider", stage, art["Board/divider"], 350, 462, 1220, 102);
            for (var owner = 0; owner < 2; owner++)
                CreateSide(stage, owner);

            var clock = Ui.Rect("Clock", stage, 8, 347, 336, 336);
            _dial = Ui.Image("Dial", clock, art["Board/clock_day"], 68, 69, 199, 199);
            Ui.Image("Frame", clock, art["Board/clock_frame"], 0, 0, 336, 336);
            _pointer = Ui.Image("Pointer", clock, art["Board/clock_pointer"], 0, 0, 32, 120).rectTransform;
            _pointer.pivot = new Vector2(.49f, .067f);
            _pointer.anchoredPosition = new Vector2(167.5f, -168.5f);
            Ui.Panel("ClockPanel", clock, art["Board/panel"], Ui.Dark, 98, 222, 140, 42).type = Image.Type.Sliced;
            _clock = Ui.Text("ClockText", clock, "", 24, 98, 222, 140, 42, Ui.Gold);

            _endTurnGlow = Glow.Create("EndTurnGlow", stage, EffectSprites.Dot, 1504, 275, 480, 480);
            var endTurn = Ui.Image("EndTurn", stage, art["Board/end_turn"], 1600, 371, 288, 288, true);
            _endTurn = endTurn.gameObject.AddComponent<Button>();
            _endTurn.navigation = new Navigation { mode = Navigation.Mode.None };
            _endTurn.transition = Selectable.Transition.SpriteSwap;
            _endTurn.spriteState = new SpriteState
            {
                highlightedSprite = art["Board/end_turn_hover"],
                pressedSprite = art["Board/end_turn_hover"],
                selectedSprite = art["Board/end_turn"],
                disabledSprite = art["Board/end_turn_off"]
            };
            _endTurn.onClick.AddListener(() => onEndTurn());
            // Only the sound of a button: its look is the sprites and the label colour of the turn.
            _endTurn.onClick.AddListener(() => Sound.Play(Sfx.Click));
            endTurn.gameObject.AddComponent<PointerRelay>().Hovered = over =>
            {
                if (over && _endTurn.interactable)
                    Sound.Play(Sfx.Hover);
            };
            _endTurnLabel = Ui.Title("Label", endTurn.transform, "", 34, 66, 84, 156, 120);
            _endTurnLabel.characterSpacing = 0;

            Ui.Panel("LogPanel", stage, EffectSprites.Shade, new Color(0, 0, 0, .88f), 0, 706, 560, 254);
            _log = Ui.Text("Log", stage, "", 20, 22, 716, 380, 232, new Color(.9f, .87f, .8f), TextAlignmentOptions.BottomLeft);
            _log.fontStyle = FontStyles.Normal;
            _log.overflowMode = TextOverflowModes.Truncate;
            _menuLabel = Ui.Button("Menu", stage, art["Board/panel"], Ui.Dark, "", 28, 20, 18, 150, 58, onMenu).GetComponentInChildren<TextMeshProUGUI>();
        }

        // Over the table, so it is made after it.
        public void CreateToast(RectTransform stage)
        {
            _toast = Ui.Text("Toast", stage, "", 40, 360, 470, 1200, 90, Ui.Pale);
            _toast.alpha = 0;
        }

        private void CreateSide(RectTransform stage, int owner)
        {
            Ui.Panel("ManaPanel", stage, _art["Board/panel"], new Color(0, 0, 0, .62f), 1236, ManaY[owner] - 6, 424, 64).type = Image.Type.Sliced;
            _mana[owner] = new Image[BattleEngine.MaxMana];
            _manaLight[owner] = new Image[BattleEngine.MaxMana];
            for (var i = 0; i < BattleEngine.MaxMana; i++)
            {
                _mana[owner][i] = Ui.Image("Mana", stage, _art["Board/mana_empty"], 1236 + i * 30, ManaY[owner] - 6, 62, 62);
                _manaLight[owner][i] = Ui.Light("ManaLight", stage, EffectSprites.Dot, Color.clear, 1222 + i * 30, ManaY[owner] - 20, 90, 90, true);
            }
            _manaText[owner] = Ui.Number("ManaText", stage, "", 42, 1548, ManaY[owner] - 3, 112, 56, new Color(.86f, .94f, 1));
            Ui.Image("Deck", stage, _art["Board/deck"], 1670, DeckY[owner], 148, 208);
            Ui.Image("DeckBack", stage, _art["Board/card_back"], 1692, DeckY[owner] + 22, 104, 150);
            Ui.Plate("DeckPlate", stage, 1744, DeckY[owner] + 97, 76, Ui.Gold);
            _deckText[owner] = Ui.Number("DeckText", stage, "", 46, 1694, DeckY[owner] + 64, 100, 66, Ui.Pale);
            Ui.Panel("ZonesPanel", stage, EffectSprites.Line, new Color(0, 0, 0, .7f), 1180, ManaY[owner] + 60, 540, 40);
            _zones[owner] = Ui.Text("Zones", stage, "", 26, 1240, ManaY[owner] + 60, 420, 40, Ui.Gold);
        }

        public void Show(BattleSnapshot state, bool canAct, bool hasMoves)
        {
            var bright = BattleEngine.IsBright(state.Time);
            _ambience.Night = !bright;
            if (Mathf.Approximately(_night.color.a, bright ? 1 : 0))
                Tween.Alpha(_night, bright ? 0 : 1, .8f);
            _dial.sprite = _art[bright ? "Board/clock_day" : "Board/clock_night"];
            var angle = Quaternion.Euler(0, 0, -30 * (state.Time % 12));
            if (_shownTime != state.Time && (_shownTime == null || GameSettings.ReducedMotion))
                _pointer.localRotation = angle;
            else if (_shownTime != state.Time)
                Tween.LocalRotation(_pointer, angle, Motion.HourStep, Ease.InOutCubic);
            _shownTime = state.Time;
            _clock.text = state.Time.ToString("00") + ":00";
            for (var owner = 0; owner < 2; owner++)
                ShowSide(state.Sides[owner], owner);
            _endTurn.interactable = canAct;
            _menuLabel.text = CardLocalization.Text("Меню", "Меню", "Menu", "Menu");
            _endTurnLabel.text = state.Phase == BattlePhase.Ended ? CardLocalization.Text("Бой окончен", "Бой скончаны", "Koniec walki", "Battle over") : state.Turn == 0 ? CardLocalization.Text("Завершить ход", "Скончыць ход", "Zakończ turę", "End turn") : CardLocalization.Text("Ход соперника", "Ход суперніка", "Tura przeciwnika", "Opponent’s turn");
            _endTurnLabel.color = canAct && !hasMoves ? Ui.Green : Ui.Gold;
            _endTurnGlow.Set(canAct ? hasMoves ? new Color(1, .7f, .3f, .35f) : new Color(.45f, 1, .35f, .8f) : (Color?)null);
            _log.text = string.Join("\n", state.Journal);
        }

        private void ShowSide(SideSnapshot player, int owner)
        {
            for (var i = 0; i < BattleEngine.MaxMana; i++)
            {
                var delay = Math.Abs(i - _shownMana[owner]) * .04f;
                if (i >= _shownMana[owner] && i < player.Mana && !GameSettings.ReducedMotion)
                    Tween.Scale(_mana[owner][i].rectTransform, 1.5f, 1, .4f, Ease.OutCubic, startDelay: delay);
                // A crystal lights up when it fills and flickers out when it is spent.
                if (i >= _shownMana[owner] != i >= player.Mana)
                {
                    var light = _manaLight[owner][i];
                    Tween.StopAll(light);
                    light.color = i < player.Mana ? new Color(.45f, .75f, 1, .9f) : new Color(.7f, .85f, 1, .5f);
                    Tween.Alpha(light, 0, .5f, Ease.OutQuad, startDelay: delay);
                }
                _mana[owner][i].sprite = _art[i < player.Mana ? "Board/mana_full" : "Board/mana_empty"];
                _mana[owner][i].color = i < Math.Max(player.MaxMana, player.Mana) ? Color.white : new Color(1, 1, 1, .3f);
            }
            _shownMana[owner] = player.Mana;
            _manaText[owner].text = player.Mana + "/" + player.MaxMana;
            _deckText[owner].text = player.Deck.ToString();
            _zones[owner].text = CardLocalization.Text("Кладбище: ", "Могілкі: ", "Cmentarz: ", "Graveyard: ") + player.Graveyard + CardLocalization.Text("   Трупы: ", "   Трупы: ", "   Zwłoki: ", "   Corpses: ") + player.Corpses;
        }

        public void SetNight(bool night)
        {
            _night.color = new Color(1, 1, 1, night ? 1 : 0);
        }

        // A refused action: the reason and the sound of a refusal.
        public void Refuse(string reason)
        {
            Toast(CardLocalization.Label(reason));
            Sound.Play(Sfx.Denied);
        }

        public void Toast(string message)
        {
            _toast.text = message;
            _toastTween.Stop();
            _toast.alpha = 1;
            _toastTween = Tween.Custom(1f, 0f, .6f, value => _toast.alpha = value, startDelay: 1.4f);
        }
    }
}

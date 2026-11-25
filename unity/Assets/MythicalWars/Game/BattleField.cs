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
        private readonly Button _endTurn;
        private readonly Image[][] _mana = new Image[2][];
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

            _endTurnGlow = Glow.Create("EndTurnGlow", stage, EffectSprites.Dot, 1544, 315, 400, 400);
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
            _endTurnLabel = Ui.Title("Label", endTurn.transform, "", 34, 66, 84, 156, 120);
            _endTurnLabel.characterSpacing = 0;

            Ui.Panel("LogPanel", stage, EffectSprites.Shade, new Color(0, 0, 0, .75f), 0, 716, 520, 240);
            _log = Ui.Text("Log", stage, "", 19, 22, 724, 372, 222, new Color(.8f, .77f, .7f), TextAlignmentOptions.BottomLeft, false);
            _log.fontStyle = FontStyles.Normal;
            _log.overflowMode = TextOverflowModes.Truncate;
            Ui.Button("Menu", stage, art["Board/panel"], Ui.Dark, "Меню", 28, 20, 18, 150, 58, onMenu);
        }

        // Over the table, so it is made after it.
        public void CreateToast(RectTransform stage)
        {
            _toast = Ui.Text("Toast", stage, "", 40, 360, 470, 1200, 90, Ui.Pale);
            _toast.alpha = 0;
        }

        private void CreateSide(RectTransform stage, int owner)
        {
            Ui.Panel("ManaPanel", stage, _art["Board/panel"], new Color(0, 0, 0, .5f), 1244, ManaY[owner] - 4, 400, 60).type = Image.Type.Sliced;
            _mana[owner] = new Image[BattleEngine.MaxMana];
            for (var i = 0; i < BattleEngine.MaxMana; i++)
                _mana[owner][i] = Ui.Image("Mana", stage, _art["Board/mana_empty"], 1246 + i * 31, ManaY[owner], 50, 50);
            _manaText[owner] = Ui.Text("ManaText", stage, "", 28, 1566, ManaY[owner], 80, 52);
            Ui.Image("Deck", stage, _art["Board/deck"], 1670, DeckY[owner], 148, 208);
            Ui.Image("DeckBack", stage, _art["Board/card_back"], 1692, DeckY[owner] + 22, 104, 150);
            _deckText[owner] = Ui.Text("DeckText", stage, "", 40, 1830, DeckY[owner] + 60, 80, 64);
            _zones[owner] = Ui.Text("Zones", stage, "", 22, 1250, ManaY[owner] + 58, 400, 34, Ui.Gold, TextAlignmentOptions.Left);
        }

        public void Show(BattleSnapshot state, bool canAct, bool hasMoves)
        {
            var bright = BattleEngine.IsBright(state.Time);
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
            _endTurnLabel.text = state.Phase == BattlePhase.Ended ? "Бой окончен" : state.Turn == 0 ? "Завершить ход" : "Ход соперника";
            _endTurnLabel.color = canAct && !hasMoves ? Ui.Green : Ui.Gold;
            _endTurnGlow.Set(canAct && !hasMoves ? new Color(.85f, .7f, .4f, .55f) : (Color?)null);
            _log.text = string.Join("\n", state.Journal);
        }

        private void ShowSide(SideSnapshot player, int owner)
        {
            for (var i = 0; i < BattleEngine.MaxMana; i++)
            {
                if (i >= _shownMana[owner] && i < player.Mana && !GameSettings.ReducedMotion)
                    Tween.Scale(_mana[owner][i].rectTransform, 1.4f, 1, .35f, Ease.OutCubic, startDelay: (i - _shownMana[owner]) * .04f);
                _mana[owner][i].sprite = _art[i < player.Mana ? "Board/mana_full" : "Board/mana_empty"];
                _mana[owner][i].color = i < Math.Max(player.MaxMana, player.Mana) ? Color.white : new Color(1, 1, 1, .25f);
            }
            _shownMana[owner] = player.Mana;
            _manaText[owner].text = player.Mana + "/" + player.MaxMana;
            _deckText[owner].text = player.Deck.ToString();
            _zones[owner].text = "Кладбище: " + player.Graveyard + "   Трупы: " + player.Corpses;
        }

        public void SetNight(bool night)
        {
            _night.color = new Color(1, 1, 1, night ? 1 : 0);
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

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
        private static readonly float[] RowY = { 532, 291 };
        private const float RowX = 350, RowWidth = 1220, RowHeight = 215, RowHaloReach = 10;
        private static readonly Color RowBoard = new Color(.05f, .04f, .03f, .35f);
        private static readonly Color RowFrame = new Color(Ui.Bronze.r, Ui.Bronze.g, Ui.Bronze.b, .35f);
        private static readonly Color RowFrameLit = new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, .55f);
        private static readonly Color RowHalo = new Color(Ui.Amber.r, Ui.Amber.g, Ui.Amber.b, .12f);
        private static readonly Color StreakColor = new Color(.75f, .9f, 1, .8f);
        private static readonly Color StackShade = new Color(.75f, .75f, .75f);
        private static readonly Color ToastBand = new Color(.03f, .025f, .02f, .9f);
        private const float ToastMargin = 120, ToastWidth = 1200;
        // The seal of the end of the turn: its middle, the ring around it, the flash of a press.
        private const float SealX = 1744, SealY = 515, RingSize = 360, RingTurn = 20, FlashSize = 420;
        private const int MaxStack = 3;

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
        private readonly Image _myRowFrame;
        private readonly Image _myRowHalo;
        private readonly Image _ring;
        private readonly Image _pulse;
        private readonly Image _flash;
        private readonly Image[] _streak = new Image[2];
        private readonly Image[][] _stack = new Image[2][];
        private Image _toastBand;
        private readonly int[] _shownMana = new int[2];
        private int? _shownTime;
        private bool? _shownCanAct;
        private Tween _toastTween;
        private Tween _ringTurn;

        public BattleField(RectTransform stage, BattleArt art, Action onEndTurn, Action onMenu, Action onEmptyClick)
        {
            _art = art;
            var field = Ui.Image("FieldDay", stage, art["Board/field_day"], 0, 0, Ui.Width, Ui.Height, true);
            field.gameObject.AddComponent<PointerRelay>().Clicked = onEmptyClick;
            _night = Ui.Image("FieldNight", stage, art["Board/field_night"], 0, 0, Ui.Width, Ui.Height);
            _ambience = Ambience.Create(stage);
            // The boards of the rows lie under the divider of the field.
            CreateRow(stage, 1);
            _myRowFrame = CreateRow(stage, 0);
            _myRowHalo = Sliced(Ui.Light("Halo", _myRowFrame.transform.parent, EffectSprites.Halo, RowHalo, -RowHaloReach, -RowHaloReach,
                RowWidth + RowHaloReach * 2, RowHeight + RowHaloReach * 2));
            _myRowHalo.enabled = false;
            Ui.Image("Divider", stage, art["Board/divider"], 350, 462, 1220, 102);
            for (var owner = 0; owner < 2; owner++)
                CreateSide(stage, owner);

            var clock = Ui.Rect("Clock", stage, 8, 347, 336, 336);
            _dial = Ui.Image("Dial", clock, art["Board/clock_day"], 68, 69, 199, 199);
            Ui.Image("Frame", clock, art["Board/clock_frame"], 0, 0, 336, 336);
            _pointer = Ui.Image("Pointer", clock, art["Board/clock_pointer"], 0, 0, 32, 120).rectTransform;
            _pointer.pivot = new Vector2(.49f, .067f);
            _pointer.anchoredPosition = new Vector2(167.5f, -168.5f);
            Sliced(Ui.Panel("ClockPanel", clock, EffectSprites.Inset, Color.black, 98, 222, 140, 42));
            _clock = Ui.Text("ClockText", clock, "", 24, 98, 222, 140, 42, Ui.Gold);

            _endTurnGlow = Glow.Create("EndTurnGlow", stage, EffectSprites.Dot, 1504, 275, 480, 480);
            _ring = Ui.Light("SealRing", stage, EffectSprites.Ring, Color.clear, SealX - RingSize / 2, SealY - RingSize / 2, RingSize, RingSize);
            _ring.enabled = false;
            _pulse = Ui.Light("SealPulse", stage, EffectSprites.Ring, Color.clear, SealX - RingSize / 2, SealY - RingSize / 2, RingSize, RingSize);
            _pulse.enabled = false;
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
            _flash = Ui.Light("SealFlash", stage, EffectSprites.Dot, Color.clear, SealX - FlashSize / 2, SealY - FlashSize / 2, FlashSize, FlashSize, true);
            _flash.enabled = false;
            _endTurn.onClick.AddListener(Seal);

            // The journal in a frame; its text keeps its place.
            var log = Ui.Rect("LogPanel", stage, 0, 706, 420, 254);
            Sliced(Ui.Panel("Inset", log, EffectSprites.Inset, Color.black, 0, 0, 420, 254));
            Ui.Frame(log, 420, 254).color = new Color(Ui.Bronze.r, Ui.Bronze.g, Ui.Bronze.b, .6f);
            Ui.Rivets(log, 420, 254);
            _log =Ui.Text("Log", stage, "", 20, 22, 716, 380, 232, new Color(.9f, .87f, .8f), TextAlignmentOptions.BottomLeft);
            _log.fontStyle = FontStyles.Normal;
            _log.overflowMode = TextOverflowModes.Truncate;
            _menuLabel = Ui.Button("Menu", stage, art["Board/panel"], Ui.Dark, "", 28, 20, 18, 150, 58, onMenu).GetComponentInChildren<TextMeshProUGUI>();
        }

        // Over the table, so it is made after it.
        public void CreateToast(RectTransform stage)
        {
            // A dark band under the words, as wide as they are; it fades with them.
            _toastBand = Ribbon(Ui.Panel("ToastBand", stage, EffectSprites.Ribbon, ToastBand, 360, 470, ToastWidth, 90));
            _toastBand.enabled = false;
            _toast = Ui.Text("Toast", stage, "", 40, 360, 470, ToastWidth, 90, Ui.Pale);
            _toast.alpha = 0;
        }

        // A board of a row: a dark facet in a forged border. Returns the border.
        private static Image CreateRow(RectTransform stage, int owner)
        {
            var row = Ui.Rect("Row", stage, RowX, RowY[owner], RowWidth, RowHeight);
            Sliced(Ui.Panel("Board", row, EffectSprites.Bevel, RowBoard, 0, 0, RowWidth, RowHeight));
            var frame = Ui.Frame(row, RowWidth, RowHeight);
            frame.color = RowFrame;
            return frame;
        }

        // The cloth band keeps the shape of its ends at any height.
        private static Image Ribbon(Image band)
        {
            Sliced(band).pixelsPerUnitMultiplier = EffectSprites.Ribbon.rect.height / band.rectTransform.sizeDelta.y;
            return band;
        }

        private static Image Sliced(Image image)
        {
            image.type = Image.Type.Sliced;
            return image;
        }

        // How many backs lie under the top one: the pile grows with the deck, and only its size is shown.
        internal static int StackBacks(int deck)
        {
            return deck <= 0 ? 0 : deck < 10 ? 1 : deck < 20 ? 2 : MaxStack;
        }

        private void CreateSide(RectTransform stage, int owner)
        {
            Sliced(Ui.Panel("ManaPanel", stage, EffectSprites.Inset, new Color(0, 0, 0, .62f), 1236, ManaY[owner] - 6, 424, 64));
            _mana[owner] = new Image[BattleEngine.MaxMana];
            _manaLight[owner] = new Image[BattleEngine.MaxMana];
            for (var i = 0; i < BattleEngine.MaxMana; i++)
            {
                _mana[owner][i] = Ui.Image("Mana", stage, _art["Board/mana_empty"], 1236 + i * 30, ManaY[owner] - 6, 62, 62);
                _manaLight[owner][i] = Ui.Light("ManaLight", stage, EffectSprites.Dot, Color.clear, 1222 + i * 30, ManaY[owner] - 20, 90, 90, true);
            }
            _streak[owner] = Ui.Light("ManaStreak", stage, EffectSprites.Streak, Color.clear, 1236, ManaY[owner] + 18, 60, 14, true);
            _streak[owner].enabled = false;
            _manaText[owner] = Ui.Number("ManaText", stage, "", 42, 1548, ManaY[owner] - 3, 112, 56, new Color(.86f, .94f, 1));
            Ui.Image("Deck", stage, _art["Board/deck"], 1670, DeckY[owner], 148, 208);
            _stack[owner] = new Image[MaxStack];
            for (var k = MaxStack; k >= 1; k--)
                _stack[owner][k - 1] = Ui.Panel("StackBack", stage, _art["Board/card_back"], StackShade, 1692 + 3 * k, DeckY[owner] + 22 + 3 * k, 104, 150);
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
            ShowSeal(canAct, hasMoves);
            _myRowFrame.color = canAct ? RowFrameLit : RowFrame;
            _myRowHalo.enabled = canAct;
            _log.text = string.Join("\n", state.Journal);
        }

        // Nothing left to do: a ring stands around the seal. The seal that becomes free sends a ring out.
        private void ShowSeal(bool canAct, bool hasMoves)
        {
            var idle = canAct && !hasMoves;
            if (idle != _ring.enabled)
            {
                _ring.enabled = idle;
                _ringTurn.Stop();
                _ring.rectTransform.localRotation = Quaternion.identity;
                if (idle)
                    _ringTurn = Tween.Custom(_ring.rectTransform, 0f, -360f, RingTurn, (ring, angle) =>
                    {
                        if (!GameSettings.ReducedMotion)
                            ring.localRotation = Quaternion.Euler(0, 0, angle);
                    }, Ease.Linear, -1, useUnscaledTime: true);
            }
            _ring.color = new Color(Ui.Green.r, Ui.Green.g, Ui.Green.b, .5f);
            if (_shownCanAct == false && canAct && !GameSettings.ReducedMotion)
            {
                var pulse = _pulse.rectTransform;
                Tween.StopAll(pulse);
                Tween.StopAll(_pulse);
                var color = hasMoves ? Ui.Amber : Ui.Green;
                _pulse.color = new Color(color.r, color.g, color.b, .6f);
                _pulse.enabled = true;
                pulse.localScale = Vector3.one;
                Tween.Scale(pulse, 1.25f, Motion.Seal, Ease.OutCubic, useUnscaledTime: true);
                Tween.Alpha(_pulse, 0, Motion.Seal, useUnscaledTime: true).OnComplete(_pulse, image => image.enabled = false);
            }
            _shownCanAct = canAct;
        }

        // The press of the seal: a flash over it, the seal gives a little.
        private void Seal()
        {
            if (GameSettings.ReducedMotion)
                return;
            Tween.StopAll(_flash);
            _flash.color = new Color(Ui.Amber.r, Ui.Amber.g, Ui.Amber.b, .8f);
            _flash.enabled = true;
            Tween.Alpha(_flash, 0, Motion.Seal, useUnscaledTime: true).OnComplete(_flash, image => image.enabled = false);
            var seal = _endTurn.transform;
            Tween.StopAll(seal);
            Tween.Scale(seal, .96f, 1, .12f, Ease.OutCubic, useUnscaledTime: true);
        }

        // Light runs over the full crystals when the mana fills.
        private void Sweep(int owner, int mana)
        {
            var streak = _streak[owner];
            var rect = streak.rectTransform;
            Tween.StopAll(streak);
            Tween.StopAll(rect);
            streak.color = StreakColor;
            streak.enabled = true;
            Tween.UIAnchoredPositionX(rect, 1236, 1236 + (mana - 1) * 30 + 62, Motion.Seal, Ease.InOutSine, useUnscaledTime: true);
            Tween.Alpha(streak, 0, Motion.Seal * .4f, startDelay: Motion.Seal * .6f, useUnscaledTime: true).OnComplete(streak, image => image.enabled = false);
        }

        private void ShowSide(SideSnapshot player, int owner)
        {
            if (player.Mana > _shownMana[owner] && !GameSettings.ReducedMotion)
                Sweep(owner, player.Mana);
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
            var backs = StackBacks(player.Deck);
            for (var k = 0; k < MaxStack; k++)
                _stack[owner][k].enabled = k < backs;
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
            var band = _toastBand.rectTransform;
            band.sizeDelta = new Vector2(Mathf.Min(_toast.GetPreferredValues(message).x + ToastMargin, ToastWidth), band.sizeDelta.y);
            Fade(1);
            _toastTween = Tween.Custom(1f, 0f, .6f, Fade, startDelay: 1.4f);
        }

        private void Fade(float alpha)
        {
            _toast.alpha = alpha;
            _toastBand.enabled = alpha > 0;
            _toastBand.color = new Color(ToastBand.r, ToastBand.g, ToastBand.b, ToastBand.a * alpha);
        }
    }
}

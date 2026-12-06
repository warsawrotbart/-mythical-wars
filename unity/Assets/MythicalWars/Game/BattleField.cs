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
        private readonly Image _mist;
        private readonly Image _dial, _oldDial, _rim, _oldRim, _sun, _moon;
        private readonly Image[] _marks = new Image[12];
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
            _mist = Ui.Image("Lake mist", stage, art["Board/water_mist_active"], 350, 265, 1220, 545);
            _mist.color = new Color(1, 1, 1, .32f);
            _mist.enabled = false;
            var divider = art["Board/divider"].texture;
            void DividerPart(string name, float x, float y, float width, float height, Rect crop)
            {
                var part = Ui.Rect(name, stage, x, y, width, height).gameObject.AddComponent<RawImage>();
                part.texture = divider;
                part.uvRect = crop;
                part.raycastTarget = false;
            }
            // Sample the central medallion separately so thinning the rails cannot squash it.
            var halfCut = 46f / divider.width;
            var centerHeight = 92f / divider.height;
            DividerPart("Divider left", 350, 492, 596, 42, new Rect(0, 0, .5f - halfCut, 1));
            DividerPart("Divider right", 974, 492, 596, 42, new Rect(.5f + halfCut, 0, .5f - halfCut, 1));
            DividerPart("Divider medallion", 946, 499, 28, 28,
                new Rect(.5f - halfCut, .5f - centerHeight / 2, 2 * halfCut, centerHeight));
            for (var owner = 0; owner < 2; owner++)
                CreateSide(stage, owner);

            const float turnControlSize = 288;
            const float clockDesignSize = 336;
            var clock = Ui.Rect("Clock", stage, 8, 347, clockDesignSize, clockDesignSize);
            clock.localScale = Vector3.one * (turnControlSize / clockDesignSize);
            var window = Ui.Image("Clock window", clock, art["Board/time_mask_window"], 0, 0, 336, 336);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            _oldDial = Ui.Image("Previous landscape", window.transform, null, 34, 34, 268, 268);
            _dial = Ui.Image("Landscape", window.transform, null, 34, 34, 268, 268);
            var skyline = Ui.Image("Skyline", window.transform, art["Board/time_mask_horizon"], 0, 0, 336, 336);
            skyline.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            _sun = Ui.Image("Sun", skyline.transform, art["Board/time_celestial_sun"], 0, 0, 42, 42);
            _moon = Ui.Image("Moon", skyline.transform, art["Board/time_celestial_moon"], 0, 0, 42, 42);
            _oldRim = Ui.Image("Previous rim", clock, null, 0, 0, 336, 336);
            _rim = Ui.Image("Rim", clock, null, 0, 0, 336, 336);
            for (var n = 0; n < _marks.Length; n++)
            {
                var angle = (n + 6) * Mathf.PI / 6;
                _marks[n] = Ui.Image("Hour " + n, clock, null,
                    154 + 146 * Mathf.Sin(angle), 154 - 146 * Mathf.Cos(angle), 28, 28);
            }
            _pointer = Ui.Image("Pointer", clock, art["Board/time_hand"], 0, 0, 22, 145).rectTransform;
            _pointer.pivot = new Vector2(.5068f, .0725f);
            _pointer.anchoredPosition = new Vector2(168, -168);
            _clock = Ui.Text("ClockText", clock, "", 24, 0, 338, 336, 42, Ui.Gold);

            _endTurnGlow = Glow.Create("EndTurnGlow", stage, EffectSprites.Dot, 1504, 275, 480, 480);
            var endTurn = Ui.Image("EndTurn", stage, art["Board/end_turn"], 1600, 371, turnControlSize, turnControlSize, true);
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
            _mist.enabled = state.LakeMist;
            if (Mathf.Approximately(_night.color.a, bright ? 1 : 0))
                Tween.Alpha(_night, bright ? 0 : 1, .8f);
            var phase = state.Time switch
            {
                >= 6 and < 12 => "morning",
                >= 12 and < 18 => "day",
                >= 18 and < 22 => "evening",
                _ => "night"
            };
            var finish = bright ? "light" : "dark";
            SetClockLayer(_dial, _oldDial, _art["Board/time_landscape_" + phase]);
            SetClockLayer(_rim, _oldRim, _art["Board/time_frame_" + finish]);
            if (_shownTime != state.Time)
            {
                var mark = (state.Time + 18) % 12;
                for (var n = 0; n < _marks.Length; n++)
                {
                    var image = _marks[n];
                    Tween.StopAll(image);
                    image.sprite = _art["Board/time_mark_" + finish + "_" + (n == mark ? "active" : n < mark ? "passed" : "off")];
                    image.color = Color.white;
                    if (n == mark && _shownTime.HasValue && !GameSettings.ReducedMotion)
                    {
                        image.color = new Color(1, 1, 1, .2f);
                        Tween.Alpha(image, 1, Motion.HourStep);
                    }
                }
                MoveClockLight(_sun, (state.Time + 18) % 24);
                MoveClockLight(_moon, (state.Time + 6) % 24);
            }
            var angle = Quaternion.Euler(0, 0, -30 * (state.Time % 12));
            if (_shownTime != state.Time && (_shownTime == null || GameSettings.ReducedMotion))
                _pointer.localRotation = angle;
            else if (_shownTime != state.Time)
                Tween.LocalRotation(_pointer, angle, Motion.HourStep, Ease.InOutCubic);
            _shownTime = state.Time;
            var phaseLabel = phase switch
            {
                "morning" => CardLocalization.Text("Утро", "Раніца", "Rano", "Morning"),
                "day" => CardLocalization.Text("День", "Дзень", "Dzień", "Day"),
                "evening" => CardLocalization.Text("Вечер", "Вечар", "Wieczór", "Evening"),
                _ => CardLocalization.Text("Ночь", "Ноч", "Noc", "Night")
            };
            _clock.text = $"<b>{state.Time:00}:00</b> · {phaseLabel}";
            for (var owner = 0; owner < 2; owner++)
                ShowSide(state.Sides[owner], owner);
            _endTurn.interactable = canAct;
            _menuLabel.text = CardLocalization.Text("Меню", "Меню", "Menu", "Menu");
            _endTurnLabel.text = state.Phase == BattlePhase.Ended ? CardLocalization.Text("Бой окончен", "Бой скончаны", "Koniec walki", "Battle over") : state.Turn == 0 ? CardLocalization.Text("Завершить ход", "Скончыць ход", "Zakończ turę", "End turn") : CardLocalization.Text("Ход соперника", "Ход суперніка", "Tura przeciwnika", "Opponent’s turn");
            _endTurnLabel.color = canAct && !hasMoves ? Ui.Green : Ui.Gold;
            _endTurnGlow.Set(canAct ? hasMoves ? new Color(1, .7f, .3f, .35f) : new Color(.45f, 1, .35f, .8f) : (Color?)null);
            _log.text = string.Join("\n", state.Journal);
        }

        private static void SetClockLayer(Image front, Image back, Sprite next)
        {
            if (front.sprite == next)
                return;
            Tween.StopAll(front);
            back.sprite = front.sprite;
            back.enabled = back.sprite != null;
            front.sprite = next;
            var fade = back.enabled && !GameSettings.ReducedMotion;
            front.color = new Color(1, 1, 1, fade ? 0 : 1);
            if (fade)
                Tween.Alpha(front, 1, Motion.HourStep);
        }

        private void MoveClockLight(Image light, int age)
        {
            light.enabled = age <= 12;
            if (!light.enabled)
                return;
            var angle = Mathf.PI * age / 12;
            var destination = new Vector2(147 - 92 * Mathf.Cos(angle), -167 + 118 * Mathf.Sin(angle));
            Tween.StopAll(light.rectTransform);
            if (!_shownTime.HasValue || age == 0 || GameSettings.ReducedMotion)
                light.rectTransform.anchoredPosition = destination;
            else
                Tween.UIAnchoredPosition(light.rectTransform, destination, Motion.HourStep, Ease.InOutCubic);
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

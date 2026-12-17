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
        private const float DeckCenterX = 1744;
        private const float DeckFaceOffsetY = 12;
        private const float DeckFaceWidth = 118;
        private const float DeckFaceHeight = 170;
        private const int DeckDepthLayers = 4;
        private static readonly Vector2 FullDeckEdgeStep = new Vector2(8f, 4.8f);
        private const float ResourceRight = 1660, ResourceWidth = 82, ResourceGap = 8, ResourceHeight = 38;
        private const float ResourceHintWidth = 300, ResourceHintHeight = 72;
        private static readonly Color32 ResourceBronze = new Color32(143, 105, 65, 255);
        private static readonly Color32 ResourceBronzeHover = new Color32(211, 165, 100, 255);

        internal static Vector2 DeckDrawOrigin(int owner) =>
            new Vector2(DeckCenterX, -(DeckY[owner] + DeckFaceOffsetY + DeckFaceHeight * .5f));

        private readonly BattleArt _art;
        private readonly bool _preview;
        private readonly Sprite _opponentBack;
        private readonly Vector2[] _deckEdgeSteps = { FullDeckEdgeStep, FullDeckEdgeStep };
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
        private readonly Image[][] _deckCards = new Image[2][];
        private readonly TextMeshProUGUI[] _deckText = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[] _graveyard = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[] _corpses = new TextMeshProUGUI[2];
        private RectTransform _resourceHint;
        private TextMeshProUGUI _resourceHintTitle, _resourceHintBody;
        private Image _hoveredResource;
        private Glow _endTurnGlow;
        private readonly int[] _shownMana = new int[2];
        private int? _shownTime;
        private Tween _toastTween;

        public BattleField(RectTransform stage, BattleArt art, Action onEndTurn, Action onMenu, Action onEmptyClick, bool preview = false)
        {
            _art = art;
            _preview = preview;
            _opponentBack = preview ? CardBacks.ForOwner(art, 1) : CardBacks.PickOpponent(art);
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
                CreateSide(stage, owner, onEmptyClick);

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
            _clock = Ui.Text("ClockText", clock, "", 30, 0, 344, 336, 76, Ui.Gold);
            _clock.enableAutoSizing = false;
            _clock.lineSpacing = -3;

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
            _resourceHint = Ui.Panel("Resource hint", stage, null, ResourceBronze,
                0, 0, ResourceHintWidth, ResourceHintHeight).rectTransform;
            Ui.Panel("Hint background", _resourceHint, null, new Color32(36, 24, 17, 255),
                1, 1, ResourceHintWidth - 2, ResourceHintHeight - 2);
            _resourceHintTitle = Ui.Text("Title", _resourceHint, "", 21, 12, 4,
                ResourceHintWidth - 24, 25, Ui.Gold, TextAlignmentOptions.MidlineLeft, outlined: false);
            _resourceHintBody = Ui.Text("Explanation", _resourceHint, "", 18, 12, 29,
                ResourceHintWidth - 24, 37, Ui.Pale, TextAlignmentOptions.MidlineLeft, outlined: false);
            _resourceHint.gameObject.SetActive(false);
        }

        private void CreateSide(RectTransform stage, int owner, Action onEmptyClick)
        {
            Ui.Panel("ManaPanel", stage, _art["Board/panel"], new Color(.07f, .09f, .13f, .86f), 1236, ManaY[owner] - 6, 424, 64).type = Image.Type.Sliced;
            _mana[owner] = new Image[BattleEngine.MaxMana];
            _manaLight[owner] = new Image[BattleEngine.MaxMana];
            for (var i = 0; i < BattleEngine.MaxMana; i++)
            {
                _mana[owner][i] = Ui.Image("Mana", stage, _art["Board/mana_empty"], 1234 + i * 30, ManaY[owner] - 8, 66, 66);
                _manaLight[owner][i] = Ui.Light("ManaLight", stage, EffectSprites.Dot, Color.clear, 1222 + i * 30, ManaY[owner] - 20, 90, 90, true);
            }
            _manaText[owner] = Ui.BattleNumber("ManaText", stage, "", 40, 1548, ManaY[owner] - 3, 112, 56, new Color(.86f, .94f, 1));
            CreateDeck(stage, owner);
            _graveyard[owner] = CreateResource(stage, owner, false, EffectSprites.Gravestone, onEmptyClick);
            _corpses[owner] = CreateResource(stage, owner, true, _art["Board/deathrattle"], onEmptyClick);
        }

        private TextMeshProUGUI CreateResource(RectTransform stage, int owner, bool corpses, Sprite symbol, Action onEmptyClick)
        {
            float x = ResourceRight - ResourceWidth - (corpses ? 0 : ResourceWidth + ResourceGap);
            float y = ManaY[owner] + 60;
            var border = Ui.Panel((corpses ? "Corpses " : "Graveyard ") + owner,
                stage, null, ResourceBronze, x, y, ResourceWidth, ResourceHeight, true);
            var background = Ui.Panel("Resource plaque", border.transform, _art["Board/panel"],
                new Color32(63, 43, 30, 255), 1, 1, ResourceWidth - 2, ResourceHeight - 2);
            background.type = Image.Type.Sliced;
            var icon = Ui.Image("Icon", border.transform, symbol, 7, 5, 28, 28);
            icon.preserveAspect = true;
            if (!corpses) icon.color = new Color32(220, 207, 176, 255);
            var label = Ui.BattleNumber("Count", border.transform, "0", 25, 37, 0,
                ResourceWidth - 41, ResourceHeight, Ui.Pale);
            label.characterSpacing = 0;
            label.fontSizeMin = 14;
            label.fontSizeMax = 25;
            label.enableAutoSizing = true;
            var pointer = border.gameObject.AddComponent<PointerRelay>();
            pointer.Clicked = onEmptyClick;
            pointer.Hovered = over =>
            {
                border.color = over ? ResourceBronzeHover : ResourceBronze;
                if (over) ShowResourceHint(border, corpses);
                else if (_hoveredResource == border)
                {
                    _hoveredResource = null;
                    _resourceHint.gameObject.SetActive(false);
                }
            };
            return label;
        }

        private void ShowResourceHint(Image resource, bool corpses)
        {
            if (_hoveredResource && _hoveredResource != resource)
                _hoveredResource.color = ResourceBronze;
            _hoveredResource = resource;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(_resourceHint.parent, resource.rectTransform);
            var stage = (RectTransform)_resourceHint.parent;
            var hintX = Mathf.Clamp(bounds.max.x - stage.rect.xMin - ResourceHintWidth, 8, Ui.Width - ResourceHintWidth - 8);
            var hintY = Mathf.Clamp(stage.rect.yMax - bounds.min.y + 8, 8, Ui.Height - ResourceHintHeight - 8);
            Ui.Place(_resourceHint, hintX, hintY);
            _resourceHintTitle.text = corpses
                ? CardLocalization.Text("Трупы", "Трупы", "Zwłoki", "Corpses")
                : CardLocalization.Text("Кладбище", "Могілкі", "Cmentarz", "Graveyard");
            _resourceHintBody.text = corpses
                ? CardLocalization.Text("Запас трупов, который расходуют некоторые карты.",
                    "Запас трупаў, які расходуюць некаторыя карты.",
                    "Zapas zwłok zużywanych przez niektóre karty.",
                    "Corpses available to spend on certain cards.")
                : CardLocalization.Text("Сколько погибших существ сейчас на кладбище.",
                    "Колькі загінулых істот цяпер на могілках.",
                    "Liczba poległych jednostek, które są teraz na cmentarzu.",
                    "How many fallen creatures are currently in the graveyard.");
            _resourceHint.SetAsLastSibling();
            _resourceHint.gameObject.SetActive(true);
        }

        internal Vector2 DeckAt(int owner)
        {
            var front = _deckCards[owner][0].rectTransform;
            var parent = (RectTransform)_deckText[owner].transform.parent.parent.parent;
            var position = (Vector2)parent.InverseTransformPoint(front.position);
            return position - new Vector2(parent.rect.xMin, parent.rect.yMax);
        }

        internal Sprite BackFor(int owner) => owner == 1 ? _opponentBack : CardBacks.ForOwner(_art, owner);

        private void CreateDeck(RectTransform stage, int owner)
        {
            const float width = 168;
            const float height = 265;
            const float counterSize = 56;
            var deck = Ui.Rect("Deck pile " + owner, stage, DeckCenterX - width * .5f, DeckY[owner], width, height);
            Ui.Image("Deck stand", deck, _art["Board/deck"], 2, 0, width - 4, 208);
            Ui.Panel("Contact shadow", deck, EffectSprites.Dot, new Color(.035f, .022f, .015f, .62f),
                5, 147, width - 10, 52);
            _deckCards[owner] = new Image[DeckDepthLayers + 1];
            var back = BackFor(owner);
            for (var depth = DeckDepthLayers; depth >= 0; depth--)
            {
                var shade = 1f - .085f * depth;
                var layer = Ui.Panel(depth == 0 ? "Front card" : "Deck edge " + depth, deck, back,
                    new Color(shade, shade, shade, 1),
                    (width - DeckFaceWidth) * .5f + depth * FullDeckEdgeStep.x,
                    DeckFaceOffsetY - depth * FullDeckEdgeStep.y, DeckFaceWidth, DeckFaceHeight);
                layer.preserveAspect = true;
                layer.enabled = false;
                _deckCards[owner][depth] = layer;
            }
            const float counterTop = 208;
            var badgeX = (width - counterSize) * .5f;
            var plaque = Ui.Image("Deck count plaque", deck, _art["Board/end_turn"],
                badgeX, counterTop, counterSize, counterSize);
            plaque.preserveAspect = true;
            _deckText[owner] = Ui.BattleNumber("Cards remaining", plaque.transform, "0", 30, 2, 0,
                counterSize - 4, counterSize, Ui.Pale);
            _deckText[owner].characterSpacing = 0;
        }

        internal void ShowDeck(int owner, int count)
        {
            count = Mathf.Max(0, count);
            var edges = Mathf.Clamp(count - 1, 0, DeckDepthLayers);
            // Compress the visible edges for every card drawn, keeping the top card and its
            // animation origin still. Editing the stack's parent transform remains independent.
            var fullness = Mathf.Clamp01((count - 1) / 29f);
            var step = Vector2.Lerp(new Vector2(1f, .8f), FullDeckEdgeStep, fullness);
            var delta = step - _deckEdgeSteps[owner];
            _deckEdgeSteps[owner] = step;
            var layers = _deckCards[owner];
            var back = BackFor(owner);
            for (var depth = 0; depth < layers.Length; depth++)
            {
                layers[depth].enabled = count > 0 && depth <= edges;
                if (depth != 0 && delta != Vector2.zero)
                    layers[depth].rectTransform.anchoredPosition += delta * depth;
                if (layers[depth].sprite != back)
                    layers[depth].sprite = back;
            }
            _deckText[owner].text = count.ToString();
            _deckText[owner].color = count == 0 ? Ui.Gold * new Color(1, 1, 1, .7f) : Ui.Pale;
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
            _clock.text = $"<b>{state.Time:00}:00</b>\n<size=24>{phaseLabel}</size>";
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
                if (!_preview && i >= _shownMana[owner] && i < player.Mana && !GameSettings.ReducedMotion)
                    Tween.Scale(_mana[owner][i].rectTransform, 1.5f, 1, .4f, Ease.OutCubic, startDelay: delay);
                // A crystal lights up when it fills and flickers out when it is spent.
                if (!_preview && (i >= _shownMana[owner] != i >= player.Mana))
                {
                    var light = _manaLight[owner][i];
                    Tween.StopAll(light);
                    light.color = i < player.Mana ? new Color(.45f, .75f, 1, .9f) : new Color(.7f, .85f, 1, .5f);
                    Tween.Alpha(light, 0, .5f, Ease.OutQuad, startDelay: delay);
                }
                _mana[owner][i].sprite = _art[i < player.Mana ? "Board/mana_full" : "Board/mana_empty"];
                _mana[owner][i].color = i < player.Mana ? Color.white : i < player.MaxMana
                    ? new Color(1, 1, 1, .96f) : new Color(.86f, .92f, 1, .68f);
            }
            _shownMana[owner] = player.Mana;
            _manaText[owner].text = player.Mana + "/" + player.MaxMana;
            ShowDeck(owner, player.Deck);
            _graveyard[owner].text = player.Graveyard.ToString();
            _corpses[owner].text = player.Corpses.ToString();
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

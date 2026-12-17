using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // A full card used in the hand, collection, deck editor and previews.
    internal sealed class CardView : MonoBehaviour
    {
        public const float Width = 176;
        public const float Height = 264;

        private BattleArt _art;
        private Glow _glow;
        private Image _face;
        private LayeredCardFace _layers;
        private CardSnapshot _snapshot;
        private bool _layered;
        private bool _faceDown;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _effect;
        private string _printedEffect;
        private Image _back;
        private Image _burn;
        private TextMeshProUGUI _burnTurns;
        private Image _costGem;
        private Image _corpseCostIcon;
        private int? _legacyCorpseCost;
        private int _additionalCorpseCost;
        private int? _mixedManaCost;
        private Image _additionalCorpsePlate;
        private TextMeshProUGUI _additionalCorpseNumber;
        private TextMeshProUGUI _cost;
        private Material _burning;
        private Vector2? _place;
        private float _angle;

        public string Uid { get; private set; }
        public string CardId { get; private set; }
        public RectTransform Rect { get; private set; }
        public PointerRelay Pointer { get; private set; }

        public static CardView Create(Transform parent, BattleArt art, string cardId, string uid, float width = Width, Sprite back = null)
        {
            var scale = width / Width;
            var rect = Ui.Rect("Card " + cardId, parent, 0, 0, width, Height * scale);
            var view = rect.gameObject.AddComponent<CardView>();
            view.Rect = rect;
            view._art = art;
            view.Uid = uid;
            view.CardId = cardId;
            view._glow = MythicalWars.Game.Glow.Create("Glow", rect, art["Board/glow_card"], -18 * scale, -18 * scale, 212 * scale, 300 * scale);
            view._face = Ui.Image("Face", rect, null, 0, 0, width, Height * scale, true);
            view._title = FaceText("Title", rect, 174, 752, 676, 97, 60, width / 1024, Ui.Gold);
            view._effect = FaceText("Effect", rect, 145, 1060, 734, 306, 68, width / 1024, new Color(.095f, .058f, .033f));
            view._effect.richText = true;
            view._effect.lineSpacing = 0;
            view._effect.lineSpacingAdjustment = -14;
            view._burn = Ui.Panel("Burn", rect, art["Board/panel"], new Color(1, .35f, .1f, .28f), 8 * scale, 8 * scale, width - 16 * scale, (Height - 16) * scale);
            view._burn.type = Image.Type.Sliced;
            view._burn.enabled = false;
            view._burnTurns = Ui.Number("Burn turns", rect, "", 26 * scale, 121 * scale, 8 * scale, 50 * scale, 40 * scale);
            view._burnTurns.color = new Color(1f, .64f, .3f);
            view._burnTurns.enabled = false;
            view._costGem = Ui.Image("Cost", rect, art["Board/cost"], -7 * scale, -6 * scale, 58 * scale, 60 * scale);
            view._cost = Ui.Number("CostValue", rect, "", 40 * scale, -18 * scale, -4 * scale, 80 * scale, 56 * scale);
            view._corpseCostIcon = Ui.Image("Corpse cost icon", rect, art["Board/deathrattle"],
                1 * scale, 14 * scale, 22 * scale, 22 * scale);
            view._corpseCostIcon.preserveAspect = true;
            view._corpseCostIcon.color = LayeredCardFace.CorpseCostTint;
            view._corpseCostIcon.enabled = false;
            view._additionalCorpsePlate = Ui.Image("Additional corpse plate", rect, EffectSprites.Disc,
                44 * scale, 4 * scale, 55 * scale, 43 * scale);
            view._additionalCorpsePlate.color = new Color32(52, 48, 42, 244);
            view._additionalCorpsePlate.transform.SetSiblingIndex(view._corpseCostIcon.transform.GetSiblingIndex());
            view._additionalCorpseNumber = Ui.Number("Additional corpse cost", rect, "", 26 * scale,
                64 * scale, 4 * scale, 36 * scale, 40 * scale, LayeredCardFace.CorpseCostTint);
            view._costGem.enabled = false;
            view._back = Ui.Image("Back", rect, back ?? art["Board/card_back"], 0, 0, width, Height * scale);
            view._back.preserveAspect = back != null;
            view._back.enabled = false;
            view.RefreshFace();
            CardLocalization.LanguageChanged += view.RefreshFace;
            view.Pointer = rect.gameObject.AddComponent<PointerRelay>();
            return view;
        }

        // Another card in the same view: a list that scrolls keeps its views.
        public void Bind(string cardId)
        {
            if (CardId == cardId)
                return;
            CardId = cardId;
            name = "Card " + cardId;
            RefreshFace();
        }

        internal static TextMeshProUGUI FaceText(string name, Transform parent, float x, float y, float width, float height,
            float size, float scale, Color color)
        {
            var unit = scale;
            var label = Ui.Text(name, parent, "", size * unit, x * unit, y * unit, width * unit, height * unit, color, outlined: false);
            label.fontSizeMin = size * unit * .3f;
            label.overflowMode = TextOverflowModes.Truncate;
            label.richText = false;
            return label;
        }

        internal static float EffectFontSize(string id) => id == "NCR-027" ? 58 : 68;

        private void RefreshFace()
        {
            var id = CardId == BattleEngine.CoinId ? "SYS-001" : CardId;
            _effect.fontSizeMax = EffectFontSize(id) * Rect.rect.width / 1024f;
            var card = _art.Card(id);
            _legacyCorpseCost = card?.CostType == CostType.Corpses ? card.CostValue : null;
            _additionalCorpseCost = card?.AdditionalCorpseCost ?? 0;
            _mixedManaCost = _additionalCorpseCost > 0 ? card.CostValue : null;
            var illustration = _art.CardIllustration(id);
            var artSource = illustration ?? (card?.Type == CardType.Creature ? _art.Portrait(id) : _art.Find("CardTemplates/" + id));
            var hasFace = id != null && _art.Face(id) != null;
            _layered = (card != null || id == "SYS-001") &&
                (artSource != null || card?.Type == CardType.Creature && !hasFace) &&
                _art.Find("CreatureCard/frame") != null;
            if (_layered)
            {
                _layers ??= new LayeredCardFace(Rect, _art, Rect.rect.width);
                _layers.SetCard(id, card, artSource);
                _layers.ShowCost(_snapshot?.CardId == CardId ? _snapshot : null);
                RefreshVisibility();
                return;
            }

            var template = card?.Type == CardType.Creature ? _art.Find("CardTemplates/" + id) : artSource;
            var text = (Title: "", Effect: "", Flavor: "");
            var localized = template != null && CardLocalization.TryReadFace(id, out text);
            _face.sprite = localized ? template : id == null ? null : Face(_art, id);
            _title.text = localized ? text.Title : "";
            _printedEffect = localized ? text.Effect : "";
            ShowLegacyEffect();
            RefreshVisibility();
        }

        // The price of a card in the hand is drawn large over the face. Null clears everything that is over the face.
        public void Show(CardSnapshot card)
        {
            _snapshot = card;
            if (_layered)
                _layers.ShowCost(card);
            else
                ShowLegacyEffect();

            RefreshVisibility();

            _burnTurns.text = card?.BurnTurnsLeft?.ToString() ?? "";
            if (card == null)
                Glow(null);
        }

        private void ShowLegacyEffect() =>
            CardLocalization.SetFaceEffect(_effect, CardLocalization.ApplySpellDamage(
                _printedEffect, CardId, _snapshot?.CardId == CardId ? _snapshot?.SpellDamageBonus ?? 0 : 0));

        public void Glow(Color? color)
        {
            _glow.Set(color);
        }

        public void TurnOver(bool down)
        {
            _faceDown = down;
            RefreshVisibility();
        }

        private void RefreshVisibility()
        {
            _back.enabled = _faceDown;
            _burn.enabled = _burnTurns.enabled = !_faceDown && _snapshot?.CardId == CardId && _snapshot?.Burns == true;
            var legacy = !_faceDown && !_layered;
            _face.enabled = _title.enabled = _effect.enabled = legacy;
            var snapshot = _snapshot?.CardId == CardId ? _snapshot : null;
            var corpse = _legacyCorpseCost.HasValue;
            var showCost = legacy && (snapshot != null || corpse || _mixedManaCost.HasValue);
            var cost = snapshot?.Cost ?? _legacyCorpseCost ?? _mixedManaCost;
            _costGem.enabled = _cost.enabled = showCost;
            var additional = legacy && _additionalCorpseCost > 0;
            var iconScale = Rect.rect.width / Width;
            Ui.Place(_corpseCostIcon.rectTransform, (additional ? 49 : 1) * iconScale, 14 * iconScale);
            _corpseCostIcon.enabled = showCost && corpse || additional;
            _additionalCorpsePlate.enabled = _additionalCorpseNumber.enabled = additional;
            _additionalCorpseNumber.text = additional ? _additionalCorpseCost.ToString() : "";
            if (showCost)
            {
                var scale = Rect.rect.width / Width;
                _costGem.sprite = corpse ? EffectSprites.Disc : _art["Board/cost"];
                _costGem.color = corpse ? new Color32(52, 48, 42, 244) : Color.white;
                Ui.Place(_cost.rectTransform, (corpse ? -2 : -18) * scale, -4 * scale);
                _cost.text = cost?.ToString() ?? "";
                _cost.color = snapshot != null && snapshot.Cost != snapshot.BaseCost
                    ? snapshot.Cost < snapshot.BaseCost ? Ui.Green : Ui.Red
                    : corpse ? (Color)LayeredCardFace.CorpseCostTint : Color.white;
            }
            _layers?.SetVisible(!_faceDown && _layered);
            _burn.transform.SetAsLastSibling();
            _burnTurns.transform.SetAsLastSibling();
        }

        internal Vector3 LayoutScale { get; set; } = Vector3.one;

        // Does nothing when the card already goes there.
        public void MoveTo(Vector2 position, float angle)
        {
            if (_place == position && Mathf.Approximately(_angle, angle))
                return;
            _place = position;
            _angle = angle;
            Ui.MoveTo(Rect, position, Motion.Layout);
            var rotation = Quaternion.Euler(0, 0, angle);
            if (GameSettings.ReducedMotion)
                Rect.localRotation = rotation;
            else
                Tween.LocalRotation(Rect, rotation, Motion.Layout, Ease.OutCubic);
            if (Rect.localScale != LayoutScale)
                Rect.localScale = LayoutScale;
        }

        // The card follows the pointer and leans to the side it goes.
        public void Follow(Vector2 position)
        {
            _place = null;
            Tween.StopAll(Rect);
            var lean = Mathf.Clamp((position.x - Rect.anchoredPosition.x) * -.5f, -18, 18);
            Rect.anchoredPosition = position;
            if (!GameSettings.ReducedMotion)
                Rect.localRotation = Quaternion.Slerp(Rect.localRotation, Quaternion.Euler(0, 0, lean), Mathf.Clamp01(12 * Time.deltaTime));
        }

        // The card burns away from below and is destroyed.
        public void Burn(Color edge, float duration)
        {
            Show(null);
            _title.enabled = _effect.enabled = false;
            _burning = Fx.Burning(edge);
            _face.material = _back.material = _burning;
            if (_layered && !_faceDown)
                _layers.Burn(_burning);
            Tween.Custom(this, 0f, 1f, duration, (view, share) =>
            {
                Fx.Burn(view._burning, share);
                view._layers?.SetBurnProgress(share);
            }).OnComplete(gameObject, Destroy);
        }

        private void OnDestroy()
        {
            CardLocalization.LanguageChanged -= RefreshFace;
            _layers?.Release();
            if (_burning != null)
                Destroy(_burning);
        }

        public static Sprite Face(BattleArt art, string cardId)
        {
            return art.Face(cardId == BattleEngine.CoinId ? "SYS-001" : cardId);
        }
    }
}

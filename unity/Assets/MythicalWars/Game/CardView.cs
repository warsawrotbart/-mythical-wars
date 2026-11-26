using MythicalWars.Engine.Battle;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // A card face drawn by the web version; the price is drawn over it when an effect changes it.
    internal sealed class CardView : MonoBehaviour
    {
        public const float Width = 176;
        public const float Height = 264;

        private BattleArt _art;
        private Glow _glow;
        private Image _face;
        private Image _back;
        private Image _burn;
        private Image _costGem;
        private TextMeshProUGUI _cost;
        private Material _burning;
        private Vector2? _place;
        private float _angle;

        public string Uid { get; private set; }
        public string CardId { get; private set; }
        public RectTransform Rect { get; private set; }
        public PointerRelay Pointer { get; private set; }

        public static CardView Create(Transform parent, BattleArt art, string cardId, string uid, float width = Width)
        {
            var scale = width / Width;
            var rect = Ui.Rect("Card " + cardId, parent, 0, 0, width, Height * scale);
            var view = rect.gameObject.AddComponent<CardView>();
            view.Rect = rect;
            view._art = art;
            view.Uid = uid;
            view.CardId = cardId;
            view._glow = MythicalWars.Game.Glow.Create("Glow", rect, art["Board/glow_card"], -18 * scale, -18 * scale, 212 * scale, 300 * scale);
            view._face = Ui.Image("Face", rect, cardId == null ? null : Face(art, cardId), 0, 0, width, Height * scale, true);
            view._burn = Ui.Panel("Burn", rect, art["Board/panel"], new Color(1, .35f, .1f, .28f), 8 * scale, 8 * scale, width - 16 * scale, (Height - 16) * scale);
            view._burn.type = Image.Type.Sliced;
            view._burn.enabled = false;
            view._costGem = Ui.Image("Cost", rect, art["Board/cost"], -7 * scale, -6 * scale, 58 * scale, 60 * scale);
            view._cost = Ui.Number("CostValue", rect, "", 40 * scale, -18 * scale, -4 * scale, 80 * scale, 56 * scale);
            view._costGem.enabled = false;
            view._back = Ui.Image("Back", rect, art["Board/card_back"], 0, 0, width, Height * scale);
            view._back.enabled = false;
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
            _face.sprite = cardId == null ? null : Face(_art, cardId);
        }

        // The price of a card in the hand is drawn large over the face. Null clears everything that is over the face.
        public void Show(CardSnapshot card)
        {
            _costGem.enabled = card != null;
            _cost.text = card != null ? card.Cost.ToString() : "";
            _cost.color = card == null || card.Cost == card.BaseCost ? Color.white : card.Cost < card.BaseCost ? Ui.Green : Ui.Red;
            _burn.enabled = card != null && card.Burns;
            if (card == null)
                Glow(null);
        }

        public void Glow(Color? color)
        {
            _glow.Set(color);
        }

        public void TurnOver(bool down)
        {
            _back.enabled = down;
            _face.enabled = !down;
        }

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
            if (Rect.localScale != Vector3.one)
                Rect.localScale = Vector3.one;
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
            _burning = Fx.Burning(edge);
            _face.material = _back.material = _burning;
            Tween.Custom(this, 0f, 1f, duration, (view, share) => Fx.Burn(view._burning, share)).OnComplete(gameObject, Destroy);
        }

        private void OnDestroy()
        {
            if (_burning != null)
                Destroy(_burning);
        }

        public static Sprite Face(BattleArt art, string cardId)
        {
            return art.Face(cardId == BattleEngine.CoinId ? "SYS-001" : cardId);
        }
    }
}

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

        private Glow _glow;
        private Image _face;
        private Image _back;
        private Image _burn;
        private Image _costGem;
        private TextMeshProUGUI _cost;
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
            view.Uid = uid;
            view.CardId = cardId;
            view._glow = MythicalWars.Game.Glow.Create("Glow", rect, art["Board/glow_card"], -18 * scale, -18 * scale, 212 * scale, 300 * scale);
            view._face = Ui.Image("Face", rect, cardId == null ? null : Face(art, cardId), 0, 0, width, Height * scale, true);
            view._burn = Ui.Panel("Burn", rect, art["Board/panel"], new Color(1, .35f, .1f, .28f), 8 * scale, 8 * scale, width - 16 * scale, (Height - 16) * scale);
            view._burn.type = Image.Type.Sliced;
            view._burn.enabled = false;
            view._costGem = Ui.Image("Cost", rect, art["Board/cost"], 2 * scale, 4 * scale, 40 * scale, 42 * scale);
            view._cost = Ui.Text("CostValue", rect, "", 30 * scale, -8 * scale, 4 * scale, 60 * scale, 42 * scale);
            view._costGem.enabled = false;
            view._back = Ui.Image("Back", rect, art["Board/card_back"], 0, 0, width, Height * scale);
            view._back.enabled = false;
            view.Pointer = rect.gameObject.AddComponent<PointerRelay>();
            return view;
        }

        // Null clears everything that is over the face.
        public void Show(CardSnapshot card)
        {
            var changed = card != null && card.Cost != card.BaseCost;
            _costGem.enabled = changed;
            _cost.text = changed ? card.Cost.ToString() : "";
            _cost.color = changed && card.Cost < card.BaseCost ? Ui.Green : Ui.Red;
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

        public static Sprite Face(BattleArt art, string cardId)
        {
            return art.Face(cardId == BattleEngine.CoinId ? "SYS-001" : cardId);
        }
    }
}

using MythicalWars.Engine.Battle;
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

        private Image _glow;
        private Image _burn;
        private Image _costGem;
        private TextMeshProUGUI _cost;

        public string Uid { get; private set; }
        public RectTransform Rect { get; private set; }
        public PointerRelay Pointer { get; private set; }

        public static CardView Create(Transform parent, BattleArt art, string cardId, string uid, float width = Width)
        {
            var scale = width / Width;
            var rect = Ui.Rect("Card " + cardId, parent, 0, 0, width, Height * scale);
            var view = rect.gameObject.AddComponent<CardView>();
            view.Rect = rect;
            view.Uid = uid;
            view._glow = Ui.Image("Glow", rect, art["Board/glow_card"], -18 * scale, -18 * scale, 212 * scale, 300 * scale);
            view._glow.enabled = false;
            Ui.Image("Face", rect, Face(art, cardId), 0, 0, width, Height * scale, true);
            view._burn = Ui.Panel("Burn", rect, art["Board/panel"], new Color(1, .35f, .1f, .28f), 8 * scale, 8 * scale, width - 16 * scale, (Height - 16) * scale);
            view._burn.type = Image.Type.Sliced;
            view._burn.enabled = false;
            view._costGem = Ui.Image("Cost", rect, art["Board/cost"], 2 * scale, 4 * scale, 40 * scale, 42 * scale);
            view._cost = Ui.Text("CostValue", rect, "", 30 * scale, -8 * scale, 4 * scale, 60 * scale, 42 * scale);
            view._costGem.enabled = false;
            view.Pointer = rect.gameObject.AddComponent<PointerRelay>();
            return view;
        }

        public void Show(HandCard hand, BattleEngine engine, Color? glow)
        {
            var cost = engine.CurrentCost(0, hand);
            var baseCost = engine.State.Cards.TryGetValue(hand.CardId, out var card) ? card.CostValue ?? 0 : 0;
            _costGem.enabled = cost != baseCost;
            _cost.text = cost == baseCost ? "" : cost.ToString();
            _cost.color = cost < baseCost ? Ui.Green : Ui.Red;
            _burn.enabled = hand.BurnTurnsLeft != null;
            Glow(glow);
        }

        public void Glow(Color? color)
        {
            _glow.enabled = color != null;
            if (color != null)
                _glow.color = color.Value;
        }

        public static Sprite Face(BattleArt art, string cardId)
        {
            return art.Face(cardId == BattleEngine.CoinId ? "SYS-001" : cardId);
        }
    }
}

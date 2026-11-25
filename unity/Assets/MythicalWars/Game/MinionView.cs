using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal sealed class MinionView : MonoBehaviour
    {
        public const float Width = 120;
        public const float Height = 180;

        private Image _glow;
        private Image _taunt;
        private Image _portrait;
        private Image _time;
        private TextMeshProUGUI _attack;
        private TextMeshProUGUI _health;
        private TextMeshProUGUI _state;
        private BattleArt _art;

        public string Uid { get; private set; }
        public string CardId { get; private set; }
        public int Owner { get; private set; }
        public int ShownHealth { get; private set; }
        public RectTransform Rect { get; private set; }
        public RectTransform Body { get; private set; }
        public PointerRelay Pointer { get; private set; }

        public static MinionView Create(Transform parent, BattleArt art, Minion minion, int owner)
        {
            var rect = Ui.Rect("Minion " + minion.Uid, parent, 0, 0, Width, Height);
            var view = rect.gameObject.AddComponent<MinionView>();
            view.Rect = rect;
            view._art = art;
            view.Uid = minion.Uid;
            view.CardId = minion.CardId;
            view.Owner = owner;
            view.ShownHealth = minion.Health;
            view.Body = Ui.Rect("Body", rect, 0, 0, Width, Height);
            view._taunt = Ui.Image("Taunt", view.Body, art["Board/armor"], -8, -4, 136, 172);
            view._glow = Ui.Image("Glow", view.Body, art["Board/glow_oval"], -24, -14, 168, 194);
            view._portrait = Ui.Image("Portrait", view.Body, art.Portrait(minion.CardId), 0, 8, 120, 143, true);
            view._time = Ui.Image("Time", view.Body, null, -6, 0, 34, 34);
            view._attack = Badge(view.Body, art["Board/attack"], -12, 126);
            view._health = Badge(view.Body, art["Board/health"], 82, 126);
            view._state = Ui.Text("State", view.Body, "", 16, -20, 64, 160, 60, Color.white);
            view.Pointer = rect.gameObject.AddComponent<PointerRelay>();
            return view;
        }

        public void Show(Minion minion, BattleEngine engine, Color? glow)
        {
            ShownHealth = minion.Health;
            var attack = engine.EffectiveAttack(minion);
            var baseAttack = engine.State.Cards.TryGetValue(minion.CardId, out var card) ? card.Attack ?? 0 : minion.Attack;
            _attack.text = attack.ToString();
            _attack.color = attack > baseAttack ? Ui.Green : attack < baseAttack ? Ui.Red : Color.white;
            _health.text = minion.Health.ToString();
            _health.color = minion.Health < minion.MaxHealth ? Ui.Wounded : minion.MaxHealth > (card?.Health ?? minion.MaxHealth) ? Ui.Green : Color.white;
            _taunt.enabled = minion.Taunt;
            _portrait.color = minion.Has(TimedKind.Frozen) ? new Color(.55f, .8f, 1f) : minion.Infected ? new Color(.7f, 1f, .6f) : Color.white;
            var alpha = minion.Stealth ? .5f : 1f;
            _portrait.color = new Color(_portrait.color.r, _portrait.color.g, _portrait.color.b, alpha);
            _time.enabled = minion.Affinity != TimeAffinity.None;
            if (_time.enabled)
                _time.sprite = _art[minion.Affinity == TimeAffinity.Night ? "Board/moon" : "Board/sun"];
            _time.color = engine.IncomingMultiplier(minion) > 1 ? new Color(1, .45f, .45f) : Color.white;
            _state.text = minion.Has(TimedKind.Frozen) ? "скована" : minion.Stealth ? "маскировка" : minion.Reborn ? "перерождение" : "";
            Glow(glow);
        }

        public void Glow(Color? color)
        {
            _glow.enabled = color != null;
            if (color != null)
                _glow.color = color.Value;
        }

        private static TextMeshProUGUI Badge(Transform parent, Sprite sprite, float x, float y)
        {
            Ui.Image("Badge", parent, sprite, x, y, 50, 48);
            return Ui.Text("Value", parent, "", 32, x - 10, y, 70, 48);
        }
    }
}

using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal sealed class MinionView : MonoBehaviour
    {
        public const float Width = 120;
        public const float Height = 180;

        private Glow _glow;
        private Image _taunt;
        private Image _portrait;
        private Image _time;
        private TextMeshProUGUI _attack;
        private TextMeshProUGUI _health;
        private TextMeshProUGUI _state;
        private Image _flash;
        private CanvasGroup _group;
        private BattleArt _art;
        private Vector2 _home;
        private Vector2? _place;
        private MinionSnapshot _shown;

        public string Uid { get; private set; }
        public string CardId { get; private set; }
        public int Owner { get; private set; }
        public RectTransform Rect { get; private set; }
        public RectTransform Body { get; private set; }
        public PointerRelay Pointer { get; private set; }

        public static MinionView Create(Transform parent, BattleArt art, MinionSnapshot minion, int owner)
        {
            var rect = Ui.Rect("Minion " + minion.Uid, parent, 0, 0, Width, Height);
            var view = rect.gameObject.AddComponent<MinionView>();
            view.Rect = rect;
            view._art = art;
            view.Uid = minion.Uid;
            view.CardId = minion.CardId;
            view.Owner = owner;
            view.Body = Ui.Rect("Body", rect, 0, 0, Width, Height);
            view._home = view.Body.anchoredPosition;
            view._group = view.Body.gameObject.AddComponent<CanvasGroup>();
            view._taunt = Ui.Image("Taunt", view.Body, art["Board/armor"], -8, -4, 136, 172);
            view._glow = MythicalWars.Game.Glow.Create("Glow", view.Body, art["Board/glow_oval"], -24, -14, 168, 194);
            view._portrait = Ui.Image("Portrait", view.Body, art.Portrait(minion.CardId), 0, 8, 120, 143, true);
            view._flash = Ui.Panel("Flash", view.Body, EffectSprites.Dot, Color.clear, -40, -20, 200, 200);
            view._time = Ui.Image("Time", view.Body, null, -6, 0, 34, 34);
            view._attack = Badge(view.Body, art["Board/attack"], -12, 126);
            view._health = Badge(view.Body, art["Board/health"], 82, 126);
            view._state = Ui.Text("State", view.Body, "", 16, -20, 64, 160, 60, Color.white);
            view.Pointer = rect.gameObject.AddComponent<PointerRelay>();
            return view;
        }

        public void Show(MinionSnapshot minion)
        {
            Change(_attack, _shown?.Attack, minion.Attack);
            Change(_health, _shown == null ? (int?)null : Mathf.Max(0, _shown.Health), Mathf.Max(0, minion.Health));
            if (_shown != null && !_shown.Frozen && minion.Frozen)
                Flash(new Color(.5f, .85f, 1), .6f);
            _shown = minion;
            _attack.color = minion.Attack > minion.BaseAttack ? Ui.Green : minion.Attack < minion.BaseAttack ? Ui.Red : Color.white;
            _health.color = minion.Health < minion.MaxHealth ? Ui.Wounded : minion.MaxHealth > minion.BaseHealth ? Ui.Green : Color.white;
            _taunt.enabled = minion.Taunt;
            var tint = minion.Frozen ? new Color(.55f, .8f, 1f) : minion.Infected ? new Color(.74f, .9f, .66f) : Color.white;
            _portrait.color = new Color(tint.r, tint.g, tint.b, minion.Stealth ? .5f : 1f);
            _time.enabled = minion.Affinity != TimeAffinity.None;
            if (_time.enabled)
                _time.sprite = _art[minion.Affinity == TimeAffinity.Night ? "Board/moon" : "Board/sun"];
            _time.color = minion.Vulnerable ? new Color(1, .45f, .45f) : Color.white;
            _state.text = minion.Frozen ? "скована" : minion.Stealth ? "маскировка" : minion.Reborn ? "перерождение" : "";
        }

        private static void Change(TextMeshProUGUI label, int? before, int now)
        {
            label.text = now.ToString();
            if (before == null || before == now || GameSettings.ReducedMotion)
                return;
            Tween.StopAll(label.rectTransform);
            Tween.Scale(label.rectTransform, 1.5f, 1, .35f, Ease.OutCubic);
        }

        public void Glow(Color? color)
        {
            _glow.Set(color);
        }

        public void Flash(Color color, float duration)
        {
            Tween.StopAll(_flash);
            _flash.color = new Color(color.r, color.g, color.b, .95f);
            Tween.Alpha(_flash, 0, duration);
        }

        // Does nothing when the creature already goes there.
        public void MoveTo(Vector2 place)
        {
            if (_place == place)
                return;
            _place = place;
            Ui.MoveTo(Rect, place, Motion.Layout);
        }

        public void Hide(bool hidden)
        {
            _group.alpha = hidden ? 0 : 1;
        }

        // Falls onto the table.
        public void Appear()
        {
            Hide(false);
            Flash(new Color(1, .9f, .75f), .3f);
            if (GameSettings.ReducedMotion)
                return;
            Body.localScale = Vector3.one * 1.3f;
            Tween.Scale(Body, 1, Motion.Summon, Ease.InQuad);
            _group.alpha = .3f;
            Tween.Alpha(_group, 1, Motion.Summon * .6f);
        }

        public void Hurt()
        {
            Flash(new Color(.7f, .1f, .06f), .4f);
            if (!GameSettings.ReducedMotion)
                Tween.ShakeLocalRotation(Body, new Vector3(0, 0, 7), .35f, 18);
        }

        public void Knock(Vector2 direction)
        {
            if (!GameSettings.ReducedMotion && direction != Vector2.zero)
                Tween.PunchLocalPosition(Body, direction * 26, .3f, 2);
        }

        public Sequence Die()
        {
            Flash(new Color(.3f, .05f, .03f), Motion.Death);
            Glow(null);
            var fade = Sequence.Create(Tween.Alpha(_group, 0, Motion.Death, Ease.InQuad));
            return GameSettings.ReducedMotion ? fade : fade.Group(Tween.Scale(Body, .86f, Motion.Death, Ease.InQuad));
        }

        // Moves the body, not the place in the row.
        public Tween Lunge(Vector2 offset, float duration, Ease ease)
        {
            return Tween.UIAnchoredPosition(Body, _home + offset, duration, ease);
        }

        public void Rest()
        {
            Tween.StopAll(Body);
            Body.anchoredPosition = _home;
            Body.localScale = Vector3.one;
            Body.localRotation = Quaternion.identity;
            Hide(false);
        }

        private static TextMeshProUGUI Badge(Transform parent, Sprite sprite, float x, float y)
        {
            Ui.Image("Badge", parent, sprite, x, y, 50, 48);
            return Ui.Text("Value", parent, "", 32, x - 10, y, 70, 48);
        }
    }
}

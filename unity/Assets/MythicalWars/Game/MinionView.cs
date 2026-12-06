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
        public const float Width = 138;
        public const float Height = 207;

        private const float EffectSize = 24;
        private const float LargeEffectSize = 31;
        private const float EffectGap = 2;
        private const float EffectTop = 151;

        private Glow _glow;
        private Glow _frozenGlow;
        private Image _rebornAura;
        private Image _stealthAura;
        private Image _stealthMask;
        private Glow _curseGlow;
        private Image _endOfTurn;
        private Image _taunt;
        private Image _portrait;
        private Image _time;
        private Image _deathrattle;
        private Image _lifesteal;
        private Image _poison;
        private Image _poisonedAura;
        private Image _infection;
        private Image _curse;
        private TextMeshProUGUI _attack;
        private TextMeshProUGUI _health;
        private Image _flash;
        private CanvasGroup _group;
        private CanvasGroup _marks;
        private Material _burning;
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
            view._taunt = Ui.Image("Taunt", view.Body, art["Board/armor"], -9, -5, 156, 198);
            view._glow = MythicalWars.Game.Glow.Create("Glow", view.Body, art["Board/glow_oval"], -30, -18, 198, 228);
            var illustration = art.Find("Illustrations/" + minion.CardId);
            var portrait = illustration ?? art.Portrait(minion.CardId);
            var aperture = Ui.Image("Portrait mask", view.Body, EffectSprites.Disc, 1, 10, 136, 162);
            aperture.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            // Enlarge pre-rendered portraits under the aperture to hide their baked-in rim.
            var opening = aperture.rectTransform.sizeDelta;
            var size = opening + Vector2.one * 32;
            if (illustration != null)
            {
                var source = illustration.rect.size;
                size = minion.CardId == "TKN-020"
                    ? new Vector2(opening.x, opening.y - 8)
                    : source * Mathf.Max(opening.x / source.x, opening.y / source.y);
            }
            var offset = (opening - size) / 2;
            if (minion.CardId == "TKN-020")
                offset.y += 4;
            view._portrait = Ui.Image("Portrait", aperture.transform, portrait,
                offset.x, offset.y, size.x, size.y, true);
            if (portrait == null)
                view._portrait.color = Color.clear;
            view._stealthMask = Ui.Image("Stealth mask", aperture.transform, art["Board/effect_stealth_mask"], -3, -3, 142, 168);
            view._stealthMask.color = new Color(1, 1, 1, .58f);
            var frame = Ui.Image("Portrait frame", view.Body, EffectSprites.PortraitRim, -1, 7, 140, 168);
            frame.color = new Color(.86f, .68f, .31f);
            view._frozenGlow = MythicalWars.Game.Glow.Around("Frozen aura", frame.rectTransform, art["Board/water_freeze_card_active"]);
            view._rebornAura = Ui.Image("Reborn aura", view.Body, art["Board/effect_reborn"], -16, -12, 170, 207);
            view._stealthAura = Ui.Image("Stealth contour", view.Body, art["Board/effect_stealth_outline"], -16, -12, 170, 207);
            view._curseGlow = MythicalWars.Game.Glow.Create("Curse aura", view.Body, art["Board/glow_oval"], -17, -10, 172, 202);
            view._poisonedAura = Ui.Image("Poisoned aura", view.Body, art["Board/effect_poisoned"], -16, -12, 170, 207);
            view._poisonedAura.enabled = false;
            view._flash = Ui.Light("Flash", view.Body, EffectSprites.Dot, Color.clear, -51, -26, 240, 240);
            var marks = Ui.Rect("Marks", view.Body, 0, 0, Width, Height);
            view._marks = marks.gameObject.AddComponent<CanvasGroup>();
            view._time = Ui.Image("Time", marks, null, -8, -2, 42, 42);
            view._attack = Badge(marks, art["Board/attack"], 24, 149, 49, 47);
            view._health = Badge(marks, art["Board/health"], 114, 149);
            view._deathrattle = EffectIcon(marks, "Deathrattle", art["Board/effect_deathrattle"]);
            view._lifesteal = EffectIcon(marks, "Lifesteal", art["Board/effect_lifesteal"], LargeEffectSize);
            view._endOfTurn = EffectIcon(marks, "End of turn", art["Board/effect_end_turn"], LargeEffectSize);
            view._deathrattle.material = EffectSprites.PaleStatusIcon;
            view._endOfTurn.material = EffectSprites.PaleStatusIcon;
            view._endOfTurn.color = new Color(.86f, .93f, 1f);
            view._poison = EffectIcon(marks, "Poison", art["Board/effect_poison"]);
            view._infection = EffectIcon(marks, "Infection", EffectSprites.Rune);
            view._infection.color = new Color(.89f, .67f, .26f);
            view._curse = EffectIcon(marks, "Curse", art["Board/effect_curse"]);
            view.Pointer = rect.gameObject.AddComponent<PointerRelay>();
            return view;
        }

        public void Show(MinionSnapshot minion)
        {
            Change(_attack, _shown?.Attack, minion.Attack);
            Change(_health, _shown == null ? (int?)null : Mathf.Max(0, _shown.Health), Mathf.Max(0, minion.Health));
            if (_shown != null && !_shown.Frozen && minion.Frozen)
                Flash(new Color(.4f, .8f, 1), .6f);
            _shown = minion;
            _attack.color = minion.Attack > minion.BaseAttack ? Ui.Green : minion.Attack < minion.BaseAttack ? Ui.Red : Color.white;
            _health.color = minion.Health < minion.MaxHealth ? Ui.Red : minion.MaxHealth > minion.BaseHealth ? Ui.Green : Color.white;
            _taunt.enabled = minion.Taunt;
            ShowEffects(minion);
            _frozenGlow.Set(minion.Frozen ? Color.white : (Color?)null);
            _stealthMask.enabled = _stealthAura.enabled = minion.Stealth;
            _portrait.color = _portrait.sprite == null ? Color.clear : minion.Stealth ? new Color(.65f, .68f, .72f) : Color.white;
            _curseGlow.Set(minion.Cursed ? new Color(.7f, .25f, .95f, .9f) : (Color?)null);
            _time.enabled = minion.Affinity != TimeAffinity.None;
            if (_time.enabled)
                _time.sprite = _art[minion.Affinity == TimeAffinity.Night ? "Board/moon" : "Board/sun"];
            _time.color = minion.Vulnerable ? new Color(1, .45f, .45f) : Color.white;
            _rebornAura.enabled = minion.Reborn;
        }

        private static void Change(TextMeshProUGUI label, int? before, int now)
        {
            label.text = now.ToString();
            if (before == null || before == now || GameSettings.ReducedMotion)
                return;
            Tween.StopAll(label.rectTransform);
            Tween.Scale(label.rectTransform, 1.7f, 1, .4f, Ease.OutCubic);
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
            Flash(new Color(1, .86f, .6f), .35f);
            if (GameSettings.ReducedMotion)
                return;
            Body.localScale = Vector3.one * 1.3f;
            Tween.Scale(Body, 1, Motion.Summon, Ease.InQuad);
            _group.alpha = .3f;
            Tween.Alpha(_group, 1, Motion.Summon * .6f);
        }

        public void ShowPoisoned()
        {
            if (_poisonedAura.sprite == null)
                return;
            Tween.StopAll(_poisonedAura);
            _poisonedAura.enabled = true;
            _poisonedAura.color = Color.white;
            Tween.Alpha(_poisonedAura, 0, .45f);
        }

        public void Hurt()
        {
            Flash(new Color(1, .16f, .08f), .4f);
            if (!GameSettings.ReducedMotion)
                Tween.ShakeLocalRotation(Body, new Vector3(0, 0, 7), .35f, 18);
        }

        public void Knock(Vector2 direction)
        {
            if (!GameSettings.ReducedMotion && direction != Vector2.zero)
                Tween.PunchLocalPosition(Body, direction * 26, .3f, 2);
        }

        // The marks go out, the picture burns away from below.
        public Sequence Die()
        {
            Flash(new Color(1, .4f, .12f), Motion.Death * .7f);
            Glow(null);
            _frozenGlow.Set(null);
            _rebornAura.enabled = false;
            _stealthMask.enabled = _stealthAura.enabled = false;
            _curseGlow.Set(null);
            _taunt.enabled = false;
            var fade = Sequence.Create(Tween.Alpha(_marks, 0, Motion.Death * .4f));
            if (GameSettings.ReducedMotion)
                return fade.Group(Tween.Alpha(_group, 0, Motion.Death, Ease.InQuad));
            _burning = Fx.Burning(new Color(1, .42f, .1f));
            _portrait.material = _burning;
            return fade.Group(Tween.Custom(this, 0f, 1f, Motion.Death, (view, share) => Fx.Burn(view._burning, share)))
                .Group(Tween.Scale(Body, .92f, Motion.Death, Ease.InQuad));
        }

        private void OnDestroy()
        {
            if (_burning != null)
                Destroy(_burning);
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

        private void ShowEffects(MinionSnapshot minion)
        {
            var curse = minion.CurseSource || minion.Cursed;
            var small = (minion.Deathrattle ? 1 : 0) + (minion.Infected ? 1 : 0) + (curse ? 1 : 0) + (minion.Poison ? 1 : 0);
            var large = (minion.Lifesteal ? 1 : 0) + (minion.EndOfTurn ? 1 : 0);
            var gap = small + large >= 5 ? 0 : EffectGap;
            var rowWidth = small * EffectSize + large * LargeEffectSize + Mathf.Max(0, small + large - 1) * gap;
            var scale = rowWidth > 62 ? 62 / rowWidth : 1;
            var left = (Width - rowWidth * scale) / 2;
            PlaceEffect(_deathrattle, minion.Deathrattle, gap, scale, ref left);
            PlaceEffect(_lifesteal, minion.Lifesteal, gap, scale, ref left);
            PlaceEffect(_endOfTurn, minion.EndOfTurn, gap, scale, ref left);
            PlaceEffect(_poison, minion.Poison, gap, scale, ref left);
            PlaceEffect(_infection, minion.Infected, gap, scale, ref left);
            PlaceEffect(_curse, curse, gap, scale, ref left);
        }

        private static void PlaceEffect(Image icon, bool active, float gap, float scale, ref float left)
        {
            icon.enabled = active;
            if (!active)
                return;
            var fullSize = icon.rectTransform.sizeDelta.x;
            var size = fullSize * scale;
            icon.rectTransform.localScale = Vector3.one * scale;
            Ui.Place(icon.rectTransform, left + (size - fullSize) / 2, EffectTop + (LargeEffectSize - fullSize) / 2);
            left += size + gap * scale;
        }

        private static Image EffectIcon(Transform parent, string name, Sprite sprite, float size = EffectSize)
        {
            var icon = Ui.Image(name, parent, sprite, 0, EffectTop, size, size);
            icon.preserveAspect = true;
            icon.enabled = false;
            return icon;
        }

        // Draw the current value directly over its icon.
        private static TextMeshProUGUI Badge(Transform parent, Sprite sprite, float centerX, float centerY, float width = 42, float height = 40)
        {
            Ui.Image("Badge", parent, sprite, centerX - width / 2, centerY - height / 2, width, height);
            return Ui.Number("Value", parent, "", 24, centerX - 26, centerY - 17, 52, 36);
        }
    }
}

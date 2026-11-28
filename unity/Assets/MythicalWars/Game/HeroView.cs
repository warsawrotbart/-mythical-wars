using MythicalWars.Engine.Battle;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // Hero, weapon and hero power; the layout of battlefield-v02/hero/layout.json at 0.48.
    internal sealed class HeroView : MonoBehaviour
    {
        private BattleArt _art;
        private Glow _glow;
        private Glow _powerGlow;
        private Image _flash;
        private CanvasGroup _group;
        private Vector2 _home;
        private SideSnapshot _shown;
        private Image _portrait;
        private Image _armor;
        private Image _powerArt;
        private GameObject _weapon;
        private RawImage _weaponArt;
        private TextMeshProUGUI _health;
        private TextMeshProUGUI _armorValue;
        private TextMeshProUGUI _weaponAttack;
        private TextMeshProUGUI _weaponDurability;
        private TextMeshProUGUI _powerCost;

        public int Owner { get; private set; }
        public RectTransform Rect { get; private set; }
        public RectTransform Body { get; private set; }
        public PointerRelay Pointer { get; private set; }
        public PointerRelay PowerPointer { get; private set; }
        public PointerRelay WeaponPointer { get; private set; }

        public static HeroView Create(Transform parent, BattleArt art, int owner, float x, float y)
        {
            var rect = Ui.Rect("Hero " + owner, parent, x, y, 576, 245);
            var view = rect.gameObject.AddComponent<HeroView>();
            view.Rect = rect;
            view._art = art;
            view.Owner = owner;
            view.Body = Ui.Rect("Body", rect, 0, 0, 576, 245);
            view._home = view.Body.anchoredPosition;
            view._group = view.Body.gameObject.AddComponent<CanvasGroup>();
            view.CreateHero(view.Body);
            view.CreateWeapon(view.Body);
            view.CreatePower(rect);
            return view;
        }

        private void CreateHero(RectTransform rect)
        {
            _glow = MythicalWars.Game.Glow.Create("Glow", rect, _art["Board/glow_round"], 172, 0, 232, 232);
            _portrait = Ui.Image("Portrait", rect, null, 211, 38, 154, 154, true);
            Ui.Image("Frame", rect, _art["Board/hero_frame"], 182, 10, 211, 211);
            _flash = Ui.Panel("Flash", rect, EffectSprites.Dot, Color.clear, 158, -14, 260, 260);
            Ui.Image("Heart", rect, _art["Board/health"], 190, 163, 64, 61);
            _health = Ui.Text("Health", rect, "", 34, 182, 163, 80, 56);
            _armor = Ui.Image("Armor", rect, _art["Board/armor"], 324, 163, 50, 64);
            _armorValue = Ui.Text("ArmorValue", rect, "", 30, 314, 163, 70, 58);
            Pointer = _portrait.gameObject.AddComponent<PointerRelay>();
        }

        private void CreateWeapon(RectTransform rect)
        {
            var group = Ui.Rect("Weapon", rect, 62, 60, 125, 125);
            _weapon = group.gameObject;
            var mask = Ui.Image("Mask", group, _art["Board/disc"], 18, 18, 89, 89, true);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            _weaponArt = Ui.Rect("Art", mask.transform, 0, 0, 89, 89).gameObject.AddComponent<RawImage>();
            _weaponArt.raycastTarget = false;
            Ui.Image("Frame", group, _art["Board/weapon_frame"], 0, 0, 125, 125);
            Ui.Image("Attack", group, _art["Board/attack"], -10, 88, 52, 48);
            _weaponAttack = Ui.Text("AttackValue", group, "", 28, -20, 88, 72, 48);
            Ui.Image("Durability", group, _art["Board/durability"], 84, 86, 40, 51);
            _weaponDurability = Ui.Text("DurabilityValue", group, "", 28, 68, 86, 72, 48);
            WeaponPointer = mask.gameObject.AddComponent<PointerRelay>();
        }

        private void CreatePower(RectTransform rect)
        {
            _powerGlow = MythicalWars.Game.Glow.Create("PowerGlow", rect, _art["Board/glow_round"], 380, 51, 152, 152);
            _powerArt = Ui.Image("PowerArt", rect, null, 408, 79, 96, 96, true);
            Ui.Image("PowerFrame", rect, _art["Board/power_frame"], 389, 60, 134, 134);
            Ui.Image("PowerCost", rect, _art["Board/cost"], 434, 30, 45, 47);
            _powerCost = Ui.Text("PowerCostValue", rect, "", 28, 420, 30, 73, 46);
            PowerPointer = _powerArt.gameObject.AddComponent<PointerRelay>();
        }

        public Vector2 PowerAt => Rect.anchoredPosition + new Vector2(168, -5);

        public Vector2 WeaponAt => Rect.anchoredPosition + new Vector2(-164, 0);

        public void Show(SideSnapshot side, int time, Color? glow, Color? powerGlow)
        {
            var day = BattleEngine.IsBright(time);
            _portrait.sprite = HeroArt.Portrait(_art, side.Class, day);
            Punch(_health.rectTransform, _shown != null && _shown.Health != side.Health);
            _health.text = Mathf.Max(0, side.Health).ToString();
            _health.color = side.Health < BattleEngine.MaxHeroHealth ? Ui.Wounded : Color.white;
            Punch(_armorValue.rectTransform, _shown != null && _shown.Armor != side.Armor);
            _armor.enabled = side.Armor > 0;
            _armorValue.text = side.Armor > 0 ? side.Armor.ToString() : "";
            _powerArt.sprite = HeroArt.Power(_art, side.Class, day);
            _powerArt.color = side.PowerUsed ? new Color(.35f, .35f, .35f) : Color.white;
            _powerCost.text = side.PowerCost.ToString();
            // A hidden object does not hear that the pointer left it.
            if (_weapon.activeSelf && side.WeaponCardId == null)
                WeaponPointer.Hovered?.Invoke(false);
            _weapon.SetActive(side.WeaponCardId != null);
            if (side.WeaponCardId != null)
            {
                var face = _art.Face(side.WeaponCardId);
                _weaponArt.texture = face == null ? null : face.texture;
                _weaponArt.uvRect = new Rect(.17f, .56f, .66f, .42f);
                _weaponAttack.text = side.WeaponAttack.ToString();
                _weaponDurability.text = side.WeaponDurability.ToString();
                _weaponArt.color = side.HeroAttacked ? new Color(.5f, .5f, .5f) : Color.white;
                Punch(_weapon.transform, _shown != null && (_shown.WeaponCardId != side.WeaponCardId || _shown.WeaponDurability != side.WeaponDurability));
            }
            _shown = side;
            _glow.Set(glow);
            _powerGlow.Set(powerGlow);
        }

        private static void Punch(Transform target, bool changed)
        {
            if (!changed || GameSettings.ReducedMotion)
                return;
            Tween.StopAll(target);
            Tween.Scale(target, 1.35f, 1, .35f, Ease.OutCubic);
        }

        public void UsePower()
        {
            Punch(_powerArt.transform, true);
        }

        public void Hurt()
        {
            Flash(new Color(.7f, .1f, .06f), .45f);
            if (!GameSettings.ReducedMotion)
                Tween.ShakeLocalRotation(Body, new Vector3(0, 0, 6), .35f, 18);
        }

        public void Flash(Color color, float duration)
        {
            Tween.StopAll(_flash);
            _flash.color = new Color(color.r, color.g, color.b, .9f);
            Tween.Alpha(_flash, 0, duration);
        }

        public void Knock(Vector2 direction)
        {
            if (!GameSettings.ReducedMotion && direction != Vector2.zero)
                Tween.PunchLocalPosition(Body, direction * 18, .3f, 2);
        }

        public Tween Lunge(Vector2 offset, float duration, Ease ease)
        {
            return Tween.UIAnchoredPosition(Body, _home + offset, duration, ease);
        }

        public void Fall()
        {
            _glow.Set(null);
            Tween.Alpha(_group, .15f, 1, Ease.InQuad);
            if (GameSettings.ReducedMotion)
                return;
            Tween.ShakeLocalRotation(Body, new Vector3(0, 0, 14), 1, 16);
            Tween.Scale(Body, .8f, 1, Ease.InQuad);
        }

        public void Rest()
        {
            Tween.StopAll(Body);
            Body.anchoredPosition = _home;
            Body.localScale = Vector3.one;
            Body.localRotation = Quaternion.identity;
        }
    }
}

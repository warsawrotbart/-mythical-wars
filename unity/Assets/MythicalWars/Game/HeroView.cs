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
        private GameObject _armor;
        private Image _powerArt;
        private Image _powerBack;
        private GameObject _attackBadge;
        private TextMeshProUGUI _attackValue;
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
            _portrait = FramedArt("Portrait", rect, 213, 47, 148, out var pointer);
            Ui.Image("Frame", rect, _art["Board/hero_frame"], 182, 10, 211, 211);
            _flash = Ui.Light("Flash", rect, EffectSprites.Dot, Color.clear, 138, -34, 300, 300);
            Ui.Image("Heart", rect, _art["Board/health"], 176, 148, 88, 84);
            _health = Ui.Number("Health", rect, "", 46, 170, 158, 100, 66);
            var armor = Ui.Rect("Armor", rect, 314, 150, 70, 90);
            _armor = armor.gameObject;
            Ui.Image("Shield", armor, _art["Board/armor"], 0, 0, 70, 88);
            _armorValue = Ui.Number("ArmorValue", armor, "", 40, -10, 11, 90, 60);
            var attack = Ui.Rect("Hero attack", rect, 180, 39, 62, 60);
            _attackBadge = attack.gameObject;
            Ui.Image("Icon", attack, _art["Board/attack"], 0, 0, 62, 60);
            _attackValue = Ui.Number("Attack value", attack, "", 34, -9, 6, 80, 50);
            _attackBadge.SetActive(false);
            Pointer = pointer;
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
            Ui.Image("Attack", group, _art["Board/attack"], -16, 80, 62, 60);
            _weaponAttack = Ui.Number("AttackValue", group, "", 34, -25, 86, 80, 50);
            Ui.Image("Durability", group, _art["Board/durability"], 84, 78, 50, 64);
            _weaponDurability = Ui.Number("DurabilityValue", group, "", 34, 69, 86, 80, 50);
            WeaponPointer = mask.gameObject.AddComponent<PointerRelay>();
        }

        private void CreatePower(RectTransform rect)
        {
            _powerGlow = MythicalWars.Game.Glow.Create("PowerGlow", rect, _art["Board/glow_round"], 380, 51, 152, 152);
            _powerArt = FramedArt("PowerArt", rect, 409, 85, 94, out var pointer);
            _powerBack = Ui.Image("Used power back", _powerArt.transform.parent, _art["Board/card_back"], 0, -23.5f, 94, 141);
            _powerBack.enabled = false;
            Ui.Image("PowerFrame", rect, _art["Board/power_frame"], 389, 60, 134, 134);
            Ui.Image("PowerCost", rect, _art["Board/cost"], 427, 20, 58, 60);
            _powerCost = Ui.Number("PowerCostValue", rect, "", 38, 416, 22, 80, 56);
            PowerPointer = pointer;
        }

        private Image FramedArt(string name, Transform parent, float x, float y, float size, out PointerRelay pointer)
        {
            var aperture = Ui.Image(name + "Mask", parent, _art["Board/disc"], x, y, size, size, true);
            aperture.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            pointer = aperture.gameObject.AddComponent<PointerRelay>();
            return Ui.Image(name, aperture.transform, null, 0, 0, size, size);
        }

        public Vector2 PowerAt => Rect.anchoredPosition + new Vector2(168, -5);

        public Vector2 WeaponAt => Rect.anchoredPosition + new Vector2(-164, 0);

        public void Show(SideSnapshot side, int time, Color? glow, Color? powerGlow)
        {
            var day = BattleEngine.IsBright(time);
            _portrait.sprite = HeroArt.BattlePortrait(_art, side.HeroName, side.Class, day);
            _portrait.preserveAspect = false;
            var aperture = ((RectTransform)_portrait.transform.parent).rect.size;
            var portraitSize = _portrait.sprite != null ? _portrait.sprite.rect.size : aperture;
            var scale = Mathf.Max(aperture.x / portraitSize.x, aperture.y / portraitSize.y);
            _portrait.rectTransform.sizeDelta = portraitSize * scale;
            var inset = (aperture - _portrait.rectTransform.sizeDelta) * .5f;
            Ui.Place(_portrait.rectTransform, inset.x, inset.y);
            Punch(_health.rectTransform, _shown != null && _shown.Health != side.Health);
            _health.text = Mathf.Max(0, side.Health).ToString();
            _health.color = side.Health < BattleEngine.MaxHeroHealth ? Ui.Red : Color.white;
            _armor.SetActive(side.Armor > 0);
            Punch(_armorValue.rectTransform, _shown != null && _shown.Armor != side.Armor && side.Armor > 0);
            _armorValue.text = side.Armor > 0 ? side.Armor.ToString() : "";
            _powerArt.sprite = HeroArt.BattlePower(_art, side.PowerId, side.Class, day);
            _powerArt.preserveAspect = true;
            if (_shown == null)
                ShowPowerFace(side.PowerUsed);
            else if (_shown.PowerUsed != side.PowerUsed)
                FlipPower(side.PowerUsed);
            else if (!_powerBack.enabled)
                _powerArt.enabled = _powerArt.sprite != null;
            _attackBadge.SetActive(side.TemporaryHeroAttack > 0);
            _attackValue.text = side.TemporaryHeroAttack.ToString();
            Punch(_attackValue.rectTransform, _shown != null && side.TemporaryHeroAttack > _shown.TemporaryHeroAttack);
            _powerCost.text = side.PowerId == HeroPowerId.Unavailable ? "" : side.PowerCost.ToString();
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
            Tween.Scale(target, 1.5f, 1, .4f, Ease.OutCubic);
        }

        private void ShowPowerFace(bool used)
        {
            _powerBack.enabled = used;
            _powerArt.enabled = !used && _powerArt.sprite != null;
        }

        private void FlipPower(bool used)
        {
            var slot = _powerArt.transform.parent;
            Tween.StopAll(slot);
            slot.localScale = Vector3.one;
            if (GameSettings.ReducedMotion)
            {
                ShowPowerFace(used);
                return;
            }

            Tween.Custom(slot, 0f, 1f, .28f, (target, progress) =>
            {
                ShowPowerFace(progress >= .5f ? used : !used);
                var width = Mathf.Max(.025f, Mathf.Abs(Mathf.Cos(progress * Mathf.PI)));
                target.localScale = new Vector3(width, 1, 1);
            });
        }

        public void Hurt()
        {
            Flash(new Color(1, .16f, .08f), .45f);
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

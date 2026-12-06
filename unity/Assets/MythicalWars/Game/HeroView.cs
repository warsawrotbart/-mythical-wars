using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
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
        private Image _attackProtection;
        private readonly GameObject[] _trapMarkers = new GameObject[3];
        private readonly Image[] _ritualMarkers = new Image[3];
        private Glow _frozenGlow;
        private GameObject _armor;
        private Image _powerArt;
        private RawImage _powerBack;
        private Image _powerSurface;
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
        public System.Action<int, bool> TrapHovered { get; set; }
        public System.Action<int, bool> RitualHovered { get; set; }
        public string RitualId(int index) => _shown != null && index < _shown.PublicRituals.Count ? _shown.PublicRituals[index] : null;
        public string OwnTrapId(int index) => _shown != null && index < _shown.OwnTraps.Count ? _shown.OwnTraps[index] : null;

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
            var portraitMask = FrameMask("Portrait", rect, "hero", 195, 10, 186, 211, out var pointer);
            _portrait = Ui.Image("Portrait", portraitMask, null, 23, 38, 140, 157);
            var frame = Ui.Image("Frame", rect, _art["Board/hud_hero_frame"], 195, 10, 186, 211);
            _frozenGlow = MythicalWars.Game.Glow.Around("Frozen hero", frame.rectTransform, _art["Board/water_freeze_hero_active"]);
            _flash = Ui.Light("Flash", rect, EffectSprites.Dot, Color.clear, 138, -34, 300, 300);
            Ui.Image("Heart", rect, _art["Board/health"], 176, 148, 88, 84);
            _health = Ui.Number("Health", rect, "", 46, 170, 158, 100, 66);
            var armor = Ui.Rect("Armor", rect, 314, 150, 70, 90);
            _armor = armor.gameObject;
            Ui.Image("Shield", armor, _art["Board/armor"], 0, 0, 70, 88);
            _armorValue = Ui.Number("ArmorValue", armor, "", 40, -10, 11, 90, 60);
            var attack = Ui.Rect("Hero attack", rect, 180, 39, 62, 60);
            _attackBadge = attack.gameObject;
            Ui.Image("Icon", attack, _art["Board/attack"], -4, -4, 70, 68);
            _attackValue = Ui.Number("Attack value", attack, "", 34, -9, 6, 80, 50);
            _attackBadge.SetActive(false);
            _attackProtection = Ui.Image("Protected from attacks", rect, _art["Board/armor"], 313, 47, 42, 48);
            _attackProtection.color = new Color(.45f, .85f, 1f);
            _attackProtection.enabled = false;
            for (var index = 0; index < _trapMarkers.Length; index++)
            {
                var marker = Ui.Rect("Hidden trap", rect, 270 + (index == 0 ? 0 : index == 1 ? -38 : 38), 9 + (index == 0 ? 0 : 7), 34, 34);
                Ui.Image("Plate", marker, _art["Board/cost"], 0, 0, 34, 34, Owner == 0);
                if (Owner == 0)
                {
                    var slot = index;
                    marker.gameObject.AddComponent<PointerRelay>().Hovered = over => TrapHovered?.Invoke(slot, over);
                }
                Ui.Image("Rim", marker, EffectSprites.PortraitRim, 0, 0, 34, 34).color = Ui.Gold;
                Ui.Text("Question mark", marker, "?", 24, 0, 0, 34, 34, Ui.Gold);
                marker.gameObject.SetActive(false);
                _trapMarkers[index] = marker.gameObject;
            }
            for (var index = 0; index < _ritualMarkers.Length; index++)
            {
                var slot = index;
                var marker = Ui.Rect("Public ritual", rect, 270 + (index == 0 ? 0 : index == 1 ? -37 : 37), 49, 34, 34);
                var plate = Ui.Image("Plate", marker, EffectSprites.Disc, 0, 0, 34, 34, true);
                plate.gameObject.AddComponent<PointerRelay>().Hovered = over => RitualHovered?.Invoke(slot, over);
                Ui.Image("Rim", marker, EffectSprites.PortraitRim, 0, 0, 34, 34).color = Ui.Gold;
                Ui.Text("Exclamation mark", marker, "!", 24, 0, 0, 34, 34, Ui.Gold);
                marker.gameObject.SetActive(false);
                _ritualMarkers[index] = plate;
            }
            Pointer = pointer;
        }

        private void CreateWeapon(RectTransform rect)
        {
            var group = Ui.Rect("Weapon", rect, 62, 60, 125, 125);
            _weapon = group.gameObject;
            var mask = FrameMask("Weapon", group, "weapon", 0, 0, 125, 130, out var pointer);
            _weaponArt = Ui.Rect("Art", mask, 16, 19, 93, 93).gameObject.AddComponent<RawImage>();
            _weaponArt.raycastTarget = false;
            Ui.Image("Frame", group, _art["Board/hud_weapon_frame"], 0, 0, 125, 130);
            Ui.Image("Attack", group, _art["Board/attack"], -20, 76, 70, 68);
            _weaponAttack = Ui.Number("AttackValue", group, "", 34, -25, 86, 80, 50);
            Ui.Image("Durability", group, _art["Board/durability"], 84, 78, 50, 64);
            _weaponDurability = Ui.Number("DurabilityValue", group, "", 34, 69, 86, 80, 50);
            WeaponPointer = pointer;
        }

        private void CreatePower(RectTransform rect)
        {
            _powerGlow = MythicalWars.Game.Glow.Create("PowerGlow", rect, _art["Board/glow_round"], 380, 51, 152, 152);
            var powerMask = FrameMask("Power", rect, "power", 389, 60, 127, 134, out var pointer);
            _powerArt = Ui.Image("PowerArt", powerMask, null, 19, 24, 90, 86);
            var surface = _powerSurface = Ui.Image("Power background", powerMask, null, 0, 0, 127, 134);
            surface.color = new Color(.49f, .29f, .10f);
            surface.transform.SetAsFirstSibling();
            _powerArt.preserveAspect = true;
            _powerBack = Ui.Rect("Used power back", powerMask, 19, 24, 90, 86).gameObject.AddComponent<RawImage>();
            _powerBack.texture = _art["Board/hero_power_cover"].texture;
            _powerBack.uvRect = new Rect(.151f, .153f, .698f, .676f);
            _powerBack.raycastTarget = false;
            _powerBack.enabled = false;
            Ui.Image("PowerFrame", rect, _art["Board/hud_power_frame"], 389, 60, 127, 134);
            Ui.Image("PowerCost", rect, _art["Board/cost"], 427, 20, 58, 60);
            _powerCost = Ui.Number("PowerCostValue", rect, "", 38, 416, 22, 80, 56);
            PowerPointer = pointer;
        }

        private RectTransform FrameMask(string name, Transform parent, string key, float x, float y, float width, float height, out PointerRelay pointer)
        {
            var aperture = Ui.Image(name + " mask", parent, _art["Board/hud_" + key + "_mask"], x, y, width, height, true);
            aperture.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            pointer = aperture.gameObject.AddComponent<PointerRelay>();
            return aperture.rectTransform;
        }

        public Vector2 TrapAt(int index) => Rect.anchoredPosition + _trapMarkers[Mathf.Clamp(index, 0, 2)].GetComponent<RectTransform>().anchoredPosition - new Vector2(288, -122.5f);

        public Vector2 RitualAt(int index) => Rect.anchoredPosition +
            ((RectTransform)_ritualMarkers[index].transform.parent).anchoredPosition - new Vector2(288, -122.5f);

        public Vector2 PowerAt => Rect.anchoredPosition + new Vector2(164.5f, -4.5f);

        public Vector2 WeaponAt => Rect.anchoredPosition + new Vector2(-164, 0);

        public void Show(SideSnapshot side, int time, Color? glow, Color? powerGlow)
        {
            var day = BattleEngine.IsBright(time);
            for (var index = 0; index < _trapMarkers.Length; index++)
                _trapMarkers[index].SetActive(index < side.TrapCount);
            for (var index = 0; index < _ritualMarkers.Length; index++)
            {
                var visible = index < side.PublicRituals.Count;
                var marker = _ritualMarkers[index];
                marker.transform.parent.gameObject.SetActive(visible);
                if (visible)
                    marker.color = _art.Card(side.PublicRituals[index])?.School == SpellSchool.Order
                        ? new Color(.43f, .30f, .12f) : new Color(.12f, .34f, .28f);
            }
            _attackProtection.enabled = side.HeroProtectedFromAttacks;
            _frozenGlow.Set(side.HeroFrozen ? Color.white : (Color?)null);
            _portrait.sprite = HeroArt.BattlePortrait(_art, side.HeroName, side.Class, day);
            _portrait.preserveAspect = false;
            var aperture = new Vector2(140, 157);
            var portraitSize = _portrait.sprite != null ? _portrait.sprite.rect.size : aperture;
            var scale = Mathf.Max(aperture.x / portraitSize.x, aperture.y / portraitSize.y);
            _portrait.rectTransform.sizeDelta = portraitSize * scale;
            var inset = (aperture - _portrait.rectTransform.sizeDelta) * .5f;
            Ui.Place(_portrait.rectTransform, 23 + inset.x, 38 + inset.y);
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
            _powerSurface.color = side.PowerId == HeroPowerId.DragonEgg ? new Color(.06f, .21f, .30f) : new Color(.49f, .29f, .10f);
            _powerCost.text = side.PowerId == HeroPowerId.Unavailable ? "" : side.PowerCost.ToString();
            // A hidden object does not hear that the pointer left it.
            if (_weapon.activeSelf && side.WeaponCardId == null)
                WeaponPointer.Hovered?.Invoke(false);
            _weapon.SetActive(side.WeaponCardId != null);
            if (side.WeaponCardId != null)
            {
                var illustration = _art.Find("Illustrations/" + side.WeaponCardId);
                var face = illustration ?? _art.Face(side.WeaponCardId);
                _weaponArt.texture = face == null ? null : face.texture;
                _weaponArt.enabled = face != null;
                if (illustration != null)
                {
                    var ratio = (float)illustration.texture.width / illustration.texture.height;
                    var width = Mathf.Min(1, 1 / ratio);
                    var height = Mathf.Min(1, ratio);
                    _weaponArt.uvRect = new Rect((1 - width) / 2, (1 - height) / 2, width, height);
                }
                else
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

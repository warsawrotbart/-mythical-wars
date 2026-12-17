using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // Compact battle HUD shared by both hero seats.
    internal sealed class HeroView : MonoBehaviour
    {
        private readonly System.Collections.Generic.Dictionary<Transform, Vector3> _badgeScales =
            new System.Collections.Generic.Dictionary<Transform, Vector3>();

        private const float BodyWidth = 576, BodyHeight = 245;
        private const float WeaponX = 71, WeaponY = 45, WeaponWidth = 125, WeaponHeight = 130;
        private const float PowerX = 382, PowerY = 43, PowerWidth = 127, PowerHeight = 134;
        private const float StatSize = 56, RightStatX = 324, HealthY = 176, ArmorY = 111;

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
        private RectTransform _heroFrame;
        private Glow _frozenGlow;
        private GameObject _armor;
        private Image _powerArt;
        private Vector3 _powerArtBaseline = Vector3.one;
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
            var rect = Ui.Rect("Hero " + owner, parent, x, y, BodyWidth, BodyHeight);
            var view = rect.gameObject.AddComponent<HeroView>();
            view.Rect = rect;
            view._art = art;
            view.Owner = owner;
            view.Body = Ui.Rect("Body", rect, 0, 0, BodyWidth, BodyHeight);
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
            _heroFrame = frame.rectTransform;
            _frozenGlow = MythicalWars.Game.Glow.Around("Frozen hero", _heroFrame, _art["Board/water_freeze_hero_active"]);
            _flash = Ui.Light("Flash", rect, EffectSprites.Dot, Color.clear, 138, -34, 300, 300);
            var health = Ui.Rect("Health badge", rect, RightStatX, HealthY, StatSize, StatSize);
            Ui.Image("Heart", health, _art["Board/health"], 0, 0, StatSize, StatSize).preserveAspect = true;
            _health = BadgeNumber("Health", health, 34);
            var armor = Ui.Rect("Armor", rect, RightStatX, ArmorY, StatSize, StatSize);
            _armor = armor.gameObject;
            Ui.Image("Shield", armor, _art["Board/armor"], 0, 0, StatSize, StatSize).preserveAspect = true;
            _armorValue = BadgeNumber("ArmorValue", armor, 33);
            var attack = Ui.Rect("Hero attack", rect, 195, HealthY, StatSize, StatSize);
            _attackBadge = attack.gameObject;
            Ui.Image("Icon", attack, _art["Board/attack"], 0, 0, StatSize, StatSize).preserveAspect = true;
            _attackValue = BadgeNumber("Attack value", attack, 33);
            _attackBadge.SetActive(false);
            _attackProtection = Ui.Image("Protected from attacks", rect, _art["Board/armor"], 344, 56, 32, 38);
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
                var marker = Ui.Rect("Public ritual", rect, 0, 0, 34, 34);
                var rim = Ui.Image("Rim", marker, EffectSprites.Disc, 0, 0, 34, 34, true);
                rim.gameObject.AddComponent<PointerRelay>().Hovered = over => RitualHovered?.Invoke(slot, over);
                Ui.Image("Plate", marker, EffectSprites.Disc, 3, 3, 28, 28).color = new Color32(23, 24, 28, 255);
                Ui.Text("Exclamation mark", marker, "!", 26, 0, 0, 34, 34, new Color32(252, 245, 220, 255));
                marker.gameObject.SetActive(false);
                _ritualMarkers[index] = rim;
            }
            Pointer = pointer;
        }

        private static TextMeshProUGUI BadgeNumber(string name, RectTransform parent, float size)
        {
            var number = Ui.BattleNumber(name, parent, "", size, 1, 3, StatSize - 2, StatSize - 6);
            number.enableAutoSizing = true;
            number.fontSizeMin = 14;
            number.fontSizeMax = size;
            number.overflowMode = TextOverflowModes.Truncate;
            return number;
        }

        private void CreateWeapon(RectTransform rect)
        {
            var group = Ui.Rect("Weapon", rect, WeaponX, WeaponY, WeaponWidth, WeaponHeight);
            _weapon = group.gameObject;
            var mask = FrameMask("Weapon", group, "weapon", 0, 0, WeaponWidth, WeaponHeight, out var pointer);
            _weaponArt = Ui.Rect("Art", mask, 16, 19, 93, 93).gameObject.AddComponent<RawImage>();
            _weaponArt.raycastTarget = false;
            Ui.Image("Frame", group, _art["Board/hud_weapon_frame"], 0, 0, WeaponWidth, WeaponHeight);
            Ui.Image("Attack", group, _art["Board/attack"], -20, 76, 70, 68);
            _weaponAttack = Ui.BattleNumber("AttackValue", group, "", 34, -25, 86, 80, 50);
            Ui.Image("Durability", group, _art["Board/durability"], 75, 65, 50, 64);
            _weaponDurability = Ui.BattleNumber("DurabilityValue", group, "", 34, 60, 73, 80, 50);
            WeaponPointer = pointer;
        }

        private void CreatePower(RectTransform rect)
        {
            _powerGlow = MythicalWars.Game.Glow.Create("PowerGlow", rect, _art["Board/glow_round"], PowerX - 9, PowerY - 9, 152, 152);
            var powerMask = FrameMask("Power", rect, "power", PowerX, PowerY, PowerWidth, PowerHeight, out var pointer);
            _powerArt = Ui.Image("PowerArt", powerMask, null, 19, 24, 90, 86);
            var surface = _powerSurface = Ui.Image("Power background", powerMask, null, 0, 0, PowerWidth, PowerHeight);
            surface.color = new Color(.49f, .29f, .10f);
            surface.transform.SetAsFirstSibling();
            _powerArt.preserveAspect = true;
            _powerBack = Ui.Rect("Used power back", powerMask, 19, 24, 90, 86).gameObject.AddComponent<RawImage>();
            _powerBack.texture = _art["Board/hero_power_cover"].texture;
            _powerBack.uvRect = new Rect(.151f, .153f, .698f, .676f);
            _powerBack.raycastTarget = false;
            _powerBack.enabled = false;
            Ui.Image("PowerFrame", rect, _art["Board/hud_power_frame"], PowerX, PowerY, PowerWidth, PowerHeight);
            Ui.Image("PowerCost", rect, _art["Board/cost"], PowerX + (PowerWidth - 58) / 2, PowerY - 39, 58, 60);
            _powerCost = Ui.BattleNumber("PowerCostValue", rect, "", 38, PowerX + (PowerWidth - 80) / 2, PowerY - 37, 80, 56);
            PowerPointer = pointer;
        }

        private RectTransform FrameMask(string name, Transform parent, string key, float x, float y, float width, float height, out PointerRelay pointer)
        {
            var aperture = Ui.Image(name + " mask", parent, _art["Board/hud_" + key + "_mask"], x, y, width, height, true);
            aperture.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            pointer = aperture.gameObject.AddComponent<PointerRelay>();
            return aperture.rectTransform;
        }

        public Vector2 TrapAt(int index) => WidgetCenter(_trapMarkers[Mathf.Clamp(index, 0, 2)].transform);

        internal static Color RitualClassColor(CardClass? cardClass) => cardClass switch
        {
            CardClass.Warrior => new Color32(143, 69, 54, 255),
            CardClass.Warlock => new Color32(99, 65, 136, 255),
            CardClass.Necromancer => new Color32(74, 106, 93, 255),
            CardClass.ForestKeeper => new Color32(102, 127, 79, 255),
            CardClass.Sorcerer => new Color32(55, 99, 160, 255),
            CardClass.Rogue => Fx.RogueClassColor,
            _ => new Color32(105, 104, 100, 255)
        };

        internal static Color RitualRimColor(CardClass? cardClass) => Color.Lerp(RitualClassColor(cardClass), Color.white, .34f);

        private Vector2 RitualRimPosition(int index, bool centerTaken)
        {
            // The first trap already occupies the gold diamond when present. Keep the trap in
            // place, and route the public markers along the outer arc so both remain visible.
            var design = (centerTaken ? index + 1 : index) switch
            {
                0 => new Vector2(93, 16),
                1 => new Vector2(26, 45),
                2 => new Vector2(160, 45),
                _ => new Vector2(5, 85)
            };
            var frame = _heroFrame.rect;
            var point = _heroFrame.TransformPoint(new Vector3(
                frame.xMin + frame.width * design.x / 186,
                frame.yMax - frame.height * design.y / 211));
            var parent = (RectTransform)_heroFrame.parent;
            var local = parent.InverseTransformPoint(point);
            return new Vector2(local.x - parent.rect.xMin, local.y - parent.rect.yMax);
        }

        public Vector2 RitualAt(int index) => WidgetCenter(_ritualMarkers[index].transform.parent);

        public Vector2 PowerAt => WidgetCenter(PowerPointer.transform);

        public Vector2 WeaponAt => WidgetCenter(WeaponPointer.transform);

        private Vector2 WidgetCenter(Transform widget) =>
            Rect.anchoredPosition + (Vector2)Rect.parent.InverseTransformVector(widget.position - Rect.position);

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
                {
                    ((RectTransform)marker.transform.parent).anchoredPosition = RitualRimPosition(index, side.TrapCount > 0);
                    marker.color = RitualRimColor(_art.Card(side.PublicRituals[index])?.Class);
                }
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
            _health.color = side.HeroImmune ? Color.cyan : side.Health < BattleEngine.MaxHeroHealth ? Ui.Red : Color.white;
            _armor.SetActive(side.Armor > 0);
            Punch(_armorValue.rectTransform, _shown != null && _shown.Armor != side.Armor && side.Armor > 0);
            _armorValue.text = side.Armor > 0 ? side.Armor.ToString() : "";
            _powerArt.sprite = HeroArt.BattlePower(_art, side.PowerId, side.Class, day);
            _powerArt.preserveAspect = true;
            if (_shown == null)
            {
                _powerArtBaseline = _powerArt.transform.parent.localScale;
                ShowPowerFace(side.PowerUsed);
            }
            else if (_shown.PowerUsed != side.PowerUsed)
                FlipPower(side.PowerUsed);
            else if (!_powerBack.enabled)
                _powerArt.enabled = _powerArt.sprite != null;
            var bonus = side.TemporaryHeroAttack + side.PermanentHeroAttack;
            _attackBadge.SetActive(bonus > 0);
            _attackValue.text = bonus.ToString();
            Punch(_attackValue.rectTransform, _shown != null && bonus > _shown.TemporaryHeroAttack + _shown.PermanentHeroAttack);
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
                // Don't expand the weapon frame into the portrait during the stat animation.
                Punch(_weaponDurability.rectTransform, _shown != null
                    && (_shown.WeaponCardId != side.WeaponCardId || _shown.WeaponDurability != side.WeaponDurability));
            }
            _shown = side;
            _glow.Set(glow);
            _powerGlow.Set(powerGlow);
        }

        private void Punch(Transform target, bool changed)
        {
            if (!_badgeScales.TryGetValue(target, out var authoredScale))
                _badgeScales.Add(target, authoredScale = target.localScale);
            if (!changed || GameSettings.ReducedMotion)
                return;
            Tween.StopAll(target);
            Tween.Custom(target, 1.1f, 1, .4f, (item, value) => item.localScale = authoredScale * value, Ease.OutCubic);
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
            slot.localScale = _powerArtBaseline;
            if (GameSettings.ReducedMotion)
            {
                ShowPowerFace(used);
                return;
            }

            Tween.Custom(slot, 0f, 1f, .28f, (target, progress) =>
            {
                ShowPowerFace(progress >= .5f ? used : !used);
                var width = Mathf.Max(.025f, Mathf.Abs(Mathf.Cos(progress * Mathf.PI)));
                target.localScale = new Vector3(_powerArtBaseline.x * width, _powerArtBaseline.y, _powerArtBaseline.z);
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
            var scale = Rect.localScale;
            var stageOffset = new Vector2(offset.x / Mathf.Max(.001f, scale.x), offset.y / Mathf.Max(.001f, scale.y));
            return Tween.UIAnchoredPosition(Body, _home + stageOffset, duration, ease);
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

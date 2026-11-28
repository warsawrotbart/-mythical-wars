using MythicalWars.Engine.Battle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // Hero, weapon and hero power; the layout of battlefield-v02/hero/layout.json at 0.48.
    internal sealed class HeroView : MonoBehaviour
    {
        private BattleArt _art;
        private Image _glow;
        private Image _powerGlow;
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
        public int ShownLife { get; private set; }
        public RectTransform Rect { get; private set; }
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
            view.CreateHero(rect);
            view.CreateWeapon(rect);
            view.CreatePower(rect);
            return view;
        }

        private void CreateHero(RectTransform rect)
        {
            _glow = Ui.Image("Glow", rect, _art["Board/glow_round"], 172, 0, 232, 232);
            _portrait = Ui.Image("Portrait", rect, null, 211, 38, 154, 154, true);
            Ui.Image("Frame", rect, _art["Board/hero_frame"], 182, 10, 211, 211);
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
            _powerGlow = Ui.Image("PowerGlow", rect, _art["Board/glow_round"], 380, 51, 152, 152);
            _powerArt = Ui.Image("PowerArt", rect, null, 408, 79, 96, 96, true);
            Ui.Image("PowerFrame", rect, _art["Board/power_frame"], 389, 60, 134, 134);
            Ui.Image("PowerCost", rect, _art["Board/cost"], 434, 30, 45, 47);
            _powerCost = Ui.Text("PowerCostValue", rect, "", 28, 420, 30, 73, 46);
            PowerPointer = _powerArt.gameObject.AddComponent<PointerRelay>();
        }

        public void Show(BattleEngine engine, Color? glow, Color? powerGlow)
        {
            var player = engine.State.Players[Owner];
            var day = BattleEngine.IsBright(engine.State.Time);
            var power = engine.HeroPower(Owner);
            ShownLife = player.Health + player.Armor;
            _portrait.sprite = HeroArt.Portrait(_art, player.Class, day);
            _health.text = player.Health.ToString();
            _health.color = player.Health < BattleEngine.MaxHeroHealth ? Ui.Wounded : Color.white;
            _armor.enabled = player.Armor > 0;
            _armorValue.text = player.Armor > 0 ? player.Armor.ToString() : "";
            _powerArt.sprite = HeroArt.Power(_art, player.Class, day);
            _powerArt.color = power.Used ? new Color(.35f, .35f, .35f) : Color.white;
            _powerCost.text = power.Cost.ToString();
            _weapon.SetActive(player.Weapon != null);
            if (player.Weapon != null)
            {
                var face = _art.Face(player.Weapon.CardId);
                _weaponArt.texture = face == null ? null : face.texture;
                _weaponArt.uvRect = new Rect(.17f, .56f, .66f, .42f);
                _weaponAttack.text = player.Weapon.Attack.ToString();
                _weaponDurability.text = player.Weapon.Durability.ToString();
                _weaponArt.color = player.HeroAttacked ? new Color(.5f, .5f, .5f) : Color.white;
            }
            Glow(glow);
            _powerGlow.enabled = powerGlow != null;
            if (powerGlow != null)
                _powerGlow.color = powerGlow.Value;
        }

        public void Glow(Color? color)
        {
            _glow.enabled = color != null;
            if (color != null)
                _glow.color = color.Value;
        }
    }
}

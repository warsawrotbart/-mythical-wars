using System;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // Layout coordinates are in pixels of the 1024 × 1536 frame.
    internal sealed class LayeredCardFace
    {
        private const float BannerIconSize = 102;
        private const float EffectTop = 1060;
        private const float EffectHeight = 306;
        private const float RarityCenterX = 512;
        private const float RarityCenterY = 1020;
        private const float RarityIconSize = 70;
        private const float RarityIconOffset = 91;
        private const float RarityIconStep = 81;
        private const float BannerIconsTop = 258;
        private const float BannerIconsBottom = 809;
        private readonly BattleArt _art;
        private readonly float _scale;
        private readonly RectTransform _root;
        private readonly RawImage _portrait;
        private readonly CardFrameImage _frame;
        private readonly Image _ribbon;
        private readonly Image _banner;
        private readonly Image _attackBadge;
        private readonly Image _healthBadge;
        private readonly Image _mana;
        private readonly Image _dragon;
        private readonly Image _rarity;
        private readonly Image[] _icons = new Image[5];
        private readonly TextMeshProUGUI _title;
        private readonly TextMeshProUGUI _effect;
        private string _printedEffect;
        private string _printedCardId;
        private readonly TextMeshProUGUI _cost;
        private readonly TextMeshProUGUI _attack;
        private readonly TextMeshProUGUI _health;

        private Material _frameBurn;
        private Material _dragonBurn;
        private Material _embroideryBurn;
        private int? _baseCost;
        private bool _costsCorpses;
        private int _additionalCorpseCost;
        private readonly TextMeshProUGUI _additionalCorpseNumber;
        private readonly Image _corpseCostPlate;
        private readonly Image _corpseCostIcon;
        internal static readonly Color32 CorpseCostTint = new Color32(180, 161, 133, 255);
        private int _iconCount;

        public LayeredCardFace(Transform parent, BattleArt art, float width)
        {
            _art = art;
            _scale = width / 1024;
            _root = Ui.Rect("Layered face", parent, 0, 0, width, 1536 * _scale);
            _root.SetSiblingIndex(1);
            _portrait = Ui.Rect("Illustration", _root, 147 * _scale, 137 * _scale, 722 * _scale, 916 * _scale)
                .gameObject.AddComponent<RawImage>();
            _portrait.raycastTarget = false;

            _frame = Ui.Rect("frame", _root, 0, 0, 1024 * _scale, 1536 * _scale)
                .gameObject.AddComponent<CardFrameImage>();
            Layer("parchment", 111, 953, 804, 478);
            _banner = Layer("banner", 61, 158, 136, 718);
            _ribbon = Layer("ribbon", 36, 893, 952, 152);
            _mana = Layer("mana-silver", 20, 24, 218, 234);
            _dragon = Layer("dragon", 102, 3, 204, 254);
            _dragon.material = Fx.SilverDragon;
            _rarity = Layer(null, 466, 972, 92, 96);
            for (var index = 0; index < _icons.Length; index++)
            {
                _icons[index] = Layer(null, 82, 0, BannerIconSize, BannerIconSize);
                _icons[index].material = Fx.Embroidery;
            }
            _attackBadge = Layer("attack", -16, 1253, 281, 286);
            _healthBadge = Layer("health", 790, 1301, 218, 211);
            _healthBadge.preserveAspect = true;

            _title = Ui.CardTitle(_root, _scale);
            _title.characterSpacing = 1;
            _title.fontSizeMin = 8 * _scale;
            _title.richText = false;
            _title.overflowMode = TextOverflowModes.Overflow;
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.OnPreRenderText += CurveTitle;
            var ink = new Color(.095f, .058f, .033f);
            _effect = Label("Effect", 145, EffectTop, 734, EffectHeight, 68, ink);
            _corpseCostPlate = Ui.Image("Corpse cost plate", _root, EffectSprites.Disc,
                25 * _scale, 62 * _scale, 190 * _scale, 146 * _scale);
            _corpseCostPlate.color = new Color32(52, 48, 42, 244);
            _corpseCostIcon = Ui.Image("Corpse cost icon", _root, _art["Board/deathrattle"],
                44 * _scale, 104 * _scale, 68 * _scale, 68 * _scale);
            _corpseCostIcon.preserveAspect = true;
            _corpseCostIcon.color = CorpseCostTint;
            _effect.richText = true;
            _effect.lineSpacing = 0;
            _effect.lineSpacingAdjustment = -14;
            _cost = Number("Cost", 77, 87, 104, 108, 110);
            _additionalCorpseNumber = Number("Additional corpse cost", 302, 87, 104, 108, 110);
            _additionalCorpseNumber.color = CorpseCostTint;
            const float combatNumberY = 1350;
            _attack = Number("Attack", 62, combatNumberY, 120, 114, 116);
            _health = Number("Health", 839, combatNumberY, 120, 114, 113);
            var statScale = Vector3.one * 1.08f;
            _cost.rectTransform.localScale = _mana.rectTransform.localScale = statScale;
            _attack.rectTransform.localScale = _attackBadge.rectTransform.localScale = statScale;
            _health.rectTransform.localScale = _healthBadge.rectTransform.localScale = statScale;
        }

        public void SetVisible(bool visible) => _root.gameObject.SetActive(visible);

        public void SetCard(string id, CardDefinition card, Sprite artSource)
        {
            var type = card?.Type ?? CardType.Spell;
            var imported = _art.CardIllustration(id);
            var illustration = imported ?? Sprite("art-" + id);
            var portrait = illustration ?? artSource;
            _portrait.texture = portrait != null ? portrait.texture : null;
            _portrait.enabled = portrait != null;
            // Sample only the illustration, within the rim and below the corner cost badge.
            _portrait.uvRect = illustration != null ? new Rect(.106f, 0, .788f, 1) : type switch
            {
                CardType.Creature => new Rect(.084f, .103f, .832f, .844f),
                CardType.Weapon => new Rect(.22f, .538f, .56f, .378f),
                _ => new Rect(.225f, .549f, .65f, .384f)
            };

            var cardClass = card?.Class ?? CardClass.Neutral;
            var forestCard = cardClass == CardClass.ForestKeeper;
            var sorcererCard = cardClass == CardClass.Sorcerer;
            var rogueCard = cardClass == CardClass.Rogue;
            var palette = forestCard || sorcererCard || rogueCard ? "neutral" : Key(cardClass);
            _ribbon.color = rogueCard ? Fx.RogueClassColor : forestCard ? new Color(.55f, .68f, .50f) : sorcererCard ? new Color(.22f, .44f, .72f) : Color.white;
            _ribbon.sprite = Sprite("ribbon-" + palette) ?? Sprite("ribbon");
            _ribbon.enabled = _ribbon.sprite != null;
            // A sprite-less Image draws an opaque quad over the portrait.
            _frame.sprite = Sprite("frame-" + palette) ?? Sprite("frame");
            _frame.enabled = _frame.sprite != null;
            _frame.material = Fx.CardFrame(Sprite("frame").texture, cardClass);
            switch (type)
            {
                case CardType.Spell:
                    PlaceArtFrame(new Rect(92, 119, 840, 756), 92);
                    break;
                case CardType.Weapon:
                    PlaceArtFrame(new Rect(108, 98, 808, 808), 404);
                    break;
                default:
                    _frame.SetOpening(default);
                    Place(_portrait.rectTransform, 147, 137, 722, 916);
                    break;
            }

            if (imported != null)
            {
                var opening = _portrait.rectTransform.sizeDelta;
                var ratio = (opening.x * imported.texture.height) / (opening.y * imported.texture.width);
                var width = Mathf.Min(1, ratio);
                var height = Mathf.Min(1, 1 / ratio);
                // Keep the full-height figure visible in the guard's oval.
                _portrait.uvRect = id == "TKN-020"
                    ? new Rect((1 - ratio) / 2, 0, ratio, 1)
                    // The medic's hairline is close to the source's top edge. Pad with the clamped sky edge.
                    : id == "NEU-048"
                        ? new Rect((1 - width) / 2, 1 - height + .10f, width, height)
                        : new Rect((1 - width) / 2, (1 - height) / 2, width, height);
            }

            if (!CardLocalization.TryReadFace(id, out var text))
                text = (card?.Name ?? id, card?.Ability ?? "", "");
            _title.text = text.Title;
            _effect.fontSizeMax = CardView.EffectFontSize(id) * _scale;
            _printedEffect = text.Effect;
            _printedCardId = id;

            _baseCost = card == null ? 0 : card.CostValue;
            _costsCorpses = card?.CostType == CostType.Corpses;
            _additionalCorpseCost = card?.AdditionalCorpseCost ?? 0;
            var corpseShift = _additionalCorpseCost > 0 ? 197 : 0;
            Ui.Place(_corpseCostPlate.rectTransform, (25 + corpseShift) * _scale, 62 * _scale);
            Ui.Place(_corpseCostIcon.rectTransform, (44 + corpseShift) * _scale, 104 * _scale);
            Ui.Place(_cost.rectTransform, (_costsCorpses ? 105 : 77) * _scale, 87 * _scale);
            var legendary = card?.Rarity == CardRarity.Legendary;
            _mana.sprite = Sprite(legendary ? "mana-gold" : "mana-silver");
            _dragon.enabled = legendary && !_costsCorpses;
            _rarity.sprite = card?.Rarity != null ? Sprite("rarity-" + Key(card.Rarity.Value)) : null;
            _rarity.enabled = _rarity.sprite != null;
            _attackBadge.enabled = card?.Attack != null;
            _attack.text = card?.Attack?.ToString() ?? "";
            var defense = type == CardType.Weapon ? card.Durability : card?.Health;
            _healthBadge.sprite = type == CardType.Weapon ? _art["Board/durability"] : Sprite("health");
            _healthBadge.enabled = defense.HasValue;
            _health.text = defense?.ToString() ?? "";

            _iconCount = 0;
            var creature = type == CardType.Creature;
            var druzhina = card?.Subtype is CardSubtype.Druzhina or CardSubtype.Druzhynnik;
            if (!creature && druzhina)
                AddIcon("subtype-druzhina");
            var race = card?.CreatureType switch
            {
                CreatureType.Human => "human",
                CreatureType.Spirit => "spirit",
                CreatureType.Undead or CreatureType.Myartsvyak => "undead",
                CreatureType.Beast => "beast",
                CreatureType.Dragon => "dragon",
                CreatureType.Nechysts or CreatureType.Nyachystsik => "demon",
                _ => null
            };
            if (race != null)
                AddIcon("type-" + race);
            if (creature && card.Class.HasValue && card.Class != CardClass.Neutral)
                AddIcon("class-" + Key(card.Class.Value));
            var leftIconCount = _iconCount;
            if (card?.TimeAffinity is TimeAffinity.Day or TimeAffinity.DayAndNight)
                AddIcon("time-day");
            if (card?.TimeAffinity is TimeAffinity.Night or TimeAffinity.DayAndNight)
                AddIcon("time-night");
            if (creature && druzhina)
                AddIcon("subtype-druzhina");
            LayoutIcons(creature, leftIconCount);
        }

        private void ShowEffect(CardSnapshot card) =>
            CardLocalization.SetFaceEffect(_effect, CardLocalization.ApplySpellDamage(
                _printedEffect, _printedCardId, card?.SpellDamageBonus ?? 0));

        public void ShowCost(CardSnapshot card)
        {
            ShowEffect(card);
            var value = card?.Cost ?? _baseCost;
            _cost.enabled = value.HasValue;
            _mana.enabled = !_costsCorpses && value.HasValue;
            _additionalCorpseNumber.enabled = _additionalCorpseCost > 0;
            _additionalCorpseNumber.text = _additionalCorpseCost > 0 ? _additionalCorpseCost.ToString() : "";
            _corpseCostPlate.enabled = _corpseCostIcon.enabled =
                (_costsCorpses && value.HasValue) || _additionalCorpseCost > 0;
            _cost.text = value?.ToString() ?? "";
            _cost.color = card == null || card.Cost == card.BaseCost
                ? (_costsCorpses ? (Color)CorpseCostTint : Color.white)
                : card.Cost < card.BaseCost ? Ui.Green : Ui.Red;
        }

        public void Burn(Material material)
        {
            _frameBurn = Fx.BurningFinish(_frame.material, material);
            if (_dragon.enabled)
                _dragonBurn = Fx.BurningFinish(_dragon.material, material);
            if (_banner.enabled)
                _embroideryBurn = Fx.BurningFinish(Fx.Embroidery, material);
            foreach (var graphic in _root.GetComponentsInChildren<Graphic>())
            {
                if (graphic is TMP_Text)
                    graphic.enabled = false;
                else
                    graphic.material = graphic == _frame ? _frameBurn
                        : graphic == _dragon && _dragonBurn != null ? _dragonBurn
                        : graphic.material == Fx.Embroidery && _embroideryBurn != null ? _embroideryBurn
                        : material;
            }
        }

        public void SetBurnProgress(float progress)
        {
            if (_frameBurn != null)
                Fx.Burn(_frameBurn, progress);
            if (_dragonBurn != null)
                Fx.Burn(_dragonBurn, progress);
            if (_embroideryBurn != null)
                Fx.Burn(_embroideryBurn, progress);
        }

        public void Release()
        {
            if (_frameBurn != null)
                UnityEngine.Object.Destroy(_frameBurn);
            if (_dragonBurn != null)
                UnityEngine.Object.Destroy(_dragonBurn);
            if (_embroideryBurn != null)
                UnityEngine.Object.Destroy(_embroideryBurn);
        }

        private void AddIcon(string name)
        {
            var sprite = Sprite(name);
            if (sprite != null)
                _icons[_iconCount++].sprite = sprite;
        }

        private void LayoutIcons(bool creature, int leftIconCount)
        {
            _banner.enabled = !creature && _iconCount > 0;
            var gap = (BannerIconsBottom - BannerIconsTop - _iconCount * BannerIconSize) / (_iconCount + 1);
            for (var index = 0; index < _icons.Length; index++)
            {
                var icon = _icons[index];
                icon.enabled = index < _iconCount;
                if (!icon.enabled)
                    continue;

                icon.material = creature ? null : Fx.Embroidery;
                if (creature)
                {
                    var onLeft = index < leftIconCount;
                    var slot = onLeft ? leftIconCount - index - 1 : index - leftIconCount;
                    var offset = RarityIconOffset + slot * RarityIconStep;
                    var centerX = RarityCenterX + (onLeft ? -offset : offset);
                    Place(icon.rectTransform, centerX - RarityIconSize / 2, RarityCenterY - RarityIconSize / 2,
                        RarityIconSize, RarityIconSize);
                }
                else
                {
                    Place(icon.rectTransform, 82, BannerIconsTop + gap + index * (BannerIconSize + gap),
                        BannerIconSize, BannerIconSize);
                }
            }
        }

        private void CurveTitle(TMP_TextInfo text)
        {
            var halfWidth = 380 * _scale;
            var bounds = TitleBounds(text);
            if (bounds.size.x <= 0 || bounds.size.y <= 0)
                return;
            var fit = Mathf.Min(1, 748 * _scale / bounds.size.x, 62 * _scale / bounds.size.y);
            for (var index = 0; index < text.characterCount; index++)
            {
                var character = text.characterInfo[index];
                if (!character.isVisible)
                    continue;
                var vertices = text.meshInfo[character.materialReferenceIndex].vertices;
                var first = character.vertexIndex;
                for (var vertex = first; vertex < first + 4; vertex++)
                    vertices[vertex] = (vertices[vertex] - bounds.center) * fit;
                var center = (vertices[first] + vertices[first + 2]) * .5f;
                var position = center.x / halfWidth;
                var drop = 32 * _scale * position * position;
                var angle = Mathf.Atan(-64 * _scale * position / halfWidth) * Mathf.Rad2Deg;
                var rotation = Quaternion.Euler(0, 0, angle);
                for (var vertex = first; vertex < first + 4; vertex++)
                    vertices[vertex] = center + rotation * (vertices[vertex] - center) - Vector3.up * drop;
            }
        }

        private static Bounds TitleBounds(TMP_TextInfo text)
        {
            var min = new Vector3(float.MaxValue, float.MaxValue);
            var max = new Vector3(float.MinValue, float.MinValue);
            for (var index = 0; index < text.characterCount; index++)
            {
                var character = text.characterInfo[index];
                if (!character.isVisible)
                    continue;
                var vertices = text.meshInfo[character.materialReferenceIndex].vertices;
                min = Vector3.Min(min, vertices[character.vertexIndex]);
                max = Vector3.Max(max, vertices[character.vertexIndex + 2]);
            }
            return min.x <= max.x ? new Bounds((min + max) * .5f, max - min) : default;
        }

        private void PlaceArtFrame(Rect opening, float cornerRadius)
        {
            _frame.SetOpening(opening, cornerRadius);
            // The art extends behind the authored rim, which varies slightly from a perfect ellipse.
            const float bleed = 12;
            Place(_portrait.rectTransform, opening.x - bleed, opening.y - bleed, opening.width + 2 * bleed, opening.height + 2 * bleed);
        }

        private void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.sizeDelta = new Vector2(width, height) * _scale;
            Ui.Place(rect, x * _scale, y * _scale);
        }

        private Image Layer(string name, float x, float y, float width, float height, bool raycast = false)
            => Ui.Image(name ?? "Decoration", _root, name == null ? null : Sprite(name),
                x * _scale, y * _scale, width * _scale, height * _scale, raycast);

        private TextMeshProUGUI Label(string name, float x, float y, float width, float height, float size, Color color)
            => CardView.FaceText(name, _root, x, y, width, height, size, _scale, color);

        private TextMeshProUGUI Number(string name, float x, float y, float width, float height, float size)
        {
            var label = Ui.Number(name, _root, "", size * _scale, x * _scale, y * _scale, width * _scale, height * _scale);
            label.characterSpacing = 0;
            return label;
        }

        private Sprite Sprite(string name) => _art.Find("CreatureCard/" + name);

        private static string Key(Enum value) => value.ToString().ToLowerInvariant();
    }
}

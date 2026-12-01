using System;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // The world map: the living picture of the map camera in the stage, the signs of the places over it, the panel of the chosen
    // place and the icons of the bottom bar. A sign only chooses; a battle or a move starts by the button of the panel.
    internal sealed class WorldMapScreen : MonoBehaviour
    {
        private const float Glow = .35f;
        private const float PulseLow = .25f, PulseHigh = .5f, PulseStill = .4f;
        private const float Margin = 8;
        // The light map stays in sight around the help.
        private const float HelpShade = .5f;
        private const float TipWidth = 130, TipHeight = 44, TipMargin = 16;
        private const float LockWidth = 26, LockHeight = 30, LockGap = 2;
        private const float RivetInset = 10, RivetSize = 14;
        private const float EmberEvery = .125f;
        private static readonly Vector2 EmberSize = new Vector2(6, 12), EmberLife = new Vector2(.8f, 1.2f), EmberRise = new Vector2(10, 30);
        private const string HelpText = "Выберите место на карте — внизу появится, что там. «Трэніровачны лагер» — тренировочный бой, " +
                                        "«Полацк» — оплот: коллекция и колоды; остальные пути пока закрыты. Медальон слева вверху меняет " +
                                        "день и ночь, значок карт открывает коллекцию. Esc — в главное меню.";

        // Ink of the painted signs: the gold and the pale of the game are made for dark plates and fade on the parchment.
        private static readonly Color InkTitle = new Color32(46, 30, 18, 255);
        private static readonly Color InkText = new Color32(72, 50, 30, 255);
        // The plates over the map are of the wood of its frame, not of the black of the other screens.
        private static readonly Color Wood = new Color32(46, 30, 18, 250);
        private static readonly Color LockColor = new Color(Ui.Gold.r * .85f, Ui.Gold.g * .85f, Ui.Gold.b * .85f, .95f);
        private static readonly Color Ember = new Color(Ui.Amber.r, Ui.Amber.g, Ui.Amber.b, .8f);

        // The place is kept for the session: coming back from a battle or the collection finds it chosen.
        private static string _locationId = WorldMapLocations.StartId;

        private RectTransform _stage;
        private BattleArt _art;
        private Canvas _canvas;
        private WorldMapWorld _world;
        private RawImage _picture;
        private RectTransform _mark;
        private Image _markGlow;
        private SparkLayer _embers;
        private float _nextEmber;
        private RectTransform _panel;
        private Rect _panelRect;
        private RectTransform _content;
        private float _pulse;
        private bool _unfinishedBattle;
        private Action _onTraining;
        private Action _onCollection;

        public static WorldMapScreen Show(RectTransform stage, BattleArt art, Camera mapCamera, bool unfinishedBattle,
            Action onTraining, Action onCollection, Action onMenu)
        {
            if (WorldMapLocations.Find(_locationId) == null)
                _locationId = WorldMapLocations.StartId;
            var root = Ui.Rect("World Map", stage, 0, 0, Ui.Width, Ui.Height);
            var screen = root.gameObject.AddComponent<WorldMapScreen>();
            screen._stage = stage;
            screen._art = art;
            screen._canvas = stage.GetComponentInParent<Canvas>().rootCanvas;
            screen._unfinishedBattle = unfinishedBattle;
            screen._onTraining = onTraining;
            screen._onCollection = onCollection;
            // Opened first, so any window over the map is closed by Esc before the map.
            EscapeClose.Add(root.gameObject, onMenu);
            screen.Build(root, mapCamera, onMenu);
            return screen;
        }

        private void Build(RectTransform root, Camera mapCamera, Action onMenu)
        {
            Ui.Panel("Underlay", root, null, new Color(.08f, .06f, .05f), 0, 0, Ui.Width, Ui.Height);
            var map = WorldMapLayout.ToStage(new Rect(0, 0, WorldMapLayout.SourceWidth, WorldMapLayout.SourceHeight));
            _picture = Ui.Rect("Picture", root, map.x, map.y, map.width, map.height).gameObject.AddComponent<RawImage>();
            _picture.raycastTarget = false;
            _world = WorldMapWorld.Create(_art, mapCamera, GameSettings.ReducedMotion);
            Fit();

            var signs = Ui.Rect("Signs", root, 0, 0, Ui.Width, Ui.Height);
            foreach (var location in WorldMapLocations.All)
                Zone(signs, location.Id, location.Label, EffectSprites.Halo, () => Choose(location));
            _mark = Ui.Rect("Mark", signs, 0, 0, 1, 1);
            // Its own canvas: the pulse of the mark re-batches the mark alone, not the whole stage every frame.
            _mark.gameObject.AddComponent<Canvas>();
            _markGlow = Ui.Light("Glow", _mark, EffectSprites.Halo, WithAlpha(Ui.Gold, 0), 0, 0, 1, 1);
            _markGlow.type = Image.Type.Sliced;
            Ui.Frame(_mark, 1, 1).color = Ui.Gold;
            // After the mark: on a chosen closed sign the lock hangs over its border.
            foreach (var location in WorldMapLocations.All)
                if (location.Kind == MapLocationKind.Closed)
                    Lock(signs, location);
            Ui.PopIn(signs, signs.gameObject.AddComponent<CanvasGroup>());

            var bar = Ui.Rect("Bar", root, 0, 0, Ui.Width, Ui.Height);
            Zone(bar, "Medallion", WorldMapLayout.Medallion, EffectSprites.Ring, () => _world.DayNight.Toggle());
            Zone(bar, "Cards", WorldMapLayout.Cards, EffectSprites.Halo, () => _onCollection());
            Zone(bar, "Help", WorldMapLayout.Help, EffectSprites.Ring, Help);
            Soon(bar, "Portrait", WorldMapLayout.Portrait);
            Soon(bar, "Book", WorldMapLayout.Book);
            Soon(bar, "Calendar", WorldMapLayout.Calendar);
            Soon(bar, "Hourglass", WorldMapLayout.Hourglass);

            _panelRect = WorldMapLayout.ToStage(WorldMapLayout.Panel);
            _panel = Ui.Rect("Panel", root, _panelRect.x, _panelRect.y, _panelRect.width, _panelRect.height);
            Ui.Rivets(_panel, _panelRect.width, _panelRect.height, RivetInset, RivetSize);
            Ui.Button("Menu", root, _art["Board/panel"], Wood, "В меню", 28, 1731, 65, 150, 58, onMenu);
            Choose(WorldMapLocations.Find(_locationId));
        }

        // A sign or an icon answers the pointer where it is painted; its light and the mark of the chosen sign lie around it.
        private static void Zone(RectTransform parent, string name, Rect source, Sprite glow, Action onClick)
        {
            var at = WorldMapLayout.ToStage(source);
            var zone = Ui.Panel(name, parent, null, Color.clear, at.x, at.y, at.width, at.height, true);
            var light = Ui.Light("Light", zone.transform, glow, WithAlpha(Ui.Gold, 0), -Margin, -Margin,
                at.width + Margin * 2, at.height + Margin * 2);
            light.type = Image.Type.Sliced;
            var relay = zone.gameObject.AddComponent<PointerRelay>();
            relay.Hovered = over => Lighten(light, over);
            relay.Clicked = () =>
            {
                Sound.Play(Sfx.Click);
                onClick();
            };
        }

        // A closed way: a lock to the right of its sign, clear of the words; it does not take the pointer.
        private static void Lock(RectTransform parent, MapLocation location)
        {
            var at = WorldMapLayout.ToStage(location.Label);
            Ui.Panel("Lock", parent, EffectSprites.Lock, LockColor, at.xMax + LockGap, at.center.y - LockHeight / 2, LockWidth, LockHeight);
        }

        // Not made yet: the pointer finds "soon" above the icon, and a click does nothing.
        private void Soon(RectTransform parent, string name, Rect source)
        {
            var at = WorldMapLayout.ToStage(source);
            var zone = Ui.Panel(name, parent, null, Color.clear, at.x, at.y, at.width, at.height, true);
            // The tip stays on the stage at its edges; where it would hide a sign, it lies on the lower edge of the icon.
            var place = new Rect(Mathf.Clamp(at.center.x - TipWidth / 2, TipMargin, Ui.Width - TipMargin - TipWidth),
                at.y - Margin - TipHeight, TipWidth, TipHeight);
            foreach (var location in WorldMapLocations.All)
                if (place.Overlaps(WorldMapLayout.ToStage(location.Label)))
                    place.y = at.yMax - TipHeight;
            // The window and its shade show together.
            var holder = Ui.Rect("Soon", parent, place.x, place.y, place.width, place.height);
            var tip = Ui.Window("Panel", holder, _art["Board/panel"], 0, 0, place.width, place.height);
            tip.GetComponent<Image>().color = Wood;
            Ui.Text("Label", tip, "Скоро", 24, 0, 0, TipWidth, TipHeight, Ui.Amber);
            var group = holder.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;
            zone.gameObject.AddComponent<PointerRelay>().Hovered = over =>
            {
                Tween.StopAll(group);
                Tween.Alpha(group, over ? 1 : 0, Motion.Hover, useUnscaledTime: true);
            };
        }

        private static void Lighten(Image light, bool over)
        {
            if (over)
                Sound.Play(Sfx.Hover);
            Tween.StopAll(light);
            Tween.Color(light, WithAlpha(Ui.Gold, over ? Glow : 0), Motion.Hover, useUnscaledTime: true);
        }

        private void Choose(MapLocation location)
        {
            var changed = _content == null || location.Id != _locationId;
            _locationId = location.Id;
            var at = WorldMapLayout.ToStage(location.Label);
            _mark.sizeDelta = new Vector2(at.width + Margin * 2, at.height + Margin * 2);
            Ui.Place(_mark, at.x - Margin, at.y - Margin);
            if (changed && _embers != null)
                Destroy(_embers.gameObject);
            foreach (RectTransform child in _mark)
            {
                if (_embers != null && child == _embers.rectTransform)
                    continue;
                child.sizeDelta = _mark.sizeDelta;
                Ui.Place(child, 0, 0);
            }
            if (changed)
            {
                // The embers of the sign left behind do not fly over to the new one. They keep the size of the stage from the top left
                // of the mark: they are placed in its pixels.
                _embers = SparkLayer.Create(_mark, unscaled: true);
                Fill(location);
            }
        }

        // The panel of the place over the patched panel of the picture: the camp has its picture, the name, a line and the button.
        private void Fill(MapLocation location)
        {
            if (_content != null)
                Destroy(_content.gameObject);
            var size = _panel.sizeDelta;
            _content = Ui.Rect(location.Id, _panel, 0, 0, size.x, size.y);
            const float inset = 22, top = 6, gap = 16;
            // Without the picture the text starts at x 400 of the source.
            var left = WorldMapLayout.ToStage(new Rect(400, 0, 0, 0)).x - _panelRect.x;
            if (location.Kind == MapLocationKind.Training)
            {
                var thumbnail = WorldMapLayout.ToStage(WorldMapLayout.CampThumbnail);
                var x = thumbnail.x - _panelRect.x;
                Ui.Image("Thumbnail", _content, _art["Map/living_map_camp"], x, thumbnail.y - _panelRect.y, thumbnail.width, thumbnail.height);
                left = x + thumbnail.width + inset;
            }
            var right = size.x - inset;
            var title = Ui.Title("Name", _content, location.Name, 38, left, top, right - left, 48, InkTitle);
            title.alignment = TextAlignmentOptions.Left;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.fontSharedMaterial = title.font.material;
            title.enableVertexGradient = false;
            var lineRight = right;
            if (location.Action != null)
            {
                const float width = 200, height = 64;
                // Clear of the rivet in the corner of the panel.
                var buttonRight = size.x - RivetInset - RivetSize - 6;
                lineRight = buttonRight - width - gap;
                // The main button of the panel: its light label, red stone and warm halo stand out of the parchment.
                Ui.Button("Action", _content, _art["Board/panel"], Ui.Chosen, location.Action, 34, buttonRight - width, size.y - height - 8,
                    width, height, () => Act(location));
            }
            Ui.Text("Line", _content, location.Line, 26, left, top + 48, lineRight - left, size.y - top - 48 - 6, InkText,
                TextAlignmentOptions.TopLeft, false);
            Ui.PopIn(_content, _content.gameObject.AddComponent<CanvasGroup>());
        }

        // Only the battle of the camp leaves an unfinished battle behind; the collection keeps it.
        private void Act(MapLocation location)
        {
            if (location.Kind == MapLocationKind.Stronghold)
                _onCollection();
            else if (!_unfinishedBattle)
                _onTraining();
            else
            {
                MainMenu.Confirm(_stage, _art, MainMenu.Abandon(), MainMenu.StartNew(), _onTraining);
                Opaque(_stage.GetChild(_stage.childCount - 1).Find("Window/Panel"));
            }
        }

        // Blending is linear: through the almost opaque plate of Ui.Window and the shade the light map still shows its labels.
        // Over the map the plate is fully opaque, of the wood of the map, not of the black of the other screens.
        private static void Opaque(Transform window)
        {
            window.GetComponent<Image>().color = WithAlpha(Wood, 1);
        }

        private void Help()
        {
            Sound.Play(Sfx.Open);
            var shade = Ui.Panel("Help", _stage, null, new Color(0, 0, 0, HelpShade), 0, 0, Ui.Width, Ui.Height, true);
            EscapeClose.Add(shade.gameObject, () => Destroy(shade.gameObject));
            var window = Ui.Rect("Window", shade.transform, 0, 0, Ui.Width, Ui.Height);
            const float width = 760, height = 420, x = (Ui.Width - width) / 2, y = (Ui.Height - height) / 2;
            Opaque(Ui.Window("Panel", window, _art["Board/panel"], x, y, width, height));
            Ui.Title("Title", window, "Карта", 56, x + 40, y + 24, width - 80, 76);
            Ui.Text("Text", window, HelpText, 28, x + 48, y + 108, width - 96, 200, Ui.Pale, TextAlignmentOptions.TopLeft);
            Ui.Button("Close", window, _art["Board/panel"], Wood, "Закрыть", 40, x + (width - 300) / 2, y + height - 104, 300, 80,
                () => Destroy(shade.gameObject));
            Ui.PopIn(window, window.gameObject.AddComponent<CanvasGroup>());
        }

        private void Update()
        {
            _pulse += Time.unscaledDeltaTime;
            var alpha = GameSettings.ReducedMotion
                ? PulseStill
                : Mathf.Lerp(PulseLow, PulseHigh, .5f - .5f * Mathf.Cos(_pulse / Motion.MapPulse * Mathf.PI * 2));
            _markGlow.color = WithAlpha(Ui.Gold, alpha);
            Embers();
        }

        // Warm sparks rise from the edge of the chosen sign. Less motion hides them; those in the air go on when it is back.
        private void Embers()
        {
            var still = GameSettings.ReducedMotion;
            _embers.enabled = !still;
            if (still)
                return;
            _nextEmber -= Time.unscaledDeltaTime;
            if (_nextEmber > 0)
                return;
            _nextEmber = EmberEvery;
            var size = _mark.sizeDelta;
            // A point of the border, walked round from the top left.
            var along = UnityEngine.Random.Range(0, (size.x + size.y) * 2);
            Vector2 at;
            if (along < size.x)
                at = new Vector2(along, 0);
            else if (along < size.x + size.y)
                at = new Vector2(size.x, along - size.x);
            else if (along < size.x * 2 + size.y)
                at = new Vector2(size.x * 2 + size.y - along, size.y);
            else
                at = new Vector2(0, (size.x + size.y) * 2 - along);
            var rise = new Vector2(0, UnityEngine.Random.Range(EmberRise.x, EmberRise.y));
            _embers.Add(new Vector2(at.x, -at.y), rise, UnityEngine.Random.Range(EmberSize.x, EmberSize.y),
                UnityEngine.Random.Range(EmberLife.x, EmberLife.y), Ember);
        }

        // The texture follows the size of the map on the screen.
        private void LateUpdate()
        {
            Fit();
        }

        private void Fit()
        {
            _world.Fit(WorldMapLayout.TextureSize(_canvas.scaleFactor));
            if (_picture.texture != _world.Target)
                _picture.texture = _world.Target;
        }

        private void OnDestroy()
        {
            if (_picture != null)
                _picture.texture = null;
            // The world lies outside the stage: it frees its texture, materials and sprites and switches the map camera off itself.
            if (_world != null)
                Destroy(_world.gameObject);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }
    }
}

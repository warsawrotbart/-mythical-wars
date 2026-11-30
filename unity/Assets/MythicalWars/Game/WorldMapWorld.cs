using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using BlendMode = UnityEngine.Rendering.BlendMode;

namespace MythicalWars.Game
{
    // The living world map (port of LivingMap.cs of the prototype): a flat picture brought to life by the masks of the map shader,
    // particles (smoke, mist, foam, sparks, fireflies, leaves) and sprites (ship, mill wheel, birds, fires, eyes).
    // The frame, the HUD and the labels lie over the effects. The points are pixels of the source picture (0,0 — top left).
    // The world lies on the WorldMap layer in front of the map camera of the scene, which draws it into Target.
    // Its time is its own and unscaled: the pace and the pause of the battle do not touch it.
    internal sealed class WorldMapWorld : MonoBehaviour
    {
        private const string Layer = "WorldMap";
        private const float MaxStep = .1f;
        private const float ShipSpeedPx = 9;
        private const float WheelDegreesPerSecond = 28;

        private static readonly int NightId = Shader.PropertyToID("_Night");
        private static readonly int TintId = Shader.PropertyToID("_Tint");
        private static readonly int MapTimeId = Shader.PropertyToID("_MapTime");
        private static readonly Color NightSprite = new(.2f, .25f, .42f, 1);
        private static readonly Color NightSmoke = new(.45f, .52f, .72f, .8f);
        private static readonly Color NightLabels = new(.62f, .66f, .8f, 1);
        private static readonly Color FireColor = new(1, .62f, .25f, .8f);
        private const float FirePx = 26;

        private static readonly Vector2[] Chimneys = { new(121, 236), new(522, 150), new(757, 180), new(97, 430), new(390, 479) };
        private static readonly Vector2[] Braziers = { new(166, 300), new(150, 505), new(459, 532), new(661, 349), new(968, 495), new(1100, 354), new(1116, 162), new(682, 203) };
        private static readonly Vector2[] ShipRoute = { new(232, 100), new(275, 115), new(318, 135), new(345, 162), new(362, 190), new(366, 214) };
        private static readonly Vector2 Rusalka = new(1103, 305);

        // Pairs of eyes in the wild wood: centre, half the distance between the eyes, colour.
        private static readonly (Vector2 at, float half, Color color)[] Eyes =
        {
            (new(1077.5f, 75.3f), 2.8f, new Color(1, .82f, .25f)),
            (new(1100, 78.5f), 2.8f, new Color(1, .82f, .25f)),
            (new(1174.4f, 74.8f), 2.8f, new Color(1, .82f, .25f)),
            (new(1144.3f, 94), 3.7f, new Color(1, .55f, .15f)),
        };

        private static readonly Vector2 WheelCenter = new(72.1f, 487.5f);
        private const float WheelRx = 15.3f, WheelRy = 20.3f, WheelSpritePx = 30;

        private static Shader _mapShader;
        private static Shader _particleShader;
        private static Texture2D _mask;
        private static Texture2D _flow;

        private readonly List<(SpriteRenderer sr, float seed)> _fires = new();
        private readonly List<(Transform t, float nextBlink, float blinkStart)> _eyes = new();
        private readonly List<ParticleSystem> _nightOnly = new();
        private readonly List<SpriteRenderer> _nightTinted = new();
        private Camera _camera;
        private bool _still;
        private float _time;
        private float _night = -1;
        private Material _mapMaterial, _smokeMaterial, _glowMaterial;
        private MaterialPropertyBlock _block;
        private Sprite _glowSprite;
        private Sprite[] _birdFrames;
        private float _width, _height, _ppu;
        private SpriteRenderer _rusalkaGlow, _labels, _ship;
        private SpriteRenderer[] _birds;
        private Transform _wheel;
        private float[] _routeLengths;
        private float _routeTotal;
        private float _flockStart, _flockDuration;
        private Vector2 _flockFrom, _flockTo;

        public RenderTexture Target { get; private set; }

        public MapDayNight DayNight { get; private set; }

        // The shaders and the masks come from the scene so that a build keeps them, as with Fx.Use.
        public static void Use(Shader map, Shader particle, Texture2D mask, Texture2D flow)
        {
            _mapShader = map;
            _particleShader = particle;
            _mask = mask;
            _flow = flow;
        }

        // With less motion there are no particles and nothing moves: the ship and the wheel stand, the birds do not fly,
        // the eyes do not blink, the fires do not flicker, the water stands, and the day changes only by the medallion.
        public static WorldMapWorld Create(BattleArt art, Camera camera, bool reducedMotion)
        {
            var world = new GameObject("World Map").AddComponent<WorldMapWorld>();
            world.transform.position = camera.transform.position + new Vector3(0, 0, 10);
            world._camera = camera;
            world._still = reducedMotion;
            world.DayNight = new MapDayNight(!reducedMotion);
            // A world that failed to build does not stay half-built in the scene.
            try
            {
                world.Build(art);
                var layer = LayerMask.NameToLayer(Layer);
                foreach (var child in world.GetComponentsInChildren<Transform>(true))
                    child.gameObject.layer = layer;
                world.Refresh();
            }
            catch
            {
                Destroy(world.gameObject);
                throw;
            }
            return world;
        }

        // The texture follows the size of the map on the screen; the old one is released.
        public void Fit(Vector2Int size)
        {
            size = Vector2Int.Max(size, Vector2Int.one);
            if (Target != null && Target.width == size.x && Target.height == size.y)
                return;
            const GraphicsFormat format = GraphicsFormat.B10G11R11_UFloatPack32;
            if (!SystemInfo.IsFormatSupported(format, GraphicsFormatUsage.Render))
                Debug.LogError("Карта мира: формат " + format + " не поддерживается как цель рендера");
            var old = Target;
            // The render graph of URP wants a depth buffer on the target of a camera.
            Target = new RenderTexture(size.x, size.y, format, GraphicsFormat.D16_UNorm)
            {
                name = "World Map",
                useMipMap = false,
                autoGenerateMips = false,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Target.Create();
            _camera.targetTexture = Target;
            _camera.enabled = true;
            Release(old);
        }

        private void Build(BattleArt art)
        {
            var map = art["Map/living_map"];
            var glowTexture = art["Map/living_map_glow"].texture;
            _width = map.rect.width;
            _height = map.rect.height;
            _ppu = map.pixelsPerUnit;

            _block = new MaterialPropertyBlock();
            _mapMaterial = new Material(_mapShader) { mainTexture = map.texture };
            _mapMaterial.SetTexture("_MaskTex", _mask);
            _mapMaterial.SetTexture("_FlowTex", _flow);
            _smokeMaterial = ParticleMaterial(art["Map/living_map_smoke"].texture, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha);
            _glowMaterial = ParticleMaterial(glowTexture, BlendMode.SrcAlpha, BlendMode.One);
            _glowSprite = Sprite.Create(glowTexture, new Rect(0, 0, glowTexture.width, glowTexture.height), new Vector2(.5f, .5f), glowTexture.width);

            var background = Overlay("Map", map, 0);
            background.sharedMaterial = _mapMaterial;
            Overlay("Frame", art["Map/living_map_frame"], 30);
            _labels = Overlay("Labels", art["Map/living_map_labels"], 29);

            BuildShip(art["Map/living_map_ship"]);
            BuildWheel(art["Map/living_map_wheel"]);
            if (!_still)
                BuildBirds(art["Map/living_map_bird"].texture);
            foreach (var chimney in Chimneys)
                Smoke(chimney);
            foreach (var brazier in Braziers)
                Fire(brazier);
            foreach (var eye in Eyes)
                Eye(eye);
            BuildSwamp();
            Waterfall(new Vector2(1033, 190), .6f);
            Waterfall(new Vector2(46, 494), 1);
            Waterfall(new Vector2(62, 504), .7f);
            Mist(new Vector2(1140, 135), new Vector2(150, 45), new Color(.75f, .8f, .85f, .2f), 2.5f);
            Leaves(new Vector2(55, 215), new Vector2(70, 60));
            Leaves(new Vector2(1185, 450), new Vector2(90, 50));
            Leaves(new Vector2(460, 515), new Vector2(60, 30));
            Fireflies(new Vector2(250, 360), new Vector2(260, 90));
            Fireflies(new Vector2(800, 470), new Vector2(300, 100));
        }

        private void Update()
        {
            var step = Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            if (!_still)
                _time += step;
            DayNight.Advance(step);
            Refresh();
            if (_still)
                return;
            _wheel.Rotate(0, 0, WheelDegreesPerSecond * step);
            MoveShip(_time);
            MoveBirds(_time);
        }

        // LivingMap.cs:124-156: night, flicker of the fires, blinking of the eyes, the glow of the swamp, the night insects.
        private void Refresh()
        {
            var t = _time;
            var night = DayNight.Night;
            var nightChanged = night != _night;
            _night = night;
            // Night stays on its plateaus most of the cycle: what depends only on it is written when it moves.
            if (nightChanged)
            {
                _mapMaterial.SetFloat(NightId, night);
                _smokeMaterial.SetColor(TintId, Color.Lerp(Color.white, NightSmoke, night));
                var spriteTint = Color.Lerp(Color.white, NightSprite, night);
                foreach (var sr in _nightTinted)
                    sr.color = spriteTint;
                _labels.color = Color.Lerp(Color.white, NightLabels, night);
                foreach (var ps in _nightOnly)
                {
                    var emission = ps.emission;
                    emission.rateOverTimeMultiplier = Mathf.Lerp(.3f, 6, night);
                }
            }
            // A still world has nothing else that changes without the night.
            if (_still && !nightChanged)
                return;
            _mapMaterial.SetFloat(MapTimeId, t);

            foreach (var (sr, seed) in _fires)
            {
                // Standing fires burn at the middle of their flicker.
                var f = _still ? .85f : .7f + .3f * Mathf.PerlinNoise(seed, t * 6) + .1f * Mathf.Sin(t * 23 + seed);
                var c = FireColor;
                c.a *= f * (.45f + .75f * night);
                Tint(sr, c);
                sr.transform.localScale = Vector3.one * Units(FirePx) * (.9f + .15f * f) * (1 + .6f * night);
            }

            if (!_still)
            {
                for (var i = 0; i < _eyes.Count; i++)
                {
                    var (tr, next, start) = _eyes[i];
                    if (t >= next)
                    {
                        start = t;
                        next = t + Random.Range(2.5f, 7f);
                    }
                    // Between blinks the open eyes are left alone: a scale written every frame moves all their glows.
                    var k = t - start < .16f ? Mathf.Abs(Mathf.Cos((t - start) / .16f * Mathf.PI)) : 1;
                    var scale = new Vector3(1, Mathf.Max(k, .02f), 1);
                    if (tr.localScale != scale)
                        tr.localScale = scale;
                    _eyes[i] = (tr, next, start);
                }
            }

            var pulse = _still ? .5f : .5f + .5f * Mathf.Sin(t * 1.3f);
            Tint(_rusalkaGlow, new Color(.45f, .85f, 1, .22f + .16f * pulse + .3f * night));
            _rusalkaGlow.transform.localScale = Vector3.one * Units(80) * (1 + .12f * pulse);
        }

        // The world, its materials, its sprites and its texture go; the camera of the scene stays, switched off,
        // unless a newer world has already taken it.
        private void OnDestroy()
        {
            if (_camera != null && Target != null && _camera.targetTexture == Target)
            {
                _camera.targetTexture = null;
                _camera.enabled = false;
            }
            Release(Target);
            Target = null;
            Destroy(_mapMaterial);
            Destroy(_smokeMaterial);
            Destroy(_glowMaterial);
            Destroy(_glowSprite);
            if (_birdFrames != null)
                foreach (var frame in _birdFrames)
                    Destroy(frame);
        }

        private static void Release(RenderTexture texture)
        {
            if (texture == null)
                return;
            texture.Release();
            Destroy(texture);
        }

        private Vector3 Px(Vector2 p) => new((p.x - _width / 2) / _ppu, (_height / 2 - p.y) / _ppu, 0);

        private float Units(float px) => px / _ppu;

        private static Material ParticleMaterial(Texture2D texture, BlendMode src, BlendMode dst)
        {
            var material = new Material(_particleShader) { mainTexture = texture };
            material.SetFloat("_SrcBlend", (float)src);
            material.SetFloat("_DstBlend", (float)dst);
            return material;
        }

        private SpriteRenderer Overlay(string name, Sprite sprite, int order)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        // ---------- ship ----------

        private void BuildShip(Sprite sprite)
        {
            _ship = Overlay("Ship", sprite, 2);
            _nightTinted.Add(_ship);

            _routeLengths = new float[ShipRoute.Length - 1];
            for (var i = 0; i < _routeLengths.Length; i++)
            {
                _routeLengths[i] = Vector2.Distance(ShipRoute[i], ShipRoute[i + 1]);
                _routeTotal += _routeLengths[i];
            }
            MoveShip(0);
            if (_still)
                return;

            var wake = Particles("Wake", _ship.transform, Vector2.zero, 1, _smokeMaterial);
            wake.transform.localPosition = new Vector3(0, Units(5), 0);
            var main = wake.main;
            main.startLifetime = 2.6f;
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(Units(5), Units(8));
            main.startColor = new Color(.88f, .94f, 1, .32f);
            var emission = wake.emission;
            emission.rateOverTime = 0;
            emission.rateOverDistance = 55;
            var sol = wake.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .6f, 1, 2.4f));
            FadeInOut(wake, .1f);
            wake.Play();
        }

        private void MoveShip(float t)
        {
            // There and back along the route, with a stay at each end; it speeds up and slows down smoothly.
            const float stay = 5;
            var leg = _routeTotal / ShipSpeedPx;
            var u = t % ((leg + stay) * 2);
            var back = u >= leg + stay;
            if (back)
                u -= leg + stay;
            var d = Mathf.SmoothStep(0, 1, Mathf.Clamp01(u / leg));
            var along = (back ? 1 - d : d) * _routeTotal;

            var seg = 0;
            while (seg < _routeLengths.Length - 1 && along > _routeLengths[seg])
            {
                along -= _routeLengths[seg];
                seg++;
            }
            var p = Vector2.Lerp(ShipRoute[seg], ShipRoute[seg + 1], Mathf.Clamp01(along / _routeLengths[seg]));
            p.y += Mathf.Sin(t * 1.6f) * .6f;
            _ship.transform.localPosition = Px(p);
            _ship.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.1f) * 1.8f);
            if (u < leg)
                _ship.flipX = back;
        }

        // ---------- mill wheel and birds ----------

        private void BuildWheel(Sprite sprite)
        {
            // The wheel is seen at an angle: a circle turns, and its parent squeezes it into an ellipse.
            var squash = new GameObject("Wheel").transform;
            squash.SetParent(transform, false);
            squash.localPosition = Px(WheelCenter);
            squash.localScale = new Vector3(WheelRx / WheelRy, 1, 1);
            var sr = Overlay("Spokes", sprite, 1);
            _wheel = sr.transform;
            _wheel.SetParent(squash, false);
            _wheel.localScale = Vector3.one * (WheelRy / WheelSpritePx);
            _nightTinted.Add(sr);
        }

        private void BuildBirds(Texture2D texture)
        {
            var frameWidth = texture.width / 4;
            _birdFrames = new Sprite[4];
            for (var i = 0; i < 4; i++)
                _birdFrames[i] = Sprite.Create(texture, new Rect(i * frameWidth, 0, frameWidth, texture.height), new Vector2(.5f, .5f), _ppu);
            _birds = new SpriteRenderer[5];
            for (var i = 0; i < _birds.Length; i++)
            {
                _birds[i] = Overlay("Bird", _birdFrames[0], 12);
                _birds[i].transform.localScale = Vector3.one * .75f;
                _birds[i].enabled = false;
            }
            NewFlock(2);
        }

        private void NewFlock(float start)
        {
            _flockStart = start;
            _flockDuration = Random.Range(26f, 36f);
            var leftToRight = Random.value > .5f;
            var y0 = Random.Range(90f, 480f);
            _flockFrom = new Vector2(leftToRight ? -60 : _width + 60, y0);
            _flockTo = new Vector2(leftToRight ? _width + 60 : -60, Mathf.Clamp(y0 + Random.Range(-160f, 160f), 60, 520));
        }

        private void MoveBirds(float t)
        {
            var u = (t - _flockStart) / _flockDuration;
            if (u > 1)
            {
                NewFlock(t + Random.Range(6f, 16f));
                u = -1;
            }
            Vector2 dir = (_flockTo - _flockFrom).normalized, side = new(-dir.y, dir.x);
            for (var i = 0; i < _birds.Length; i++)
            {
                var sr = _birds[i];
                sr.enabled = u >= 0;
                if (u < 0)
                    continue;
                // A wedge: the leader ahead, the others on both sides and a little behind.
                var rank = (i + 1) / 2;
                float wing = i == 0 ? 0 : i % 2 == 0 ? 1 : -1;
                var p = Vector2.Lerp(_flockFrom, _flockTo, u) - dir * rank * 16 + side * wing * rank * 11;
                p.y += Mathf.Sin(t * 1.7f + i * 1.3f) * 2.5f;
                sr.transform.localPosition = Px(p);
                sr.sprite = _birdFrames[(int)(t * 7 + i * 1.7f) % 4];
                sr.color = new Color(1, 1, 1, .9f * (1 - .75f * DayNight.Night));
            }
        }

        // ---------- fires and eyes ----------

        private SpriteRenderer Glow(string name, Transform parent, Vector3 localPosition, Color color, float size, int order)
        {
            var sr = Overlay(name, _glowSprite, order);
            sr.transform.SetParent(parent, false);
            sr.transform.localPosition = localPosition;
            sr.transform.localScale = Vector3.one * size;
            sr.sharedMaterial = _glowMaterial;
            Tint(sr, color);
            return sr;
        }

        // Unity 6 passes the colour of a sprite not through the vertices, so a glow gets it as a property of the material.
        private void Tint(SpriteRenderer sr, Color color)
        {
            _block.SetColor(TintId, color);
            sr.SetPropertyBlock(_block);
        }

        private void Fire(Vector2 at)
        {
            var sr = Glow("Fire", transform, Px(at), FireColor, Units(FirePx), 6);
            _fires.Add((sr, Random.value * 100));
            if (_still)
                return;

            var sparks = Particles("Sparks", transform, at - new Vector2(0, 3), 7, _glowMaterial);
            var main = sparks.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.6f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(Units(12), Units(28));
            main.startSize = new ParticleSystem.MinMaxCurve(Units(1.5f), Units(3));
            main.startColor = new Color(1, .7f, .3f, 1);
            var emission = sparks.emission;
            emission.rateOverTime = 4;
            Cone(sparks, 20, Units(3));
            Turbulence(sparks, Units(10), 1.5f);
            FadeInOut(sparks, .05f);
            sparks.Play();
        }

        private void Eye((Vector2 at, float half, Color color) e)
        {
            // The painted eyes are painted out of the picture, these replace them: they can blink.
            var pair = new GameObject("Eyes").transform;
            pair.SetParent(transform, false);
            pair.localPosition = Px(e.at);
            foreach (var dx in new[] { -e.half, e.half })
            {
                var at = new Vector3(Units(dx), 0, 0);
                var halo = Glow("EyeHalo", pair, at, new Color(e.color.r, e.color.g * .7f, e.color.b * .5f, .55f), Units(10), 6);
                var core = Glow("Eye", pair, at, Color.Lerp(e.color, Color.white, .3f), Units(5), 7);
                foreach (var sr in new[] { halo, core })
                    sr.transform.localScale = Vector3.Scale(sr.transform.localScale, new Vector3(1.25f, .85f, 1));
            }
            _eyes.Add((pair, Random.Range(1f, 5f), -10));
        }

        // ---------- particles ----------

        private ParticleSystem Particles(string name, Transform parent, Vector2 atPx, int order, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (parent == transform)
                go.transform.localPosition = Px(atPx);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            main.playOnAwake = false;
            main.maxParticles = 200;
            var shape = ps.shape;
            shape.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.sortingOrder = order;
            return ps;
        }

        // A cone up the map: the particles fly from the point upwards with a spread.
        private static void Cone(ParticleSystem ps, float angle, float radius)
        {
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = radius;
            shape.rotation = new Vector3(-90, 0, 0);
        }

        private void Box(ParticleSystem ps, Vector2 sizePx)
        {
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(Units(sizePx.x), Units(sizePx.y), .01f);
        }

        private void Drift(ParticleSystem ps, float minX, float maxX, float minY, float maxY)
        {
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(Units(minX), Units(maxX));
            velocity.y = new ParticleSystem.MinMaxCurve(Units(minY), Units(maxY));
            velocity.z = new ParticleSystem.MinMaxCurve(0, 0);
        }

        private static void Turbulence(ParticleSystem ps, float strength, float frequency)
        {
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = strength;
            noise.frequency = frequency;
        }

        private static void Grow(ParticleSystem ps, AnimationCurve curve)
        {
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1, curve);
        }

        private static void FadeInOut(ParticleSystem ps, float fadeIn, float peak = 1)
        {
            Fade(ps, new GradientAlphaKey(0, 0), new GradientAlphaKey(peak, fadeIn), new GradientAlphaKey(peak * .6f, .6f), new GradientAlphaKey(0, 1));
        }

        private static void Fade(ParticleSystem ps, params GradientAlphaKey[] alpha)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, alpha);
            col.color = g;
        }

        private void Smoke(Vector2 at)
        {
            if (_still)
                return;
            var ps = Particles("Smoke", transform, at, 5, _smokeMaterial);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5, 7);
            main.startSpeed = new ParticleSystem.MinMaxCurve(Units(7), Units(11));
            main.startSize = new ParticleSystem.MinMaxCurve(Units(6), Units(9));
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.78f, .78f, .8f, .55f), new Color(.92f, .9f, .88f, .4f));
            main.prewarm = true;
            var emission = ps.emission;
            emission.rateOverTime = 3.5f;
            Cone(ps, 6, Units(1.5f));
            Drift(ps, 3, 6, 0, 0);
            Grow(ps, AnimationCurve.EaseInOut(0, .5f, 1, 3.2f));
            var rol = ps.rotationOverLifetime;
            rol.enabled = true;
            rol.z = new ParticleSystem.MinMaxCurve(-.4f, .4f);
            Turbulence(ps, Units(4), .4f);
            FadeInOut(ps, .12f, .9f);
            ps.Play();
        }

        private void Mist(Vector2 center, Vector2 sizePx, Color color, float rate)
        {
            if (_still)
                return;
            var ps = Particles("Mist", transform, center, 4, _smokeMaterial);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(9, 14);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(Units(50), Units(90));
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.startColor = color;
            main.prewarm = true;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            Box(ps, sizePx);
            Drift(ps, -3, -1, -.5f, .5f);
            var rol = ps.rotationOverLifetime;
            rol.enabled = true;
            rol.z = new ParticleSystem.MinMaxCurve(-.08f, .08f);
            FadeInOut(ps, .3f);
            ps.Play();
        }

        private void BuildSwamp()
        {
            _rusalkaGlow = Glow("RusalkaGlow", transform, Px(Rusalka), new Color(.45f, .85f, 1, .3f), Units(80), 6);
            Mist(new Vector2(1120, 335), new Vector2(240, 80), new Color(.78f, .88f, .95f, .16f), 3);
            if (_still)
                return;

            var wisps = Particles("Wisps", transform, Rusalka + new Vector2(0, 20), 7, _glowMaterial);
            var main = wisps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2, 4);
            main.startSpeed = new ParticleSystem.MinMaxCurve(Units(5), Units(10));
            main.startSize = new ParticleSystem.MinMaxCurve(Units(2), Units(4));
            main.startColor = new Color(.6f, .95f, 1, .9f);
            var emission = wisps.emission;
            emission.rateOverTime = 5;
            Cone(wisps, 35, Units(14));
            Turbulence(wisps, Units(8), .8f);
            FadeInOut(wisps, .2f);
            wisps.Play();

            Fireflies(new Vector2(1120, 345), new Vector2(240, 80));
        }

        private void Waterfall(Vector2 at, float strength)
        {
            if (_still)
                return;
            var ps = Particles("Foam", transform, at, 5, _smokeMaterial);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.8f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(Units(4), Units(10));
            main.startSize = new ParticleSystem.MinMaxCurve(Units(4) * strength, Units(9) * strength);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.startColor = new Color(.95f, .97f, 1, .55f);
            var emission = ps.emission;
            emission.rateOverTime = 14 * strength;
            Cone(ps, 60, Units(5) * strength);
            Grow(ps, AnimationCurve.Linear(0, .6f, 1, 1.8f));
            FadeInOut(ps, .1f);
            ps.Play();
        }

        private void Leaves(Vector2 center, Vector2 sizePx)
        {
            if (_still)
                return;
            var ps = Particles("Leaves", transform, center, 7, _smokeMaterial);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4, 6);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(Units(1.8f), Units(2.8f));
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.85f, .45f, .12f, 1), new Color(.95f, .7f, .2f, 1));
            var emission = ps.emission;
            emission.rateOverTime = .8f;
            Box(ps, sizePx);
            Drift(ps, 3, 7, -6, -3);
            Turbulence(ps, Units(6), 1.2f);
            FadeInOut(ps, .1f);
            ps.Play();
        }

        private void Fireflies(Vector2 center, Vector2 sizePx)
        {
            if (_still)
                return;
            var ps = Particles("Fireflies", transform, center, 8, _glowMaterial);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3, 5);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(Units(3), Units(5));
            main.startColor = new Color(.85f, 1, .5f, 1);
            var emission = ps.emission;
            emission.rateOverTime = 1;
            Box(ps, sizePx);
            Turbulence(ps, Units(10), .5f);
            Fade(ps, new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .2f), new GradientAlphaKey(.2f, .4f), new GradientAlphaKey(1, .6f),
                new GradientAlphaKey(0, 1));
            _nightOnly.Add(ps);
            ps.Play();
        }
    }
}

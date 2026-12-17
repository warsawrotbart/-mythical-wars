using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MythicalWars.Game.Editor
{
    // One edit-mode scene is the authoring surface. Saving it produces the small layout asset
    // consumed by the actual battle, not a second copy of the playable scene or its gameplay.
    [InitializeOnLoad]
    public static class BattleHudLayoutEditor
    {
        public const string ScenePath = "Assets/MythicalWars/Scenes/EditorPreviews/BattleHudPreview.unity";
        private const string Root = "Assets/MythicalWars/";
        private const string ArtPath = Root + "Art/BattleArt.asset";
        private const string LayoutPath = Root + "Resources/" + BattleHudLayout.ResourceName + ".asset";
        private const string SceneMenu = "Мифические войны/Предпросмотр боя/";
        private const string CanvasName = "Макет боя · 1920 × 1080";
        private const string ControlsName = "НАСТРОЙКА · W переместить · T размер";
        private const string PreviewName = "Визуальный предпросмотр";
        private const string ChildGroup = "Элементы";
        private const float Width = 1920, Height = 1080;
        private static Session _session;
        private static bool _night = true;
        private static bool _queued;

        private sealed class Control
        {
            public string Key;
            public RectTransform Source;
            public RectTransform Proxy;
            public RectTransform Nested;
            public Vector2 BasePos;
            public Vector2 BaseSize;
            public Vector2 SourcePos;
            public Vector2 SourceUnits;
            public Vector3 SourceScale;
        }

        private sealed class Session
        {
            public Scene Scene;
            public RectTransform Canvas;
            public RectTransform Controls;
            public RectTransform Preview;
            public List<Control> Items = new List<Control>();
        }

        static BattleHudLayoutEditor()
        {
            EditorSceneManager.sceneOpened += (_, __) => QueueRefresh();
            EditorSceneManager.sceneClosed += _ => QueueRefresh();
            EditorSceneManager.sceneSaving += (scene, path) =>
            {
                if (path == ScenePath && _session != null && scene == _session.Scene && _session.Controls != null)
                    SaveLayout(_session);
            };
            // Include domain reload, manual editor reopening, and returning from Play Mode.
            EditorApplication.playModeStateChanged += _ => QueueRefresh();
            EditorApplication.update += UpdatePreview;
            QueueRefresh();
        }

        [MenuItem(SceneMenu + "Открыть сцену", false, 10)]
        public static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Предпросмотр боя", "Остановите Play Mode, чтобы редактировать макет.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EnsureAssets();
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            SceneManager.SetActiveScene(scene);
            Prepare(scene);
            if (_session?.Controls != null)
            {
                Selection.activeGameObject = _session.Controls.gameObject;
                var view = SceneView.lastActiveSceneView;
                if (view != null)
                {
                    view.in2DMode = true;
                    view.FrameSelected();
                    view.Focus();
                }
            }
        }

        [MenuItem(SceneMenu + "Сохранить раскладку", false, 11)]
        private static void Save()
        {
            if (_session == null || _session.Controls == null)
                return;
            SaveLayout(_session);
            EditorSceneManager.SaveScene(_session.Scene);
            var view = SceneView.lastActiveSceneView;
            if (view != null)
                view.ShowNotification(new GUIContent("Раскладка сохранена для обычного боя"));
        }

        [MenuItem(SceneMenu + "Сохранить раскладку", true)]
        private static bool CanSave() => !EditorApplication.isPlayingOrWillChangePlaymode
            && _session != null && _session.Controls != null;

        [MenuItem(SceneMenu + "Переключить день / ночь", false, 12)]
        private static void ToggleLight()
        {
            if (_session == null || !_session.Scene.isLoaded)
                return;
            _night = !_night;
            Prepare(_session.Scene);
            SceneView.RepaintAll();
        }

        [MenuItem(SceneMenu + "Переключить день / ночь", true)]
        private static bool CanToggleLight() => CanSave();

        [MenuItem(SceneMenu + "Обновить список элементов", false, 13)]
        private static void RefreshControls()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
                return;
            Prepare(scene);
            SceneView.lastActiveSceneView?.ShowNotification(new GUIContent("Список обновлён. Ctrl+S сохраняет изменения."));
        }

        [MenuItem(SceneMenu + "Показать или скрыть выбранное", false, 14)]
        private static void ToggleSelected()
        {
            var guides = SelectedDecorations().ToArray();
            if (guides.Length == 0)
                return;
            var show = guides.All(item => !item.Proxy.gameObject.activeSelf);
            Undo.RecordObjects(guides.Select(item => (Object)item.Proxy.gameObject).ToArray(),
                show ? "Показать детали боя" : "Скрыть детали боя");
            foreach (var item in guides)
                item.Proxy.gameObject.SetActive(show);
            EditorSceneManager.MarkSceneDirty(_session.Scene);
            UpdatePreview();
            SceneView.RepaintAll();
        }

        [MenuItem(SceneMenu + "Показать или скрыть выбранное", true)]
        private static bool CanToggleSelected() => SelectedDecorations().Any();

        private static IEnumerable<Control> SelectedDecorations()
        {
            if (_session == null || EditorApplication.isPlayingOrWillChangePlaymode)
                return Enumerable.Empty<Control>();
            var selected = new HashSet<GameObject>(Selection.gameObjects);
            return _session.Items.Where(item => item.Proxy != null && selected.Contains(item.Proxy.gameObject)
                && BattleHudLayout.CanHide(item.Key));
        }

        [MenuItem(SceneMenu + "Перенести раскладку игрока сопернику", false, 15)]
        private static void MirrorPlayer()
        {
            if (_session?.Controls == null)
                return;
            MirrorAndSave(_session);
        }

        [MenuItem(SceneMenu + "Перенести раскладку игрока сопернику", true)]
        private static bool CanMirrorPlayer() => CanSave();

        [MenuItem(SceneMenu + "Показать или скрыть разделитель", false, 16)]
        private static void ToggleDivider()
        {
            if (_session?.Controls == null)
                return;
            var divider = _session.Items.FirstOrDefault(item => item.Key == "board-divider");
            if (divider?.Proxy == null)
                return;
            SetDividerVisible(_session, !divider.Proxy.gameObject.activeSelf);
            Save();
        }

        [MenuItem(SceneMenu + "Показать или скрыть разделитель", true)]
        private static bool CanToggleDivider() => CanSave();

        private static void SetDividerVisible(Session session, bool visible)
        {
            var divider = session.Items.First(item => item.Key == "board-divider");
            Undo.RecordObject(divider.Proxy.gameObject, visible ? "Показать разделитель" : "Скрыть разделитель");
            divider.Proxy.gameObject.SetActive(visible);
            EditorSceneManager.MarkSceneDirty(session.Scene);
            UpdatePreview();
            SceneView.RepaintAll();
        }

        private static bool IsOutsideBattle(RectTransform rect, RectTransform stage)
        {
            var bounds = Bounds(rect, stage);
            return bounds.xMin < -Width / 2 || bounds.xMax > Width / 2
                || bounds.yMin < -Height / 2 || bounds.yMax > Height / 2;
        }

        private static string UpperKey(string key)
        {
            const string crystal = "mana-crystal-";
            if (key.StartsWith(crystal, StringComparison.Ordinal))
                return key.StartsWith(crystal + "0-", StringComparison.Ordinal) ? crystal + "1-" + key.Substring(crystal.Length + 2) : null;
            return key.EndsWith("-0", StringComparison.Ordinal) ? key.Substring(0, key.Length - 1) + "1" : null;
        }

        private static bool ReflectVertical(string key) =>
            key is "hero-0" or "hand-0" or "row-0" or "deck-0" or "mana-0" or "graveyard-0" or "corpses-0";

        private static void MirrorAndSave(Session session)
        {
            var controls = session.Items.ToDictionary(item => item.Key);
            var pairings = session.Items.Select(item => (source: item, targetKey: UpperKey(item.Key)))
                .Where(pair => pair.targetKey != null && controls.ContainsKey(pair.targetKey)).ToArray();
            Undo.RecordObjects(pairings.Select(pair => (Object)controls[pair.targetKey].Proxy).ToArray(),
                "Перенести раскладку игрока сопернику");
            // Mirror station movement toward the board or the outer edge, but keep icon/text
            // alignment within the upright portraits and badges instead of flipping them.
            foreach (var pair in pairings)
            {
                var target = controls[pair.targetKey];
                var original = Read(pair.source);
                var offset = original.Offset;
                if (ReflectVertical(pair.source.Key))
                    offset.y *= -1;
                // Keep the copied count on its badge if its sample on the lower side is outside the viewport.
                if (pair.source.Key == "deck-value-0" && IsOutsideBattle(pair.source.Source, session.Preview))
                    offset = Vector2.zero;
                target.Proxy.anchoredPosition = target.BasePos + Vector2.Scale(offset, target.SourceUnits);
                target.Proxy.sizeDelta = Vector2.Scale(target.BaseSize, original.Scale);
                target.Proxy.localScale = Vector3.one;
            }
            // The enlarged upper pile is next to End Turn. Move its plaque in the available
            // gap rather than letting it touch the button or clipping the value at the viewport edge.
            UpdatePreview();
            if (controls.TryGetValue("deck-count-frame-1", out var upperCount)
                && controls.TryGetValue("deck-cards-1", out var upperStack)
                && controls.TryGetValue("end-turn", out var endTurn))
            {
                var countBounds = Bounds(upperCount.Source, session.Preview);
                var turnBounds = Bounds(endTurn.Source, session.Preview);
                var stackBounds = Bounds(upperStack.Source, session.Preview);
                if (countBounds.xMin < turnBounds.xMax && countBounds.xMax > turnBounds.xMin)
                {
                    var needed = turnBounds.yMax + 10 - countBounds.yMin;
                    var available = stackBounds.yMin - 5 - countBounds.yMax;
                    var lift = Mathf.Max(0, Mathf.Min(needed, available));
                    var localLift = upperCount.Proxy.parent.InverseTransformVector(
                        session.Preview.TransformVector(Vector3.up * lift)).y;
                    upperCount.Proxy.anchoredPosition += Vector2.up * localLift;
                }
            }

            EditorSceneManager.MarkSceneDirty(session.Scene);
            UpdatePreview();
            Save();
        }

        [MenuItem(SceneMenu + "Обновить список элементов", true)]
        private static bool CanRefreshControls() => !EditorApplication.isPlayingOrWillChangePlaymode
            && SceneManager.GetSceneByPath(ScenePath).isLoaded;

        // Can be run via -executeMethod in a separate Unity checkout for installing/testing.
        public static void EnsureAssets()
        {
            EnsureFolder(Root.TrimEnd('/'), "Resources");
            EnsureFolder(Root + "Scenes", "EditorPreviews");
            var asset = AssetDatabase.LoadAssetAtPath<BattleHudLayout>(LayoutPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<BattleHudLayout>();
                AssetDatabase.CreateAsset(asset, LayoutPath);
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                AssetDatabase.SaveAssetIfDirty(asset);
                return;
            }

            var previous = SceneManager.GetActiveScene();
            var additively = previous.IsValid() && previous.isLoaded && !string.IsNullOrEmpty(previous.path);
            if (!additively && previous.IsValid() && previous.isDirty && !Application.isBatchMode)
                throw new InvalidOperationException("Сначала сохраните или закройте текущую сцену.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, additively ? NewSceneMode.Additive : NewSceneMode.Single);
            try
            {
                SceneManager.SetActiveScene(scene);
                var go = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas));
                var rect = (RectTransform)go.transform;
                rect.sizeDelta = new Vector2(Width, Height);
                go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var controls = NewRect(ControlsName, rect, new Vector2(Width, Height));
                controls.SetAsLastSibling();
                Prepare(scene);
                if (_session == null || _session.Items.Count == 0)
                    throw new InvalidOperationException("Не удалось собрать редактируемые элементы.");
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.SaveAssetIfDirty(asset);
            }
            finally
            {
                if (additively)
                {
                    EditorSceneManager.CloseScene(scene, true);
                    if (previous.IsValid() && previous.isLoaded)
                        SceneManager.SetActiveScene(previous);
                    _session = null;
                }
            }
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }

        private static void QueueRefresh()
        {
            if (_queued)
                return;
            _queued = true;
            EditorApplication.delayCall += () =>
            {
                _queued = false;
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                    return;
                var scene = SceneManager.GetSceneByPath(ScenePath);
                if (scene.IsValid() && scene.isLoaded)
                    Prepare(scene);
                else
                    _session = null;
            };
        }

        private static RectTransform NewRect(string name, RectTransform parent, Vector2 size)
        {
            var target = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            target.SetParent(parent, false);
            target.anchorMin = target.anchorMax = target.pivot = new Vector2(.5f, .5f);
            target.anchoredPosition = Vector2.zero;
            target.sizeDelta = size;
            return target;
        }

        private static int Depth(Transform transform)
        {
            var n = 0;
            while (transform.parent != null) { n++; transform = transform.parent; }
            return n;
        }

        private static Rect Bounds(RectTransform element, RectTransform relative)
        {
            var points = new Vector3[4];
            element.GetWorldCorners(points);
            var first = relative.InverseTransformPoint(points[0]);
            var lo = (Vector2)first;
            var hi = lo;
            for (var i = 1; i < points.Length; i++)
            {
                var point = (Vector2)relative.InverseTransformPoint(points[i]);
                lo = Vector2.Min(lo, point);
                hi = Vector2.Max(hi, point);
            }
            return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
        }

        private static void Prepare(Scene scene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            var canvas = scene.GetRootGameObjects().FirstOrDefault(go => go.name == CanvasName)?.transform as RectTransform;
            var controls = canvas?.Find(ControlsName) as RectTransform;
            if (canvas == null || controls == null)
                return;
            var art = AssetDatabase.LoadAssetAtPath<BattleArt>(ArtPath);
            if (art == null)
                throw new InvalidOperationException("В проекте не найден BattleArt.asset.");
            BattleHudPreview.ConfigureFonts(
                AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/CormorantSC-Bold.ttf"),
                AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/AlegreyaSans-Bold.ttf"),
                AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/AlegreyaSans-Bold.ttf"));
            var oldPreview = canvas.Find(PreviewName);
            if (oldPreview != null)
                Object.DestroyImmediate(oldPreview.gameObject);
            var preview = NewRect(PreviewName, canvas, new Vector2(Width, Height));
            preview.SetAsFirstSibling();
            BattleHudPreview.Build(preview, art, _night);
            Canvas.ForceUpdateCanvases();
            var session = new Session { Canvas = canvas, Scene = scene, Controls = controls, Preview = preview };
            var registered = new Dictionary<RectTransform, Control>();
            // Controls may acquire a new selectable parent as the editor gains finer detail.
            // Reparent an existing guide instead of replacing it or discarding its user-authored geometry.
            var oldGuides = controls.GetComponentsInChildren<RectTransform>(true)
                .Select(guide => (guide, index: guide.name.LastIndexOf(" [", StringComparison.Ordinal)))
                .Where(item => item.index >= 0 && item.guide.name.EndsWith("]", StringComparison.Ordinal))
                .GroupBy(item => item.guide.name.Substring(item.index + 2, item.guide.name.Length - item.index - 3))
                .ToDictionary(group => group.Key, group => group.Select(item => item.guide).ToArray());
            var layout = AssetDatabase.LoadAssetAtPath<BattleHudLayout>(LayoutPath);
            var bindings = BattleHudPreview.Handles(preview);
            foreach (var binding in bindings.Where(item => item.Rect != null).OrderBy(item => Depth(item.Rect)))
            {
                if (binding.Rect == null || string.IsNullOrEmpty(binding.Key))
                    continue;
                Control parent = null;
                for (var candidate = binding.Rect.parent; candidate != null; candidate = candidate.parent)
                    if (candidate is RectTransform rect && registered.TryGetValue(rect, out parent))
                        break;
                var rectInCanvas = Bounds(binding.Rect, preview);
                var baseCentre = rectInCanvas.center;
                if (parent != null)
                    baseCentre -= Bounds(parent.Source, preview).center;
                var baseSize = rectInCanvas.size;
                if (baseSize.x < 1 || baseSize.y < 1)
                    continue;
                // The editor moves handles in canvas units. Some children (e.g. the clock label)
                // are under an internally scaled transform, so convert back to their local units.
                var intrinsic = binding.Rect.rect.size;
                var local = binding.Rect.localScale;
                var units = new Vector2(baseSize.x / Mathf.Max(.001f, intrinsic.x * Mathf.Abs(local.x)),
                    baseSize.y / Mathf.Max(.001f, intrinsic.y * Mathf.Abs(local.y)));
                var container = parent?.Nested ?? controls;
                var keySuffix = " [" + binding.Key + "]";
                // A label can evolve without replacing a handle the user has already moved.
                RectTransform proxy = null;
                if (oldGuides.TryGetValue(binding.Key, out var known))
                    proxy = known.FirstOrDefault(guide => guide.parent == container) ?? known.FirstOrDefault();
                if (proxy != null && proxy.parent != container)
                {
                    proxy.SetParent(container, true);
                    EditorSceneManager.MarkSceneDirty(scene);
                }
                if (proxy == null)
                {
                    proxy = NewRect(binding.Label + keySuffix, container, baseSize);
                    proxy.anchoredPosition = baseCentre;
                    if (layout != null && layout.TryGet(binding.Key, out var saved))
                    {
                        proxy.anchoredPosition += Vector2.Scale(saved.Offset, units);
                        proxy.sizeDelta = Vector2.Scale(baseSize, saved.Scale);
                        if (saved.Hidden && BattleHudLayout.CanHide(binding.Key))
                            proxy.gameObject.SetActive(false);
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                }
                var item = new Control
                {
                    Key = binding.Key,
                    Proxy = proxy,
                    Source = binding.Rect,
                    BasePos = baseCentre,
                    BaseSize = baseSize,
                    SourcePos = binding.Rect.anchoredPosition,
                    SourceUnits = units,
                    SourceScale = binding.Rect.localScale
                };
                if (bindings.Any(descendant => descendant.Rect != binding.Rect
                        && descendant.Rect != null && descendant.Rect.IsChildOf(binding.Rect)))
                    item.Nested = (proxy.Find(ChildGroup) as RectTransform) ?? NewRect(ChildGroup, proxy, Vector2.zero);
                registered.Add(binding.Rect, item);
                session.Items.Add(item);
            }
            foreach (var t in preview.GetComponentsInChildren<Transform>(true))
                t.gameObject.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSaveInEditor | HideFlags.NotEditable;
            _session = session;
            UpdatePreview();
            SceneView.RepaintAll();
        }

        private static BattleHudLayout.Entry Read(Control item)
        {
            var resize = item.Proxy.rect.size;
            var scale = item.Proxy.localScale;
            var delta = item.Proxy.anchoredPosition - item.BasePos;
            return new BattleHudLayout.Entry
            {
                Key = item.Key,
                Offset = new Vector2(delta.x / item.SourceUnits.x, delta.y / item.SourceUnits.y),
                Scale = new Vector2(Mathf.Clamp(resize.x * scale.x / item.BaseSize.x, .1f, 5f),
                    Mathf.Clamp(resize.y * scale.y / item.BaseSize.y, .1f, 5f)),
                Hidden = BattleHudLayout.CanHide(item.Key) && !item.Proxy.gameObject.activeSelf
            };
        }

        private static void UpdatePreview()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || _session?.Controls == null)
                return;
            foreach (var item in _session.Items)
            {
                if (item.Proxy == null || item.Source == null)
                    continue;
                var change = Read(item);
                if (BattleHudLayout.CanHide(item.Key) && item.Source.gameObject.activeSelf == change.Hidden)
                    item.Source.gameObject.SetActive(!change.Hidden);
                var pos = item.SourcePos + change.Offset;
                if (item.Source.anchoredPosition != pos)
                    item.Source.anchoredPosition = pos;
                var scale = Vector3.Scale(item.SourceScale, new Vector3(change.Scale.x, change.Scale.y, 1));
                if (item.Source.localScale != scale)
                    item.Source.localScale = scale;
                if (item.Nested != null)
                {
                    // The proxy's user-authored local scale is already inherited by its children;
                    // mirror only the additional size change of the Rect tool.
                    var size = item.Proxy.rect.size;
                    var nested = new Vector3(size.x / item.BaseSize.x, size.y / item.BaseSize.y, 1);
                    if (item.Nested.localScale != nested)
                        item.Nested.localScale = nested;
                }
            }
        }

        private static void SaveLayout(Session session)
        {
            var asset = AssetDatabase.LoadAssetAtPath<BattleHudLayout>(LayoutPath);
            if (asset == null)
                return;
            asset.SetEntries(session.Items.Where(item => item.Proxy != null).Select(Read).ToArray());
            EditorUtility.SetDirty(asset);
            // SaveAssetIfDirty avoids saving unrelated unsaved project assets.
            EditorApplication.delayCall += () => { if (asset != null) AssetDatabase.SaveAssetIfDirty(asset); };
        }

        // Headless verification for the exact Edit Mode save path, in the test copy only.
        public static void VerifyRoundTrip()
        {
            EnsureAssets();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Prepare(scene);
            var session = _session;
            if (session == null || session.Items.Count < 15)
                throw new InvalidOperationException("Missing preview controls.");
            if (EditorBuildSettings.scenes.Any(s => s.path == ScenePath))
                throw new InvalidOperationException("Designer scene must not be a build scene.");
            var slot = session.Items.First(item => item.Key.IndexOf("power", StringComparison.OrdinalIgnoreCase) >= 0);
            var start = slot.Proxy.anchoredPosition;
            var originalSize = slot.Proxy.sizeDelta;
            var shift = new Vector2(23, -11);
            slot.Proxy.anchoredPosition += shift;
            slot.Proxy.sizeDelta = Vector2.Scale(originalSize, new Vector2(1.2f, .9f));
            UpdatePreview();
            var expected = Read(slot);
            if (Vector2.Distance(slot.Source.anchoredPosition, slot.SourcePos + expected.Offset) > .05f)
                throw new InvalidOperationException("Visual wrapper did not follow edited handle.");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            var asset = AssetDatabase.LoadAssetAtPath<BattleHudLayout>(LayoutPath);
            AssetDatabase.SaveAssetIfDirty(asset);
            AssetDatabase.ImportAsset(LayoutPath, ImportAssetOptions.ForceSynchronousImport);
            asset = AssetDatabase.LoadAssetAtPath<BattleHudLayout>(LayoutPath);
            if (!asset.TryGet(slot.Key, out var saved) || Vector2.Distance(saved.Offset, expected.Offset) > .05f
                || Vector2.Distance(saved.Scale, expected.Scale) > .01f)
                throw new InvalidOperationException("Battle layout asset did not receive dragged/resized values.");
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            scene = SceneManager.GetSceneByPath(ScenePath);
            Prepare(scene);
            var reopened = _session.Items.Single(item => item.Key == slot.Key);
            if (Vector2.Distance(reopened.Proxy.anchoredPosition, start + shift) > .05f)
                throw new InvalidOperationException("Edit-mode scene did not preserve the position.");
            reopened.Proxy.anchoredPosition = start;
            reopened.Proxy.sizeDelta = originalSize;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssetIfDirty(asset);
            Debug.Log("Battle HUD verification passed: open, edit, resize, save, reopen, reset.");
        }
    }
}
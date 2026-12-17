using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MythicalWars.Game
{
    // Greybox with a live encounter preview. Does not modify campaign saves.
    public sealed class BelchitsyRoadPrototype : MonoBehaviour
    {
        public const int Width = 32, Depth = 19;
        public static readonly Vector2Int StartCell = new Vector2Int(4, 5);
        public static readonly Vector2Int MerchantApproach = new Vector2Int(24, 9);
        public static readonly Vector2Int ChestApproach = new Vector2Int(12, 14);
        private static readonly Vector2Int[] Steps =
        {
            Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down,
            new Vector2Int(1,1), new Vector2Int(-1,1), new Vector2Int(1,-1), new Vector2Int(-1,-1)
        };

        [SerializeField] private Camera view;
        [SerializeField] private bool continuousRoute;
        private Vector3 originalCamera;
        private bool cameraOriginKnown;
        public bool ContinuousRoute => continuousRoute;
        public Vector3 CameraPosition => view.transform.position;
        public void EnableContinuousRoute() => continuousRoute = true;
        [SerializeField] private Transform hero;
        [SerializeField] private RenderMeshGroup house;
        [SerializeField] private Collider merchant;
        [SerializeField] private Collider chest;

        [System.Serializable]
        public sealed class RenderMeshGroup
        {
            public BoxCollider volume;
            public Renderer[] parts;
        }

        public enum Arrival { None, Merchant, Chest }
        internal static BelchitsyRoadPrototype PendingBanditRoad { get; private set; }
        private bool banditBattleOpen;
        public bool BanditsDefeated { get; private set; }
        private bool banditListenerEnabled;

        public bool TryOpenBanditBattle()
        {
            if (!continuousRoute || Moving || MerchantOpen || banditBattleOpen || BanditsDefeated
                || PendingBanditRoad != null || view == null
                || Vector2Int.Distance(CurrentCell, ActOneRoadLayout.Bandits) > 2f)
                return false;

            CancelMovement();
            PendingBanditRoad = this;
            banditBattleOpen = true;
            view.enabled = false;
            var listener = view.GetComponent<AudioListener>();
            banditListenerEnabled = listener != null && listener.enabled;
            if (banditListenerEnabled) listener.enabled = false;
            try
            {
                if (SceneManager.LoadSceneAsync("Assets/MythicalWars/Scenes/Boot.unity", LoadSceneMode.Additive) != null)
                    return true;
            }
            catch (System.ArgumentException) { }
            ResumeFromBandits(false, true);
            return false;
        }

        internal void ResumeFromBandits(bool won, bool failed)
        {
            if (PendingBanditRoad == this) PendingBanditRoad = null;
            banditBattleOpen = false;
            BanditsDefeated |= won;
            view.enabled = true;
            if (banditListenerEnabled && view.TryGetComponent<AudioListener>(out var listener)) listener.enabled = true;
            if (failed) Hint("Не удалось открыть бой с Шишом.");
            else if (won) Hint("Разбойники побеждены. Путь в Полоцк открыт.");
        }

        private void OnDestroy()
        {
            if (PendingBanditRoad == this) PendingBanditRoad = null;
        }

        public bool MerchantOpen { get; private set; }
        public bool MetMerchant { get; private set; }
        public bool FoundChest { get; private set; }
        public bool Moving => path != null && waypoint < path.Count;
        public bool HouseCutaway { get; private set; }
        public Vector2Int CurrentCell => Cell(hero.position);
        private List<Vector2Int> path;
        private int waypoint;
        private Arrival arrival;
        private string hint = "";
        private float hintUntil;
        private readonly RaycastHit[] hits = new RaycastHit[16];

        public void Configure(Camera camera, Transform actor, Collider merchantTarget,
            Collider chestTarget, BoxCollider houseVolume, Renderer[] houseParts)
        {
            view = camera;
            hero = actor;
            merchant = merchantTarget;
            chest = chestTarget;
            house = new RenderMeshGroup { volume = houseVolume, parts = houseParts };
        }

        public static Vector3 Position(Vector2Int p) => new Vector3(p.x, 0, p.y);
        private static Vector2Int Cell(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z));

        public static bool Walkable(Vector2Int p)
        {
            int x = p.x, z = p.y;
            if (x < 1 || x > 30 || z < 2 || z > 16) return false;
            if (x == 8 && (z < 8 || z > 10)) return false; // Fence with one gate.
            if (x >= 10 && x <= 14 && z >= 10 && z <= 13) return false; // House footprint.
            if (x == 18 && z == 12) return false; // Tree trunk.
            if (x == 12 && z == 15) return false; // Chest occupies its own cell beside the approach.
            if (x == 25 && (z == 9 || z == 10)) return false; // Merchant and wagon.
            return true;
        }

        public static List<Vector2Int> FindPath(Vector2Int start, Vector2Int target, bool extended = false)
        {
            bool CanWalk(Vector2Int cell) => Walkable(cell) || (extended && ActOneRoadLayout.Walkable(cell));
            if (!CanWalk(start) || !CanWalk(target)) return null;
            var open = new Queue<Vector2Int>();
            var parent = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
            open.Enqueue(start);
            while (open.Count != 0)
            {
                var cell = open.Dequeue();
                if (cell == target)
                {
                    var route = new List<Vector2Int>();
                    for (var p = target; p != start; p = parent[p]) route.Add(p);
                    route.Reverse();
                    return route;
                }
                foreach (var step in Steps)
                {
                    var next = cell + step;
                    if (parent.ContainsKey(next) || !CanWalk(next)) continue;
                    if (step.x != 0 && step.y != 0 &&
                        (!CanWalk(cell + new Vector2Int(step.x, 0)) ||
                         !CanWalk(cell + new Vector2Int(0, step.y)))) continue;
                    parent.Add(next, cell);
                    open.Enqueue(next);
                }
            }
            return null;
        }

        public bool TryMove(Vector2Int target, Arrival interaction = Arrival.None)
        {
            if (MerchantOpen) return false;
            // Keep the in-progress step as an anchor. Replanning mid-diagonal must never cut obstacles.
            bool traversing = Moving;
            var anchor = traversing ? path[waypoint] : CurrentCell;
            var next = FindPath(anchor, target, continuousRoute);
            if (next == null)
            {
                StopAfterStep();
                Hint("Нет прохода");
                return false;
            }
            if (traversing) next.Insert(0, anchor);
            path = next;
            waypoint = 0;
            arrival = interaction;
            if (!Moving) CompleteArrival();
            return true;
        }

        private void StopAfterStep()
        {
            path = Moving ? new List<Vector2Int> { path[waypoint] } : null;
            waypoint = 0;
            arrival = Arrival.None;
        }

        private void CompleteArrival()
        {
            var action = arrival;
            arrival = Arrival.None;
            path = null;
            if (action == Arrival.Merchant) { MetMerchant = true; MerchantOpen = true; }
            if (action == Arrival.Chest)
            {
                Hint(FoundChest ? "Сундук уже открыт" : "Проход за домом проверен");
                FoundChest = true;
            }
        }

        public void CloseMerchant() => MerchantOpen = false;
        public void CancelMovement() => StopAfterStep();

        private void Hint(string text)
        {
            hint = text;
            hintUntil = Time.unscaledTime + 2.5f;
        }

        private void Update()
        {
            if (view == null || hero == null || banditBattleOpen) return;
            var mouse = Mouse.current;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (MerchantOpen) CloseMerchant();
                else CancelMovement();
            }
            if (!MerchantOpen && mouse != null)
            {
                if (mouse.rightButton.wasPressedThisFrame) CancelMovement();
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    var point = mouse.position.ReadValue();
                    if (point.y > 88 && point.y < Screen.height - 98)
                        Click(view.ScreenPointToRay(point));
                }
            }
            Tick(Time.unscaledDeltaTime);
        }

        public void Tick(float seconds)
        {
            if (Moving)
            {
                var target = Position(path[waypoint]);
                hero.position = Vector3.MoveTowards(hero.position, target, 8.5f * seconds);
                if (hero.position == target)
                {
                    waypoint++;
                    if (!Moving) CompleteArrival();
                }
            }
            if (continuousRoute)
            {
                if (!cameraOriginKnown) { originalCamera = view.transform.position; cameraOriginKnown = true; }
                var target = originalCamera + new Vector3(Mathf.Clamp(hero.position.x - 16f, 0f, 59f), 0,
                    Mathf.Clamp(hero.position.z - 10f, 0f, 9f));
                view.transform.position = Vector3.MoveTowards(view.transform.position, target, 11f * seconds);
            }
            var eye = hero.position + Vector3.up * 1.15f;
            Vector3 from = eye - view.transform.forward * 60;
            Vector3 direction = eye - from;
            bool cut = house.volume.bounds.IntersectRay(new Ray(from, direction.normalized), out float distance)
                && distance < direction.magnitude;
            if (cut != HouseCutaway)
            {
                HouseCutaway = cut;
                foreach (var part in house.parts) part.enabled = !cut;
            }
        }

        private void Click(Ray ray)
        {
            int n = Physics.RaycastNonAlloc(ray, hits, 200, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            Arrival action = Arrival.None;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance >= best) continue;
                if (hits[i].collider == merchant) action = Arrival.Merchant;
                else if (hits[i].collider == chest) action = Arrival.Chest;
                else continue;
                best = hits[i].distance;
            }
            if (action == Arrival.Merchant) { TryMove(MerchantApproach, action); return; }
            if (action == Arrival.Chest) { TryMove(ChestApproach, action); return; }
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float at))
                TryMove(Cell(ray.GetPoint(at)));
        }

        private void Landmark(Vector2Int cell, string title)
        {
            var p = view.WorldToScreenPoint(Position(cell) + Vector3.up * 1.2f);
            float y = Screen.height - p.y;
            if (p.z > 0 && p.x >= 65 && p.x < Screen.width - 65 && y > 98 && y < Screen.height - 88)
                GUI.Box(new Rect(p.x - 67, y - 22, 134, 22), title);
        }

        private void OnGUI()
        {
            if (banditBattleOpen || view == null || hero == null) return;
            if (continuousRoute && !MerchantOpen)
            {
                Landmark(ActOneRoadLayout.Forest, "Опушка · звери");
                Landmark(ActOneRoadLayout.Camp, "Привал · поляна");
                Landmark(ActOneRoadLayout.Bandits, BanditsDefeated ? "Разбойники побеждены" : "Разбойники");
                if (!Moving && !BanditsDefeated && Vector2Int.Distance(CurrentCell, ActOneRoadLayout.Bandits) <= 2f
                    && GUI.Button(new Rect(16, 94, 250, 38), "Q015 · Вступить в бой с Шишом"))
                    TryOpenBanditBattle();
                Landmark(ActOneRoadLayout.Gate, "Ворота Полоцка");
            }
            GUI.Box(new Rect(16, 14, Mathf.Min(510, Screen.width - 32), 71), GUIContent.none);
            GUI.Label(new Rect(28, 23, 460, 23), continuousRoute ? "АКТ I / ДОРОГА В ПОЛОЦК" : "БЕЛЬЧИЦЫ / ПРОТОТИП");
            GUI.Label(new Rect(28, 49, 460, 22), MetMerchant ? (continuousRoute ? "Пройди к опушке и поляне" : "Продолжай путь в Полоцк") : "Дойди до торговца на тракте");
            GUI.Box(new Rect(16, Screen.height - 57, Mathf.Min(510, Screen.width - 32), 40), GUIContent.none);
            GUI.Label(new Rect(28, Screen.height - 49, 460, 24),
                Time.unscaledTime < hintUntil ? hint : "ЛКМ: идти или взаимодействовать   ПКМ: остановиться");
            if (!MerchantOpen) return;
            float w = Mathf.Min(520f, Screen.width - 32f);
            float x = (Screen.width - w) * .5f, y = (Screen.height - 144) * .5f;
            GUI.Box(new Rect(x, y, w, 144), "Торговец");
            GUI.Label(new Rect(x + 24, y + 37, w - 48, 24), "До Полоцка идёшь? Тракт нынче неспокойный.");
            GUI.Label(new Rect(x + 24, y + 61, w - 48, 24), "Будь осторожен.");
            if (GUI.Button(new Rect(x + 24, y + 90, 150, 34), "Продолжить"))
                CloseMerchant();
        }
    }
}

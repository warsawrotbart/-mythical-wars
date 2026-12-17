using System;
using System.IO;
using MythicalWars.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MythicalWars.Game.Editor
{
    [InitializeOnLoad]
    public static class BelchitsyPrototypeTool
    {
        public const string ScenePath = "Assets/MythicalWars/Scenes/BelchitsyPrototype.unity";
        private const string MaterialFolder = "Assets/MythicalWars/Game/RoadPrototype/Materials";
        private const string Smoke = "MW.Belchitsy.Prototype.Smoke";
        static BelchitsyPrototypeTool()
        {
            EditorApplication.update += PumpSmoke;
        }

        public static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(ScenePath)) Generate();
            else EditorSceneManager.OpenScene(ScenePath);
        }

        public static void Generate()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
                AssetDatabase.CreateFolder("Assets/MythicalWars/Game/RoadPrototype", "Materials");
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) throw new InvalidOperationException("No lit shader available.");
            Material Surface(string name, Color color)
            {
                string path = MaterialFolder + "/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null) return mat;
                mat = new Material(shader) { color = color };
                AssetDatabase.CreateAsset(mat, path);
                return mat;
            }
            Color Tone(float k) => new Color(k, k, k);
            var grass = Surface("Ground", new Color(.26f,.29f,.26f));
            var road = Surface("Road", Tone(.49f));
            var block = Surface("Structure", Tone(.39f));
            var dark = Surface("Fence", Tone(.21f));
            var key = Surface("Hero", new Color(.45f,.69f,.83f));
            var npc = Surface("Merchant", new Color(.84f,.57f,.30f));
            var g = new GameObject("BELCHITSY | Greybox");
            GameObject Shape(string name, PrimitiveType type, Vector3 pos, Vector3 size, Material mat, bool hit = false)
            {
                var obj = GameObject.CreatePrimitive(type);
                obj.name = name;
                obj.transform.SetParent(g.transform);
                obj.transform.position = pos;
                obj.transform.localScale = size;
                obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
                if (!hit) Object.DestroyImmediate(obj.GetComponent<Collider>());
                return obj;
            }
            GameObject Box(string n, float x, float y, float z, float w, float h, float l, Material m, bool hit = false)
                => Shape(n, PrimitiveType.Cube, new Vector3(x,y,z), new Vector3(w,h,l), m, hit);
            Box("Ground", 15.5f,-.2f,9,32,.4f,19,grass);
            Box("Village yard", 4,.012f,6,6,.024f,7,road);
            Box("Road through gate", 16,.021f,9,27,.032f,2.7f,road);
            Box("Path behind house", 12,.012f,14.4f,7,.024f,1.4f,road);
            Box("Fence south",8,.65f,4.75f,.45f,1.3f,5.5f,dark);
            Box("Fence north",8,.65f,14,.45f,1.3f,6.6f,dark);
            Box("Gate post A",8,1,7.45f,.55f,2,.55f,dark);
            Box("Gate post B",8,1,10.55f,.55f,2,.55f,dark);
            Box("Gate lintel",8,2.02f,9,.55f,.24f,3.8f,dark);
            var walls = Box("House | walls cut away",12,1.25f,11.5f,4.85f,2.5f,3.85f,block,true);
            var roof = Box("House | roof cut away",12,2.65f,11.5f,5.1f,.30f,4.1f,dark);
            Box("House | permanent footprint",12,.08f,11.5f,4.85f,.16f,3.85f,block);
            var chest = Box("Chest | test interaction",12,.36f,15,.9f,.72f,.62f,npc,true);
            Shape("Tree trunk",PrimitiveType.Cylinder,new Vector3(18,1,12),new Vector3(.6f,1,.6f),dark);
            Shape("Tree crown",PrimitiveType.Sphere,new Vector3(18,2.8f,12),new Vector3(2.4f,2.5f,2.4f),block);
            Box("Merchant wagon",25,.75f,10.25f,1.7f,1.5f,1.35f,dark);
            var trader = Shape("Trader | temporary marker",PrimitiveType.Capsule,
                new Vector3(25,.95f,9),new Vector3(.78f,.95f,.78f),npc,true);
            var actor = new GameObject("Yaromir | temporary marker").transform;
            actor.SetParent(g.transform);
            actor.position = BelchitsyRoadPrototype.Position(BelchitsyRoadPrototype.StartCell);
            var marker = Shape("Player capsule",PrimitiveType.Capsule,new Vector3(0,.95f,0),
                new Vector3(.72f,.95f,.72f),key);
            marker.transform.SetParent(actor,false);

            var view = new GameObject("Prototype Camera", typeof(Camera)).GetComponent<Camera>();
            view.orthographic = true;
            view.orthographicSize = 10.5f;
            view.transform.position = new Vector3(15.5f,22,-14f);
            view.transform.LookAt(new Vector3(15.5f,0,9));
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.12f,.135f,.14f);
            view.gameObject.tag = "MainCamera";
            var sun = new GameObject("Soft key",typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.transform.rotation = Quaternion.Euler(50,-28,0);
            sun.shadows = LightShadows.Soft;
            RenderSettings.ambientLight = Color.gray;
            var prototype = g.AddComponent<BelchitsyRoadPrototype>();
            prototype.Configure(view,actor,trader.GetComponent<Collider>(),chest.GetComponent<Collider>(),
                walls.GetComponent<BoxCollider>(),new Renderer[] { walls.GetComponent<Renderer>(),roof.GetComponent<Renderer>() });
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Unable to save the isolated prototype scene.");
            AssetDatabase.SaveAssets();
            Debug.Log("BELCHITSY_SCENE_SAVED " + ScenePath);
        }

        public static void GenerateAndSmoke()
        {
            Generate();
            SessionState.SetInt(Smoke, 1);
            EditorApplication.isPlaying = true;
        }

        private static void PumpSmoke()
        {
            if (!Application.isBatchMode) return;
            int phase = SessionState.GetInt(Smoke, 0);
            if (phase == 1 && EditorApplication.isPlaying && !EditorApplication.isCompiling)
            {
                Physics.SyncTransforms();
                Verify();
            }
            else if (phase >= 2 && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                SessionState.EraseInt(Smoke);
                EditorApplication.Exit(phase == 2 ? 0 : 1);
            }
        }

        private static void Verify()
        {
            try
            {
                var s = Object.FindFirstObjectByType<BelchitsyRoadPrototype>();
                Check(s != null && SceneManager.GetActiveScene().path == ScenePath, "scene bootstrap");
                var start = BelchitsyRoadPrototype.StartCell;
                var trader = BelchitsyRoadPrototype.MerchantApproach;
                var chest = BelchitsyRoadPrototype.ChestApproach;
                var route = BelchitsyRoadPrototype.FindPath(start,trader);
                Check(route != null && route.Exists(p => p.x == 8 && p.y >= 8 && p.y <= 10), "gate");
                Check(BelchitsyRoadPrototype.FindPath(start,new Vector2Int(12,12)) == null, "solid house");
                Check(s.TryMove(trader,BelchitsyRoadPrototype.Arrival.Merchant) && !s.MerchantOpen, "no remote dialogue");
                s.Tick(.035f);
                s.CancelMovement();
                Walk(s);
                Check(!s.MetMerchant && s.CurrentCell != trader, "cancel pending interaction");
                Check(s.TryMove(chest,BelchitsyRoadPrototype.Arrival.Chest), "route behind house");
                Walk(s);
                Check(s.FoundChest && s.HouseCutaway, "chest accessible and wall cuts away");
                Check(s.TryMove(trader,BelchitsyRoadPrototype.Arrival.Merchant), "route from chest to trader");
                Walk(s);
                Check(s.MerchantOpen && s.MetMerchant && s.CurrentCell == trader && !s.HouseCutaway, "dialogue only at trader, wall restored");
                Check(!s.TryMove(start), "modal blocks movement");
                s.CloseMerchant();
                Check(s.TryMove(start), "resume walking");
                Walk(s);
                Check(s.CurrentCell == start && !s.MerchantOpen, "return to yard");
                Debug.Log("BELCHITSY_PLAY_MODE_PASS");
                SessionState.SetInt(Smoke,2);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                SessionState.SetInt(Smoke,3);
            }
            EditorApplication.isPlaying = false;
        }

        private static void Walk(BelchitsyRoadPrototype s)
        {
            for (int i = 0; i < 400 && s.Moving; i++) s.Tick(.07f);
            Check(!s.Moving, "movement finished");
        }
        private static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Belchitsy smoke failed: " + detail);
        }
    }
}

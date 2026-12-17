using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace MythicalWars.Game.Editor
{
    internal static class BelchitsyMiroRoute
    {
        internal const string ScenePath = "Assets/MythicalWars/Scenes/Belchitsy_Prototype.unity";
        private const string AssetsPath = "Assets/MythicalWars/Scenes/BelchitsyEnvironment/";
        private static Vector3 P(float x,float y) => new Vector3(106f+(x-800f)*.052f,0,65f-y*.062f);
        private static readonly Dictionary<string,Vector3> Points = new Dictionary<string,Vector3>
        {
["Q015"]=P(1946f,1125f),
["Q010"]=P(4189f,1471f),
["Q120"]=P(1062f,2463f),
["Q060"]=P(660f,1538f),
["BEAST"]=P(1082.5f,1049f),
["Q070"]=P(1609f,1633f),
["Q020"]=P(2384f,1921f),
["Q040"]=P(3107f,1833f),
["Q130"]=P(2168f,2612f),
["JOIN"]=P(3775f,1833f),
["Q030"]=P(4828.5f,2117f),
["Q050"]=P(4493f,2541f),
["Q080"]=P(3775f,2246f),
["Q005"]=P(4750f,1063f),
["SPLIT"]=P(4189.5f,1121.5f),
["GATE_OUT"]=P(3458.5f,1139f),
["UNLOCK"]=P(4767f,1658.5f),
["BRIDGE"]=P(3758f,1139f),
["GATE_IN"]=P(2833.5f,1131f),
["CAMP"]=P(1498f,1083f),
["Q000"]=P(2418f,1134f),
["START"]=P(799f,679f),
            ["MERCHANT"]=P(950,842), ["FIRST_BRIDGE"]=P(952,887)
        };
        private static readonly Dictionary<string,string> Events=new Dictionary<string,string>
        {
            ["MERCHANT"]="Предупреждение торговцев",["BEAST"]="Встреча с волками",["CAMP"]="Привал",
            ["Q015"]="Шиш и разбойники",["Q000"]="Первая битва за Полоцк",
            ["Q005"]="Ополчение",["Q010"]="Тренировочный лагерь",
            ["Q040"]="Вещунья",["Q020"]="Битва за кузницу",["Q070"]="Варгин",["Q060"]="Лес разбойников",
            ["Q120"]="Лепельский дракон",["Q130"]="Чернобог",["Q030"]="В деревне неспокойно",
            ["Q050"]="Мельница",["Q080"]="Страсти на холме"
        };

        [MenuItem("Мифические войны/Карта Бельчиц/Открыть основной маршрут")]
        public static void Open()
        {
            if(!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        public static void Build()
        {
            var scene=EditorSceneManager.OpenScene(ScenePath);
            var controller=Object.FindFirstObjectByType<HamletPrototype>();
            var net=Object.FindFirstObjectByType<HamletRoadNetwork>();
            if(!controller || !net)throw new InvalidOperationException("The authored Belchitsy scene is missing.");
            var land=net.transform.parent;
            var world=land.parent;
            var loc=world.Find("Локации и квестовые точки");
            if(!loc || !land.Find("Река") || !land.Find("Озёра и низины"))throw new InvalidOperationException("Base landscape missing.");
            var bridgeRoot=land.Find("Мосты");
            if(!bridgeRoot || net.bridgeDecks.Length==0)throw new InvalidOperationException("No reusable bridge.");
            var oldDecks=net.bridgeDecks.Where(t=>t).ToArray();
            if(oldDecks.Length<2)throw new InvalidOperationException("Need two retained decks.");
            var legs=new List<HamletRoadNetwork.Segment>();
            void Lane(string a,string b,string requires=null,bool oneWay=false,params Vector3[] via)
            {
                var chain=new[]{Points[a]}.Concat(via).Concat(new[]{Points[b]}).ToArray();
                for(int i=1;i<chain.Length;i++) legs.Add(new HamletRoadNetwork.Segment{
                    start=chain[i-1],end=chain[i],width=a=="GATE_IN" ? 7.6f : 5.2f,requires=requires,oneWay=oneWay});
            }
            var seam=new Vector3(75.4f,0,-18.3f);
            var approach=new Vector3(91,0,-13);
            legs.Add(new HamletRoadNetwork.Segment{start=seam,end=approach,width=5.2f});
            legs.Add(new HamletRoadNetwork.Segment{start=approach,end=Points["START"],width=5.2f});
            Lane("START","MERCHANT");
            Lane("MERCHANT","BEAST","MERCHANT",false,Points["FIRST_BRIDGE"]);
            Lane("BEAST","CAMP","BEAST"); Lane("CAMP","Q015","CAMP"); Lane("Q015","Q000","Q015");
            Lane("Q000","GATE_IN","Q000"); Lane("GATE_IN","GATE_OUT");
            Lane("GATE_OUT","BRIDGE"); Lane("BRIDGE","SPLIT");
            Lane("SPLIT","Q010"); Lane("SPLIT","Q005");
            Lane("Q010","UNLOCK","Q005,Q010"); Lane("Q005","UNLOCK","Q005,Q010");
            Lane("UNLOCK","JOIN"); Lane("UNLOCK","Q030");
            Lane("JOIN","Q040"); Lane("Q040","Q020","Q040");
            Lane("Q020","Q070","Q020"); Lane("Q070","Q060","Q070");
            Lane("Q060","Q120","Q060",false,P(775,1990),P(850,2335));
            Lane("Q120","Q130","Q120");
            Lane("Q030","Q050","Q030"); Lane("Q050","Q080","Q050");
            Lane("Q080","JOIN","Q080",true);
            net.segments=legs.ToArray();
            net.plazas=new[]{"CAMP","Q000","Q005","Q010","GATE_IN","GATE_OUT"}.Select(k=>
                new HamletRoadNetwork.Plaza{center=Points[k],radius=k=="Q000"?6.5f:4.7f}).ToArray();
            net.closedPassages=Array.Empty<Bounds>();

            var all=loc.GetComponentsInChildren<Transform>(true); var routeLocations=loc.Find("Точки актуального маршрута"); if(!routeLocations)routeLocations=Child("Точки актуального маршрута",loc);
            var anchors=new Dictionary<string,Transform>();
            foreach(var kv in Events)
            {
                var a=all.FirstOrDefault(x=>x.name.StartsWith(kv.Key+" · ",StringComparison.Ordinal));
                if(!a)a=Child(kv.Key+" · "+kv.Value,loc);
                a.name=kv.Key+" · "+kv.Value;
                a.SetParent(routeLocations,true); a.gameObject.SetActive(true);
                a.position=Points[kv.Key];
                anchors.Add(kv.Key,a);
            }
            foreach(var code in new[]{"Q090","Q100","OUT","START","Q000","JOIN","POLOTSK"})
                foreach(var t in all.Where(t=>t && t.name.StartsWith(code+" · ",StringComparison.Ordinal)))
                {
                    if(code=="Q000")continue;
                    if(code=="POLOTSK")
                    {
                        t.position=Points["GATE_IN"]+Vector3.right*1.1f;
                        anchors["GATE_IN"]=t;
                        continue;
                    }
                    t.gameObject.SetActive(false);
                }
            if(!anchors.ContainsKey("GATE_IN"))
                anchors.Add("GATE_IN",Child("GATE_IN · Первые ворота",loc));
            if(!anchors.TryGetValue("GATE_OUT",out var exit))
            {
                exit=all.FirstOrDefault(t=>t && t.name=="GATE_OUT · Вторые ворота");
                if(!exit)exit=Child("GATE_OUT · Вторые ворота",loc);
                exit.position=Points["GATE_OUT"];
                anchors.Add("GATE_OUT",exit);
                if(!exit.GetComponentInChildren<MeshRenderer>())
                {
                    var src=anchors["GATE_IN"].GetComponentsInChildren<MeshRenderer>()
                        .FirstOrDefault(t=>t.name.Contains("Ворота Полоцка"));
                    if(src) { var copy=Object.Instantiate(src.gameObject,exit,false);
                        copy.name="Вторые ворота Полоцка"; copy.transform.localPosition=src.transform.localPosition; }
                }
            }
            net.routePoints=Events.Keys.Select(k=>anchors[k]).ToArray();
            net.locations=anchors.Values.Where(t=>t!=null).ToArray();

            FitBridge(oldDecks[0],Points["FIRST_BRIDGE"],(Points["BEAST"]-Points["MERCHANT"]).normalized,8f);
            FitBridge(oldDecks[1],Points["BRIDGE"],Vector3.right,9.7f);
            for(int i=2;i<oldDecks.Length;i++)oldDecks[i].gameObject.SetActive(false);
            net.bridgeDecks=oldDecks.Take(2).ToArray();

            // One river mesh: no northern tributary; its inner arm is bent around the city and only crossed at the east exit.
            Water(land.Find("Река"),"MiroRiver",m=>
            {
                m.Strip(6.5f,P(100,480),P(440,545),P(725,650),P(952,887),P(1340,898),P(1730,882),
                    P(2200,846),P(2680,853),P(3140,807),P(3540,775),P(4030,781),P(4580,814),P(5090,823));
                m.Strip(6.7f,P(3540,775),P(3685,895),P(3758,1139),P(3680,1330),P(3450,1470),
                    P(3115,1450),P(2860,1380),P(2710,1270));
            });
            Water(land.Find("Озёра и низины"),"MiroLake",m=>m.Oval(P(1196,2072),14.2f,14.95f));
            var terrain=land.GetComponentInChildren<Terrain>();
            if(terrain)
            {
                var swamp=land.Find("Болото · без прохода");
                if(!swamp)swamp=Child("Болото · без прохода",land);
                Water(swamp,"MiroMarsh",m=>m.Oval(P(366,2126),13.7f,21.2f),
                    land.Find("Река").GetComponent<MeshRenderer>().sharedMaterial);
            }
            RebuildRoad(net,controller);
            RefitTrees(land,net);
            EditorUtility.SetDirty(net);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("Unable to save the route scene.");
            Debug.Log("MW_MIRO_ROUTE_READY: "+net.segments.Length+" links, "+net.routePoints.Length+" events.");
        }

        private static Transform Child(string name,Transform root)
        { var go=new GameObject(name); go.transform.SetParent(root,false); return go.transform; }

        private static void FitBridge(Transform t,Vector3 at,Vector3 forward,float length)
        {
            t.position=at+Vector3.up*.235f;
            t.rotation=Quaternion.LookRotation(forward,Vector3.up);
            var parent=t.parent;
            var z=parent ? parent.TransformVector(parent.InverseTransformDirection(forward)).magnitude : 1f;
            t.localScale=new Vector3(5.3f,.23f,length/Mathf.Max(.01f,z));
            t.gameObject.SetActive(true);
        }

        private static void RebuildRoad(HamletRoadNetwork net,HamletPrototype controller)
        {
            var preview=net.BuildRoadPreview(null,controller.meadowShader,controller.groundTiles);
            var mesh=preview.GetComponent<MeshFilter>().sharedMesh;
            var renderer=net.GetComponent<MeshRenderer>();
            var source=preview.GetComponent<MeshRenderer>().sharedMaterial;
            var mask=source.GetTexture("_Trails");
            var output=AssetsPath+"MiroRoad.asset";
            var savedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(output);
            var savedMat=AssetDatabase.LoadAllAssetsAtPath(output).OfType<Material>().FirstOrDefault();
            var savedMask=AssetDatabase.LoadAllAssetsAtPath(output).OfType<Texture2D>().FirstOrDefault();
            if(!savedMesh)
            {
                AssetDatabase.CreateAsset(mesh,output);AssetDatabase.AddObjectToAsset(source,mesh);
                AssetDatabase.AddObjectToAsset(mask,mesh);
                savedMesh=mesh;savedMat=source;
            }
            else
            {
                EditorUtility.CopySerialized(mesh,savedMesh);EditorUtility.CopySerialized(mask,savedMask);
                savedMat.SetVector("_TrailUV",source.GetVector("_TrailUV"));
                EditorUtility.SetDirty(savedMesh);EditorUtility.SetDirty(savedMask);EditorUtility.SetDirty(savedMat);
                Object.DestroyImmediate(mesh);Object.DestroyImmediate(source);Object.DestroyImmediate(mask);
            }
            net.GetComponent<MeshFilter>().sharedMesh=savedMesh;renderer.sharedMaterial=savedMat;
            Object.DestroyImmediate(preview);
        }

        private static void Water(Transform surface,string file,Action<WaterMesh> make,Material material=null)
        {
            var m=new WaterMesh(surface.worldToLocalMatrix); make(m);
            var output=AssetsPath+file+".asset";
            var mesh=m.Mesh();var saved=AssetDatabase.LoadAssetAtPath<Mesh>(output);
            if(!saved){AssetDatabase.CreateAsset(mesh,output);saved=mesh;}
            else{EditorUtility.CopySerialized(mesh,saved);EditorUtility.SetDirty(saved);Object.DestroyImmediate(mesh);}
            var mf=surface.GetComponent<MeshFilter>();if(!mf)mf=surface.gameObject.AddComponent<MeshFilter>();
            var mr=surface.GetComponent<MeshRenderer>();if(!mr)mr=surface.gameObject.AddComponent<MeshRenderer>();
            mf.sharedMesh=saved;if(material)mr.sharedMaterial=material;
            else if(mr.sharedMaterials.Length>1)mr.sharedMaterial=mr.sharedMaterials[0];
        }

        private sealed class WaterMesh
        {
            readonly Matrix4x4 toLocal;
            readonly List<Vector3> v=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> tris=new List<int>();
            internal WaterMesh(Matrix4x4 toLocal){this.toLocal=toLocal;}
            void Add(Vector3 position)
            {
                position.y=.178f;
                v.Add(toLocal.MultiplyPoint3x4(position)); uv.Add(new Vector2(position.x,position.z)*.13f);
            }
            internal void Strip(float width,params Vector3[] points)
            {
                int start=v.Count;
                for(int i=0;i<points.Length;i++)
                {
                    var tangent=(points[Mathf.Min(i+1,points.Length-1)]-points[Mathf.Max(0,i-1)]).normalized;
                    var side=Vector3.Cross(Vector3.up,tangent)*width*.5f;
                    Add(points[i]+side);Add(points[i]-side);
                    if(i==0)continue;
                    int a=start+i*2-2;
                    tris.AddRange(new[]{a,a+1,a+2,a+1,a+3,a+2});
                }
            }
            internal void Oval(Vector3 center,float rx,float rz)
            {
                int a=v.Count;Add(center);
                for(int i=0;i<48;i++)
                {float t=i*Mathf.PI/24;float r=1+.025f*Mathf.Sin(7*t);Add(center+new Vector3(rx*r*Mathf.Cos(t),0,rz*r*Mathf.Sin(t)));}
                for(int i=0;i<48;i++)tris.AddRange(new[]{a,a+1+(i+1)%48,a+i+1});
            }
            internal Mesh Mesh()
            {var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateBounds();return m;}
        }

        private static void RefitTrees(Transform land,HamletRoadNetwork net)
        {
            var forest=land.Find("Лес");
            if(!forest || !forest.TryGetComponent(out MeshFilter filter) || !filter.sharedMesh)return;
            var source=filter.sharedMesh;
            var old=source.vertices;
            if(old.Length<32 || old.Length%4!=0)return;
            var seed=new System.Random(13665);
            var v=(Vector3[])old.Clone();
            var dry=new[]{ (108f,35f,6f,7f),(145f,-12f,12f,10f),(166f,-62f,13f,12f),
                (209f,-43f,13f,13f),(225f,-90f,12f,14f),(260f,-65f,12f,15f),(297f,-22f,12f,13f),
                (297f,-110f,14f,12f),(151f,-100f,9f,12f),(180f,11f,14f,12f),(132f,-49f,6f,9f)};
            float EdgeDistance(Vector3 q,HamletRoadNetwork.Segment e)
            {
                var delta=e.end-e.start;
                return Vector3.Distance(q,e.start+delta*Mathf.Clamp01(Vector3.Dot(q-e.start,delta)/delta.sqrMagnitude));
            }
            for(int i=0;i<v.Length;i+=4)
            {
                var best=Vector3.zero;bool valid=false;
                for(int attempt=0;attempt<65&&!valid;attempt++)
                {
                    var c=dry[(i/4+attempt)%dry.Length];
                    best=new Vector3(c.Item1+((float)seed.NextDouble()*2-1)*c.Item3,0,
                        c.Item2+((float)seed.NextDouble()*2-1)*c.Item4);
                    var lake=P(1196,2072);var swamp=P(366,2126);
                    bool wet=Vector3.Distance(best,lake)<17f||Vector3.Distance(best,swamp)<23f;
                    valid=!wet&&net.segments.All(e=>EdgeDistance(best,e)>5.6f) &&
                        net.routePoints.All(t=>Vector3.Distance(best,t.position)>7f);
                }
                if(!valid)best=new Vector3(310,0,-130);
                var center=(old[i]+old[i+1]+old[i+2]+old[i+3])*.25f;
                center.y=Mathf.Min(Mathf.Min(old[i].y,old[i+1].y),Mathf.Min(old[i+2].y,old[i+3].y));
                var delta=forest.InverseTransformPoint(best)-center;
                for(int j=0;j<4;j++)v[i+j]+=delta;
            }
            var mesh=Object.Instantiate(source);mesh.name="Бельчицы · деревья по новой схеме";
            mesh.vertices=v;mesh.RecalculateBounds();
            var output=AssetsPath+"MiroTrees.asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(output);
            if(!saved){AssetDatabase.CreateAsset(mesh,output);saved=mesh;}
            else{EditorUtility.CopySerialized(mesh,saved);EditorUtility.SetDirty(saved);Object.DestroyImmediate(mesh);}
            filter.sharedMesh=saved;
        }
    }
}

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
    public static partial class YaromirMapBuilder
    {
        const string Root="Assets/MythicalWars/Scenes/YaromirMap/";
        const string ScenePath="Assets/MythicalWars/Scenes/Belchitsy_Prototype.unity";
        const string Hamlet="Assets/MythicalWars/Game/Hamlet/";
        const float Scale=.32f, X=1613*Scale, Z=968*Scale;
        const int Resolution=1024;
        static Vector3 P(float x,float y) => new Vector3(x*Scale,4,(968-y)*Scale);
        static Transform Child(string name,Transform parent=null)
        {
            var t=new GameObject(name).transform;
            if(parent)t.SetParent(parent,false);
            return t;
        }
        static Material Mat(string key,string color,string shader="Universal Render Pipeline/Lit")
        {
            var path=Root+key+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m)return m;
            m=new Material(Shader.Find(shader));
            if(ColorUtility.TryParseHtmlString("#"+color,out var tint) && m.HasProperty("_BaseColor"))m.color=tint;
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.13f);
            AssetDatabase.CreateAsset(m,path);
            return m;
        }
        static Transform Part(Transform parent,string label,Vector3 position,Vector3 size,Material m,
            PrimitiveType type=PrimitiveType.Cube,float pitch=0,float yaw=0,float roll=0)
        {
            var o=GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(o.GetComponent<Collider>());
            o.name=label;
            var t=o.transform;
            t.SetParent(parent,false);
            t.localPosition=position;
            t.localScale=size;
            t.localEulerAngles=new Vector3(pitch,yaw,roll);
            o.GetComponent<MeshRenderer>().sharedMaterial=m;
            return t;
        }
        static GameObject Prefab(string key,Action<Transform> build)
        {
            string path=Root+key+".prefab";
            var saved=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(saved)return saved;
            var temp=Child(key);
            build(temp);
            var result=PrefabUtility.SaveAsPrefabAsset(temp.gameObject,path);
            Object.DestroyImmediate(temp.gameObject);
            return result;
        }
        static Transform Spawn(GameObject prefab,Transform parent,string name,Vector3 at,float angle=0)
        {
            var t=((GameObject)PrefabUtility.InstantiatePrefab(prefab,parent)).transform;
            t.name=name;
            t.position=at;
            t.rotation=Quaternion.Euler(0,angle,0);
            return t;
        }
        static GameObject Bridge()
        {
            return Prefab("TimberBridge",t=>{
                var wood=Mat("Oak","785038");
                var boards=Mat("Pine","BA8953");
                // Local Z runs from -.5 to +.5 so both bank knots follow the prefab.
                for(int i=0;i<32;i++)
                    Part(t,"Доска",new Vector3(0,-.09f,(i-15.5f)/32),new Vector3(4.6f,.18f,.0308f),i%4==0?wood:boards);
                foreach(int s in new[]{-1,1})
                {
                    Part(t,"Балка",new Vector3(1.9f*s,-.32f,0),new Vector3(.35f,.48f,1),wood);
                    Part(t,"Перила",new Vector3(2.16f*s,.93f,0),new Vector3(.16f,.16f,1),boards);
                    for(int i=-4;i<=4;i++)
                        Part(t,"Свая",new Vector3(s*2.15f,-1,i*.122f),new Vector3(.29f,4.35f,.016f),wood);
                }
                var box=t.gameObject.AddComponent<BoxCollider>();
                box.size=new Vector3(4.3f,.18f,1);
                box.center=Vector3.down*.09f;
                t.gameObject.layer=3;
                Child("Начало",t).localPosition=Vector3.back*.5f;
                Child("Конец",t).localPosition=Vector3.forward*.5f;
            });
        }
        static Transform Span(Transform group,string name,Vector3 a,Vector3 b)
        {
            var t=Spawn(Bridge(),group,name,(a+b)*.5f+Vector3.up*.14f);
            t.forward=(b-a).normalized;
            t.localScale=new Vector3(1,1,Vector3.Distance(a,b));
            return t;
        }
        static TerrainLayer Layer(string key,int x,int y,Color tint)
        {
            var existing=AssetDatabase.LoadAssetAtPath<TerrainLayer>(Root+key+".terrainlayer");
            if(existing)return existing;
            var atlas=new Texture2D(2,2);
            atlas.LoadImage(System.IO.File.ReadAllBytes(Hamlet+"GroundTiles.png"));
            int w=atlas.width/2,h=atlas.height/2;
            var tile=new Texture2D(w,h,TextureFormat.RGBA32,true);
            var pixels=atlas.GetPixels(x*w,y*h,w,h);
            for(int i=0;i<pixels.Length;i++)pixels[i]*=tint;
            tile.SetPixels(pixels);
            tile.Apply();
            tile.wrapMode=TextureWrapMode.Mirror;
            AssetDatabase.CreateAsset(tile,Root+key+"Tile.asset");
            Object.DestroyImmediate(atlas);
            var layer=new TerrainLayer{diffuseTexture=tile,tileSize=new Vector2(5,5),smoothness=0};
            AssetDatabase.CreateAsset(layer,Root+key+".terrainlayer");
            return layer;
        }
        static float[,] river;
        static void Channel(Transform group,string key,string title,Material mat,float width,params Vector3[] source)
        {
            var temp=Child("Разметка");
            var knots=source.Select(p=>{var t=Child("Узел",temp);t.position=p;return t;}).ToArray();
            var pts=new StoryTrails.Trail{knots=knots}.Samples();
            Object.DestroyImmediate(temp.gameObject);
            var v=new List<Vector3>();
            var faces=new List<int>();
            for(int j=0;j<pts.Length;j++)
            {
                var p=pts[j];
                var dir=(pts[Math.Min(j+1,pts.Length-1)]-pts[Math.Max(0,j-1)]).normalized;
                var r=Vector3.Cross(Vector3.up,dir)*(width+1.5f);
                v.Add(p-r-Vector3.up*.75f);
                v.Add(p+r-Vector3.up*.75f);
                int i=j*2;
                if(j>0)faces.AddRange(new[]{i-2,i,i-1,i-1,i,i+1});
                int x0=Mathf.RoundToInt(p.x/X*Resolution),z0=Mathf.RoundToInt(p.z/Z*Resolution);
                int pad=Mathf.CeilToInt((width+6)*Resolution/Z);
                for(int z=Math.Max(0,z0-pad);z<=Math.Min(Resolution,z0+pad);z++)
                for(int x=Math.Max(0,x0-pad);x<=Math.Min(Resolution,x0+pad);x++)
                {
                    float d=Vector2.Distance(new Vector2(x*X/Resolution,z*Z/Resolution),new Vector2(p.x,p.z))-width;
                    river[z,x]=Math.Min(river[z,x],d);
                }
            }
            var mesh=new Mesh{vertices=v.ToArray(),triangles=faces.ToArray()};
            mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh,Root+key+".asset");
            var water=Child(title,group);
            water.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            water.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        static float Lake(Vector3 p) => (new Vector2((p.x-P(380,650).x)/28,(p.z-P(380,650).z)/24).magnitude-1)*24;
        static float Fen(Vector3 p) => (new Vector2((p.x-P(110,673).x)/19,(p.z-P(110,673).z)/21).magnitude-1)*19;
        static Terrain Land(Transform earth,Transform water)
        {
            var td=new TerrainData{heightmapResolution=Resolution+1,alphamapResolution=Resolution,size=new Vector3(X,16,Z)};
            AssetDatabase.CreateAsset(td,Root+"Polotsk.asset");
            td.terrainLayers=new[]{
                Layer("Grass",0,1,new Color(.93f,1,.92f)),Layer("ForestFloor",1,1,new Color(.76f,.79f,.78f)),
                Layer("Earth",0,0,new Color(1.12f,1.08f,1)),Layer("WetBank",1,0,new Color(.7f,.73f,.74f))};
            river=new float[Resolution+1,Resolution+1];
            for(int i=0;i<=Resolution;i++)for(int j=0;j<=Resolution;j++)river[i,j]=50;
            var blue=Mat("River","488D91");
            Channel(water,"Dvina","Большая река",blue,4.8f,P(-25,280),P(142,247),P(253,265),P(334,253),
                P(542,281),P(646,269),P(829,273),P(1090,229),P(1196,239),P(1250,251),P(1402,275),P(1640,248));
            Channel(water,"Brook","Малая речка",blue,2.65f,P(1250,251),P(1190,314),P(1163,353),
                P(1100,466),P(1043,518),P(989,526),P(923,491),P(857,449));
            Part(water,"Плёс у истока",P(857,449)-Vector3.up*.77f,new Vector3(5.8f,.02f,5.8f),blue,PrimitiveType.Cylinder);
            Part(water,"Лепельское озеро",P(380,650)-Vector3.up*.77f,new Vector3(59,.02f,51),Mat("Lake","407E89"),PrimitiveType.Cylinder);
            Part(water,"Болото",P(110,673)-Vector3.up*.77f,new Vector3(41,.02f,45),Mat("Bog","787642"),PrimitiveType.Cylinder);
            var heights=new float[Resolution+1,Resolution+1];
            for(int z=0;z<=Resolution;z++)for(int x=0;x<=Resolution;x++)
            {
                var p=new Vector3(x*X/Resolution,0,z*Z/Resolution);
                float d=river[z,x]=Mathf.Min(river[z,x],Math.Min(Lake(p),Fen(p)));
                float hills=Mathf.PerlinNoise(p.x*.044f,p.z*.044f)-.5f;
                float hill=Mathf.Clamp01(1-Vector3.Distance(p,P(1168,695)-4*Vector3.up)/21);
                float rough=Mathf.Clamp01((d-2)/6)*Mathf.Clamp01((Mathf.Abs(p.z-P(960,350).z)-10)/12);
                heights[z,x]=(4+rough*hills*1.35f+hill*3.1f-2.25f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.4f,-2.2f,d)))/16;
            }
            td.SetHeights(0,0,heights);
            var obj=Terrain.CreateTerrainGameObject(td);
            obj.name="Земля · единый Terrain";
            obj.layer=3;
            obj.transform.SetParent(earth,false);
            var land=obj.GetComponent<Terrain>();
            land.materialTemplate=Mat("Landscape","FFFFFF","Universal Render Pipeline/Terrain/Lit");
            land.heightmapPixelError=1;
            return land;
        }
        static void Layout(StoryTrails map,Transform markers,Transform spans)
        {
            var net=map.network;
            var landmarks=new Dictionary<string,Transform>();
            var events=new List<Transform>();
            var links=new List<StoryTrails.Trail>();
            var signs=Prefab("Waypost",t=>{
                var oak=Mat("Oak","785038");
                Part(t,"Столб",new Vector3(0,1.4f,0),new Vector3(.14f,2.8f,.14f),oak);
                Part(t,"Вымпел",new Vector3(.49f,2.22f,0),new Vector3(.91f,.86f,.08f),Mat("Banner","A33525"));
                Part(t,"Знак",new Vector3(.49f,2.22f,-.05f),new Vector3(.32f,.32f,.04f),Mat("Brass","F6C575"),roll:45);
            });
            Transform Node(string id,float x,float y,string title=null)
            {
                var t=landmarks[id]=Child(id+" · "+(title??"Узел"),markers);
                t.position=map.Surface(P(x,y));
                if(title!=null)
                {
                    var sphere=t.gameObject.AddComponent<SphereCollider>();
                    sphere.isTrigger=true;
                    sphere.radius=3.2f;
                    events.Add(t);
                    var flag=Spawn(signs,t,"Указатель",map.Surface(t.position+Vector3.forward*2.35f));
                    if(id=="Q030" || id=="Q050" || id=="Q080")
                        flag.Find("Вымпел").GetComponent<Renderer>().sharedMaterial=Mat("Side","316C80");
                }
                return t;
            }
            var b1=Span(spans,"Мост от Бельчиц",P(244,232),P(282,301));
            var b2=Span(spans,"Мост за вторыми воротами",P(1141,353),P(1186,353));
            net.bridgeDecks=new[]{b1,b2};
            landmarks["N1"]=b1.GetChild(b1.childCount-2);landmarks["S1"]=b1.GetChild(b1.childCount-1);
            landmarks["W2"]=b2.GetChild(b2.childCount-2);landmarks["E2"]=b2.GetChild(b2.childCount-1);
            map.start=Node("START",246,202);
            Node("BEAST",335,325,"Волчья опушка");Node("CAMP",466,336,"Обязательный привал");
            Node("Q015",602,348,"Шиш и разбойники");Node("Q000",830,350,"Битва за Полоцк");
            Node("GATE_IN",872,350);Node("GATE_OUT",1118,353);Node("SPLIT",1296,348);
            Node("Q010",1296,455,"Тренировочный лагерь");Node("Q005",1470,330,"Ополчение");
            Node("UNLOCK",1476,516);Node("JOIN",1168,568);
            Node("Q040",961,566,"Вещунья");Node("Q020",738,596,"Кузница");
            Node("Q070",498,506,"Варгин");Node("Q060",204,478,"Вторые разбойники");
            Node("Q120",343,731,"Лепельский дракон");Node("Q130",671,809,"Чернобог");
            Node("Q030",1494,654,"Деревня");Node("Q050",1390,786,"Мельница");
            Node("Q080",1168,695,"Страсти на холме");
            var gate=Prefab("RoadBlock",t=>{
                var oak=Mat("Oak","785038");
                for(int s=-1;s<=1;s+=2)Part(t,"Кол",new Vector3(s*2.45f,.81f,0),new Vector3(.22f,2,.22f),oak);
                for(int i=0;i<2;i++)Part(t,"Заслон",new Vector3(0,.62f+i*.53f,0),new Vector3(5.3f,.21f,.14f),oak);
                Part(t,"Печать",new Vector3(0,1,0),new Vector3(.74f,.74f,.22f),Mat("Banner","A33525"),roll:45);
            });
            void Road(string from,string to,string condition="",float reach=4.2f,params Vector3[] via)
            {
                bool side=to=="Q030"||to=="Q050"||to=="Q080"||from=="Q080";
                var name=from+" → "+to;
                var parent=Child(name,map.transform);
                var knots=new List<Transform>{landmarks[from]};
                foreach(var p in via)
                {
                    var t=Child("Изгиб "+knots.Count,parent);
                    t.position=map.Surface(p);knots.Add(t);
                }
                knots.Add(landmarks[to]);
                var road=new StoryTrails.Trail{name=name,knots=knots.ToArray(),requires=condition,
                    oneWay=from=="Q080",side=side,width=side?2.75f:4.2f,reach=side?3.2f:reach};
                if(condition.Length!=0)
                {
                    var samples=road.Samples();
                    int i=Math.Min(samples.Length-2,11);
                    var bar=road.barrier=Spawn(gate,parent,"Закрыто до "+condition,map.Surface(samples[i]));
                    bar.forward=Vector3.ProjectOnPlane(samples[i+1]-samples[i],Vector3.up).normalized;
                }
                links.Add(road);
            }
            Road("START","N1","",4.8f);
            Road("N1","S1","",1.58f);
            Road("S1","BEAST","",4,P(306,319));
            Road("BEAST","CAMP","BEAST",4.7f,P(390,324));
            Road("CAMP","Q015","CAMP",4.8f,P(535,345));
            Road("Q015","Q000","Q015",4.5f,P(721,350));
            Road("Q000","GATE_IN","Q000",2.5f);
            Road("GATE_IN","GATE_OUT","",2.55f,P(982,349));
            Road("GATE_OUT","W2","",2.45f);
            Road("W2","E2","",1.58f);
            Road("E2","SPLIT");
            Road("SPLIT","Q010");
            Road("SPLIT","Q005","",4,P(1390,341));
            Road("Q010","UNLOCK","Q005,Q010",4.3f,P(1384,473));
            Road("Q005","UNLOCK","Q005,Q010");
            Road("UNLOCK","JOIN","Q005,Q010",4.2f,P(1386,548));
            Road("JOIN","Q040","",4.2f);
            Road("Q040","Q020","Q040",4.5f,P(851,575));
            Road("Q020","Q070","Q020",4.5f,P(611,539));
            Road("Q070","Q060","Q070",4.5f,P(362,489));
            Road("Q060","Q120","Q060",3.9f,P(213,508),P(234,531),P(197,566),P(216,590),P(265,622),P(252,668),P(274,695));
            Road("Q120","Q130","Q120",4,P(362,751),P(383,794),P(454,807));
            Road("UNLOCK","Q030","Q005,Q010",3,P(1488,588));
            Road("Q030","Q050","Q030",3,P(1450,721));
            Road("Q050","Q080","Q050",3,P(1297,755));
            Road("Q080","JOIN","Q080",3);
            map.trails=links.ToArray();
            net.routePoints=events.ToArray();
            net.locations=landmarks.Values.ToArray();
        }

        public static void PaintTrails(StoryTrails map,bool first)
        {
            var td=map.land.terrainData;
            int n=td.alphamapResolution;
            var colors=first?new float[n,n,4]:td.GetAlphamaps(0,0,n,n);
            var weight=new float[n,n];
            var slices=new List<HamletRoadNetwork.Segment>();
            foreach(var road in map.trails)
            {
                var pts=road.Samples();
                if(road.barrier)
                {
                    if(!first)Undo.RecordObject(road.barrier,"Заслон");
                    int k=Math.Min(pts.Length-2,11);
                    road.barrier.position=map.Surface(pts[k]);
                    road.barrier.forward=Vector3.ProjectOnPlane(pts[k+1]-pts[k],Vector3.up).normalized;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(road.barrier);
                }
                for(int i=0;i<pts.Length;i++)
                {
                    var p=pts[i];
                    if(i>0)slices.Add(new HamletRoadNetwork.Segment{start=map.Surface(pts[i-1]),end=map.Surface(p),
                        width=road.width,requires=road.requires,oneWay=road.oneWay});
                    int cx=Mathf.RoundToInt(p.x*n/X),cz=Mathf.RoundToInt(p.z*n/Z);
                    int range=Mathf.CeilToInt((road.width*.5f+1)*n/Z);
                    for(int z=Math.Max(0,cz-range);z<=Math.Min(n-1,cz+range);z++)
                    for(int x=Math.Max(0,cx-range);x<=Math.Min(n-1,cx+range);x++)
                    {
                        var d=new Vector2((x+.5f)*X/n-p.x,(z+.5f)*Z/n-p.z).magnitude;
                        float t=road.width*.5f-d+Mathf.PerlinNoise(.5f*x,.5f*z)*.6f;
                        weight[z,x]=Mathf.Max(weight[z,x],Mathf.Clamp01(t)*(road.side?.74f:1));
                    }
                }
            }
            
            if(!first)Undo.RegisterCompleteObjectUndo(new Object[]{td, map.network}.Concat(td.alphamapTextures).ToArray(),"Дороги Яромира");
            map.network.segments=slices.ToArray();
            for(int z=0;z<n;z++)for(int x=0;x<n;x++)
            {
                float bank=first?Mathf.InverseLerp(2.4f,.55f,river[z,x]+Mathf.PerlinNoise(x*.11f,z*.12f)):colors[z,x,3];
                float floor=Mathf.Clamp01((Mathf.PerlinNoise(x*.019f,z*.015f)-.36f)*2);
                if(!first && weight[z,x]==0 && colors[z,x,2]==0)continue;
                if(!first && colors[z,x,0]+colors[z,x,1]>.01f)
                    floor=colors[z,x,1]/(colors[z,x,0]+colors[z,x,1]);
                float field=(1-bank)*(1-weight[z,x]);
                colors[z,x,0]=(1-floor)*field; colors[z,x,1]=floor*field;
                colors[z,x,2]=weight[z,x]*(1-bank);colors[z,x,3]=bank;
            }
            td.SetAlphamaps(0,0,colors);
            EditorUtility.SetDirty(map.network);
            EditorUtility.SetDirty(td);
        }
        static void SetupPlayer(StoryTrails map,Transform parent)
        {
            var cam=Child("Камера · Яромир",parent);
            cam.rotation=Quaternion.Euler(49,0,0);
            cam.position=map.start.position-cam.forward*52;
            var view=cam.gameObject.AddComponent<Camera>();
            view.orthographic=true;
            view.orthographicSize=11;
            view.farClipPlane=125;
            view.clearFlags=CameraClearFlags.SolidColor;
            view.backgroundColor=new Color32(68,92,79,255);
            var controller=cam.gameObject.AddComponent<HamletPrototype>();
            controller.storyMap=map;
            controller.speed=4.2f;
            map.traveler=Child("Яромир",parent);
            map.traveler.position=map.start.position;
            var hero=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MythicalWars/Art/Heroes/Yaromir_3D/Ready/Yaromir_Animated.prefab");
            var model=Spawn(hero,map.traveler,"Яромир · походка",map.start.position);
            Bounds Size()
            {
                var parts=model.GetComponentsInChildren<Renderer>();
                var bounds=parts[0].bounds;
                foreach(var r in parts)bounds.Encapsulate(r.bounds);
                return bounds;
            }
            var bounds=Size();
            model.localScale*=2f/Mathf.Max(.001f,bounds.size.y);
            var scaled=Size();
            model.position+=map.start.position-new Vector3(scaled.center.x,scaled.min.y,scaled.center.z);
            map.destination=Part(parent,"Место назначения",map.start.position,new Vector3(.65f,.055f,.65f),
                Mat("Target","FFCC51"),PrimitiveType.Cylinder);
            map.destination.gameObject.SetActive(false);
            var sun=Child("Солнце",parent);
            sun.rotation=Quaternion.Euler(49,-36,0);
            var light=sun.gameObject.AddComponent<Light>();
            light.type=LightType.Directional;
            light.shadows=LightShadows.Soft;
            light.color=new Color(1,.928f,.82f);
            light.intensity=1.5f;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.8f,.86f,.95f);
            RenderSettings.ambientEquatorColor=new Color(.63f,.63f,.62f);
            RenderSettings.ambientGroundColor=new Color(.45f,.39f,.32f);
        }
        static void Guide(Transform parent)
        {
            var m=Mat("Reference","FFFFFF","Universal Render Pipeline/Unlit");
            m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"RouteReference.png");
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssetIfDirty(m);
            var guide=Part(parent,"Схема · включить для вида сверху",new Vector3(X/2,18,Z/2),
                new Vector3(X,Z,1),m,PrimitiveType.Quad,pitch:90);
            guide.gameObject.tag="EditorOnly";
            guide.gameObject.SetActive(false);
        }
        static void WithScene(Action<Scene> work)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Сначала выйдите из Play Mode");
            var original=SceneManager.GetActiveScene();
            var scene=SceneManager.GetSceneByPath(ScenePath);
            bool already=scene.isLoaded;
            if(already && scene.isDirty)throw new InvalidOperationException("Сначала сохраните свои изменения карты");
            if(!already)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                work(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("Не удалось сохранить карту");
                Debug.Log("YAROMIR_MAP_READY "+scene.path);
            }
            finally
            {
                SceneManager.SetActiveScene(original);
                if(!already)EditorSceneManager.CloseScene(scene,true);
            }
        }
        [MenuItem("Мифические войны/Путь Яромира/Собрать пустую сцену")]
        public static void Build() => WithScene(scene=>{
            if(scene.rootCount!=0)throw new InvalidOperationException("Карта уже собрана");
            var land=Land(Child("01 · Земля"),Child("02 · Вода"));
            var roads=Child("03 · Дороги");
            var map=roads.gameObject.AddComponent<StoryTrails>();
            map.network=roads.gameObject.AddComponent<HamletRoadNetwork>();
            map.land=land;
            var bridges=Child("04 · Мосты");
            Child("05 · Поселения");
            Child("06 · Растительность");
            Layout(map,Child("07 · Квестовые точки"),bridges);
            PaintTrails(map,true);
            river=null;
            AssetDatabase.SaveAssetIfDirty(land.terrainData);
            SetupPlayer(map,Child("08 · Тестовый запуск"));
            Guide(Child("09 · Подложка"));
            Debug.Log("YAROMIR_LAYOUT "+map.trails.Length+" дорог, "+map.network.routePoints.Length+" событий");
        });
    }

    [CustomEditor(typeof(StoryTrails))]
    public sealed class StoryTrailsInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("Переместите узлы или изгибы. Концы мостов следуют за префабами. После изменения нажмите кнопку для обновления слоя грунта.",MessageType.Info);
            if(GUILayout.Button("Обновить дороги на Terrain"))YaromirMapBuilder.PaintTrails((StoryTrails)target,false);
            DrawDefaultInspector();
        }
        void OnSceneGUI()
        {
            var map=(StoryTrails)target;
            if(map.trails==null)return;
            var seen=new HashSet<Transform>();
            foreach(var road in map.trails)
            {
                Handles.color=road.side?Color.yellow:Color.green;
                Handles.DrawAAPolyLine(4,road.Samples().Select(p=>map.Surface(p)+Vector3.up*.25f).ToArray());
                foreach(var t in road.knots)
                {
                    if(!seen.Add(t) || t.parent.GetComponent<BoxCollider>())continue;
                    EditorGUI.BeginChangeCheck();
                    var p=Handles.FreeMoveHandle(t.position,HandleUtility.GetHandleSize(t.position)*.075f,Vector3.zero,Handles.SphereHandleCap);
                    if(!EditorGUI.EndChangeCheck())continue;
                    Undo.RecordObject(t,"Точка дороги");
                    t.position=map.Surface(p);
                }
            }
        }
    }
}

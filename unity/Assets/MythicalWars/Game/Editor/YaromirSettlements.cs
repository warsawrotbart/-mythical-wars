using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MythicalWars.Game.Editor
{
    public static partial class YaromirMapBuilder
    {
        static Material Timber=>Mat("Oak","785038");
        static Material Logs=>Mat("Logs","97633E");
        static Material Beam=>Mat("Heartwood","4B3227");
        static Material LightWood=>Mat("Pine","BA8953");
        static Material Stone=>Mat("Granite","77726A");
        static Material Gold=>Mat("Brass","F6C575");
        static Material Tile=>Mat("Shingles","824533");
        static Material Cloth=>Mat("Linen","DBC595");
        static Material Red=>Mat("Banner","A33525");
        static Material Blue=>Mat("Side","316C80");

        static void Bar(Transform t,Vector3 a,Vector3 b,float w,Material mat)
        {
            var bar=Part(t,"Брус",(a+b)*.5f,new Vector3(w,w,(b-a).magnitude),mat);
            bar.forward=b-a;
        }
        static void Roof(Transform t,float y,float width,float depth,Material roof)
        {
            float rise=width*.32f;
            for(int s=-1;s<=1;s+=2)
            {
                var a=new Vector3(s*width*.5f,y,0);
                var b=new Vector3(0,y+rise,0);
                for(int k=0;k<6;k++)
                {
                    var p=Vector3.Lerp(a,b,(k+.5f)/6);
                    Part(t,"Дранка",p,new Vector3((b-a).magnitude*.19f,.17f,depth),
                        k%3==0?Timber:roof,roll:-s*32.62f);
                }
                for(int z=-1;z<=1;z+=2)
                    Bar(t,a+Vector3.forward*z*depth*.5f,b+Vector3.forward*z*depth*.5f,.19f,LightWood);
            }
            Part(t,"Конёк",new Vector3(0,y+rise,0),new Vector3(.26f,.26f,depth+.56f),Beam);
            for(int i=0;i<6;i++)Part(t,"Фронтон",new Vector3(0,y+rise*i/6,0),
                new Vector3(width*(1-i/6f)*.85f,rise/6+.04f,depth-.93f),i%2==0?Timber:Logs);
        }
        static GameObject Cabin(string key,Material roof,bool forge=false) => Prefab(key,t=>{
            Part(t,"Подклеть",new Vector3(0,-.17f,0),new Vector3(5.5f,1.1f,4.7f),Stone);
            for(int i=0;i<9;i++)
                Part(t,"Венец",new Vector3(0,i*.32f+.46f,0),new Vector3(i%2==0?5.5f:5.25f,.31f,i%2==0?4.3f:4.64f),i%2==0?Logs:Timber);
            for(int s=-1;s<=1;s+=2)
            {
                Part(t,"Ставни",new Vector3(s*1.65f,1.95f,-2.36f),new Vector3(1.3f,1.19f,.17f),Beam);
                Part(t,"Слюда",new Vector3(s*1.65f,1.95f,-2.46f),new Vector3(.82f,.9f,.06f),Gold);
                for(int i=-1;i<=1;i++)Part(t,"Переплёт",new Vector3(s*1.65f+i*.41f,1.95f,-2.5f),
                    new Vector3(.075f,1.14f,.08f),Timber);
                Part(t,"Наличник",new Vector3(s*1.65f,2.54f,-2.43f),new Vector3(1.52f,.14f,.27f),LightWood);
            }
            Part(t,"Дверь",new Vector3(0,1.51f,-2.35f),new Vector3(1.33f,2.36f,.25f),Beam);
            for(int i=0;i<3;i++)Part(t,"Крыльцо",new Vector3(0,i*.16f,-3.3f+i*.32f),new Vector3(1.92f,.21f,.4f),Logs);
            Roof(t,3.05f,6.53f,5.75f,roof);
            Part(t,"Труба",new Vector3(1.48f,4,1),new Vector3(.75f,3.24f,.75f),Stone);
            Part(t,"Оголовок",new Vector3(1.48f,5.6f,1),new Vector3(.94f,.24f,.94f),Beam);
            if(forge)
            {
                Part(t,"Горн",new Vector3(-3.9f,.62f,-1),new Vector3(2.34f,1.54f,2.3f),Stone);
                Part(t,"Огонь",new Vector3(-3.9f,1.38f,-1),new Vector3(1.62f,.32f,1.58f),Mat("Embers","FF681E"));
                Part(t,"Кладка",new Vector3(-3.9f,2.1f,-.2f),new Vector3(2.4f,2.1f,.77f),Stone);
                Part(t,"Дымоход",new Vector3(-3.9f,3.99f,-.2f),new Vector3(1.1f,3.52f,1.1f),Stone);
                Part(t,"Наковальня",new Vector3(3.35f,.48f,-2),new Vector3(.75f,1,.75f),Beam);
                Part(t,"Железо",new Vector3(3.35f,1,-2),new Vector3(1.53f,.36f,.64f),Mat("Iron","3F484F"));
            }
        });
        static GameObject Tower()=>Prefab("Watchtower",t=>{
            Part(t,"Сруб",new Vector3(0,2.7f,0),new Vector3(3.65f,6.3f,3.65f),Logs);
            for(int i=0;i<10;i++)Part(t,"Обвязка",new Vector3(0,i*.57f,0),new Vector3(3.79f,.13f,3.79f),Timber);
            Part(t,"Дозорная площадка",new Vector3(0,5.55f,0),new Vector3(4.5f,1.32f,4.5f),LightWood);
            for(int i=0;i<4;i++)
            {
                var q=Quaternion.Euler(0,90*i,0);
                Part(t,"Опора",q*new Vector3(1.91f,6.6f,1.91f),new Vector3(.23f,2.45f,.23f),Beam);
                Part(t,"Бойница",q*new Vector3(0,4,-1.84f),new Vector3(.25f,.9f,.25f),Beam);
                Part(t,"Стяг",q*new Vector3(0,5.07f,-2.27f),new Vector3(1.1f,2.51f,.11f),Red,yaw:i*90);
                Part(t,"Ромб",q*new Vector3(0,5.22f,-2.34f),new Vector3(.53f,.53f,.06f),Gold,yaw:i*90,roll:45);
            }
            for(int i=0;i<9;i++)
            {
                float w=5.29f-i*.57f;
                Part(t,"Шатёр",new Vector3(0,7.49f+i*.32f,0),new Vector3(w,.4f,w),i%3==0?Beam:Tile);
            }
            Part(t,"Шпиль",new Vector3(0,10.43f,0),new Vector3(.15f,1.85f,.15f),LightWood);
            Part(t,"Знамя",new Vector3(.77f,11.02f,0),new Vector3(1.52f,.79f,.1f),Red);
        });
        static GameObject Gate()
        {
            var tower=Tower();
            return Prefab("CityGates",t=>{
                foreach(int s in new[]{-1,1})
                {
                    Spawn(tower,t,"Надвратная башня",new Vector3(0,0,s*5.25f));
                    Part(t,"Створка",new Vector3(1.65f,1.92f,s*3.03f),new Vector3(3.3f,4,.34f),Timber);
                    foreach(float y in new[]{.7f,3.1f})
                        Part(t,"Обруч",new Vector3(1.65f,y,s*3.03f),new Vector3(3.4f,.18f,.43f),Beam);
                }
            });
        }
        static GameObject Mill()=>Prefab("Windmill",t=>{
            for(int i=0;i<16;i++)
            {
                float w=5.9f-i*.135f;
                Part(t,"Сруб",new Vector3(0,i*.5f,0),new Vector3(w,.51f,w),i%3==0?Timber:Logs);
            }
            Roof(t,7.84f,5.23f,5.1f,Tile);
            Part(t,"Вал",new Vector3(0,6,-3.15f),new Vector3(.37f,.37f,2.8f),Beam);
            var rotor=Child("Крылья",t);
            rotor.localPosition=new Vector3(0,6,-4.1f);
            for(int i=0;i<4;i++)
            {
                var wing=Child("Лопасть "+(i+1),rotor);
                wing.localRotation=Quaternion.Euler(0,0,31+i*90);
                Part(wing,"Мах",new Vector3(0,2.6f,0),new Vector3(.19f,5.3f,.21f),Beam);
                Part(wing,"Полотно",new Vector3(.51f,3.43f,0),new Vector3(.91f,3.51f,.09f),Cloth);
                for(int j=0;j<=5;j++)Part(wing,"Рейка",new Vector3(.46f,1.73f+j*.68f,-.08f),new Vector3(1.1f,.085f,.12f),Timber);
            }
            Part(rotor,"Ступица",Vector3.zero,Vector3.one*.82f,LightWood,PrimitiveType.Sphere);
        });
        static GameObject Tent()=>Prefab("CampTent",t=>{
            foreach(int s in new[]{-1,1})
            {
                Part(t,"Полотнище",new Vector3(s*1.09f,1.21f,0),new Vector3(3.58f,.1f,4.85f),Cloth,roll:-s*49);
                for(int z=-1;z<=1;z+=2)
                    Bar(t,new Vector3(2.29f*s,0,z*2.47f),new Vector3(-.25f*s,2.85f,z*2.47f),.13f,Timber);
            }
            Part(t,"Конёк",new Vector3(0,2.54f,0),new Vector3(.17f,.17f,5.3f),Timber);
        });
        static void Settle(StoryTrails map,Transform parent,List<Vector3> clear)
        {
            var a=Cabin("LogCabin",Tile);
            var b=Cabin("ThatchedHouse",LightWood);
            var tent=Tent();
            var town=Child("Полоцк",parent);
            var start=Child("Бельчицы",parent);
            var road=Child("На тракте",parent);
            var side=Child("Побочная ветка",parent);
            Transform Place(GameObject prefab,Transform group,string title,float x,float y,float angle=0)
            {
                var p=map.Surface(P(x,y));
                clear.Add(p);
                return Spawn(prefab,group,title,p,angle);
            }
            Place(a,start,"Дом Яромира",229,174,14);
            Place(b,start,"Соседи",259,177,-8);
            Place(a,start,"Сруб у моста",208,201,58);
            Place(b,start,"Хлев",281,204,-60);
            var fence=Prefab("Picket",t=>{
                for(int s=-1;s<=1;s+=2)Part(t,"Кол",new Vector3(s*1.35f,.48f,0),new Vector3(.16f,1.66f,.18f),Timber);
                for(int i=0;i<2;i++)Part(t,"Жердь",new Vector3(0,.45f+i*.53f,0),new Vector3(3.12f,.15f,.12f),LightWood);
            });
            for(int i=0;i<3;i++)
            {
                Place(fence,start,"Ограда",210+9*i,219);
                Place(fence,start,"Ограда",268+9*i,222);
            }
            Place(tent,road,"Привал",463,309,14);
            var fire=Prefab("Hearth",t=>{
                for(int i=0;i<9;i++)
                {
                    var q=Quaternion.Euler(0,40*i,0);
                    Part(t,"Камень",q*Vector3.forward*.92f,new Vector3(.56f,.59f,.61f),Stone,PrimitiveType.Sphere);
                }
                for(int i=0;i<4;i++)Part(t,"Полено",new Vector3(0,.15f+i*.09f,0),new Vector3(1.34f,.15f,.19f),Beam,yaw:i*68);
            });
            Place(fire,road,"Кострище",482,318);
            Place(tent,road,"Лагерь Шиша",604,322,-30);
            Place(tent,road,"Шатёр дружины",809,317);
            Place(tent,road,"Дружина",837,320,18);
            Place(Gate(),town,"Первые ворота",872,350);
            Place(Gate(),town,"Вторые ворота",1118,353,180);
            var wall=Prefab("Palisade",t=>{
                for(int i=0;i<9;i++)
                {
                    var x=(i-4)*.43f;
                    Part(t,"Бревно",new Vector3(x,1.71f,0),new Vector3(.455f,2.38f+i%3*.045f,.455f),i%3==0?Logs:Timber,PrimitiveType.Cylinder);
                }
                for(int j=0;j<2;j++)Part(t,"Связка",new Vector3(0,1.22f+j*2.15f,0),new Vector3(3.87f,.21f,.54f),Beam);
            });
            void Wall(params Vector3[] points)
            {
                for(int i=1;i<points.Length;i++)
                {
                    var a1=points[i-1];var a2=points[i];
                    int n=Mathf.CeilToInt(Vector3.Distance(a1,a2)/3.87f);
                    for(int j=0;j<n;j++)
                    {
                        var p=map.Surface(Vector3.Lerp(a1,a2,(j+.5f)/n));
                        var w=Spawn(wall,town,"Частокол",p);
                        w.right=a2-a1;
                        w.localScale=new Vector3(Vector3.Distance(a1,a2)/(n*3.86f),1,1);
                    }
                    if(i<points.Length-1)Spawn(Tower(),town,"Дозорная башня",map.Surface(a2));
                }
            }
            Wall(P(872,332),P(896,303),P(969,279),P(1058,280),P(1108,308),P(1118,336));
            Wall(P(872,368),P(910,393),P(1055,403),P(1118,371));
            for(int i=0;i<8;i++)
                Place(i%3==1?b:a,town,"Посад "+(i+1),905+i*25,321+i%2*4,i%3*4-4);
            for(int i=0;i<6;i++)Place(i%2==1?b:a,town,"Ремесленная слобода",928+i*24,380,180);
            for(int i=0;i<4;i++)Place(b,town,"Дальний двор",961+i*29,297);
            for(int i=0;i<3;i++)Place(tent,road,"Тренировочный лагерь",1319+i*19,430,-15);
            Place(a,road,"Ополчение",1467,303);
            Place(b,road,"Караульная изба",1496,309);
            Place(b,road,"Изба Вещуньи",955,540,12);
            Place(Cabin("Forge",Stone,true),road,"Кузница",735,565,5);
            Place(tent,road,"Стоянка Варгина",510,482);
            Place(tent,road,"Вторые разбойники",205,451);
            Place(a,side,"Деревня",1472,625,12);
            Place(b,side,"Сруб",1502,624,-6);
            Place(a,side,"Амбар",1525,641,-23);
            Place(Mill(),side,"Мельница · четыре крыла",1401,742);
            Place(tent,side,"На холме",1147,676);
            var cairn=Prefab("Runestone",t=>{
                Part(t,"Обелиск",Vector3.up*1.65f,new Vector3(1.86f,4.36f,1.62f),Stone,roll:5);
                Part(t,"Знак",new Vector3(0,2.72f,-.89f),new Vector3(.82f,.82f,.12f),Gold,roll:45);
            });
            Place(cairn,road,"След дракона",319,747,65);
            for(int i=-2;i<=2;i++)Place(cairn,road,"Капище Чернобога",671+i*11,780+i*i*2,-i*14).localScale*=1.6f-.25f*Mathf.Abs(i);
            var fork=Prefab("RoadSign",t=>{
                Part(t,"Столб",Vector3.up*1.4f,new Vector3(.17f,3.2f,.17f),Beam);
                for(int s=-1;s<=1;s+=2)
                {
                    var m=s<0?LightWood:Blue;
                    Part(t,"Доска",new Vector3(s*.36f,2.2f-s*.32f,0),new Vector3(1.62f,.44f,.14f),m);
                    Part(t,"Наконечник",new Vector3(s*1.17f,2.2f-s*.32f,0),new Vector3(.32f,.32f,.13f),m,roll:45);
                }
            });
            Place(fork,road,"Лагерь и ополчение",1291,337);
            Place(fork,road,"Основной и побочный тракт",1468,504);
            for(int i=0;i<3;i++)
            {
                var chevron=map.Surface(P(1168,600+31*i))+Vector3.up*.085f;
                for(int s=-1;s<=1;s+=2)
                    Bar(side,chevron+Vector3.forward*.55f,chevron+Vector3.right*s*.85f-Vector3.forward*.35f,.16f,Red);
            }
        }

        static void Grove(StoryTrails map,Transform group,List<Vector3> clear,bool herbs)
        {
            var rng=new System.Random(herbs?834:9322);
            float Rand()=> (float)rng.NextDouble();
            string key=herbs?"Meadow":"Forest";
            var m=Mat(key,"FFFFFF","MythicalWars/HamletFoliage");
            m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Hamlet+key+".png");
            m.SetFloat("_Herb",herbs?1:0);
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssetIfDirty(m);
            var v=new List<Vector3>();var roots=new List<Vector3>();
            var uv=new List<Vector2>();var ix=new List<int>();
            var d=new float[520,314];
            foreach(var segment in map.network.segments)
            {
                var p=segment.start;
                for(int x=(int)p.x-8;x<=(int)p.x+8;x++)
                for(int z=(int)p.z-8;z<=(int)p.z+8;z++)
                {
                    var distance=Vector2.Distance(new Vector2(x,z),new Vector2(p.x,p.z));
                    d[x,z]=Mathf.Max(d[x,z],10-distance);
                }
            }
            for(int i=0;i<(herbs?49000:16500);i++)
            {
                var p=new Vector3(Rand()*X,0,Rand()*Z);
                var edge=10-d[Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z)];
                if(edge<(herbs?2.45f:5.7f))continue;
                if(p.x>271 && p.x<362 && p.z>179 && p.z<222)continue;
                if(!herbs && p.x>64 && p.x<94 && p.z>238 && p.z<261)continue;
                float field=Mathf.PerlinNoise(p.x*.054f,p.z*.059f);
                if(field+Rand()*.22f<(herbs?.47f:.566f))continue;
                p.y=map.Ground(p);
                if(p.y<map.waterLevel+.1f || clear.Any(x=>(p-x).sqrMagnitude<(herbs?12:41)))continue;
                float size=herbs?.44f+Rand()*1.14f:3.74f+Rand()*4.6f;
                if(edge<7 && !herbs)size*=.63f;
                int kind=rng.Next(6);
                float y=kind<3?.5f:0;
                float left=kind%3/3f+.003f,right=left+.327f;
                if(rng.Next(2)==0)(left,right)=(right,left);
                var a=p-Vector3.up*(size*(herbs?(kind<3?.18f:.255f):(kind<3?.05f:.085f)));
                var w=Vector3.right*(.396f*size);var h=Vector3.up*size;
                int j=v.Count;
                v.Add(a-w);v.Add(a+w);v.Add(a+w+h);v.Add(a-w+h);
                uv.Add(new Vector2(left,y+.003f));uv.Add(new Vector2(right,y+.003f));
                uv.Add(new Vector2(right,y+.497f));uv.Add(new Vector2(left,y+.497f));
                for(int k=0;k<4;k++)roots.Add(p);
                ix.AddRange(new[]{j,j+1,j+2,j+2,j+3,j});
            }
            var mesh=new Mesh{name=key,indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetUVs(1,roots);mesh.SetTriangles(ix,0);
            AssetDatabase.CreateAsset(mesh,Root+key+".asset");
            var t=Child(herbs?"Кустарник и травы":"Смешанный лес",group);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=m;
            Debug.Log("YAROMIR_PLANTS "+key+" "+v.Count/4);
        }

        static void Finish(StoryTrails map)
        {
            var scene=map.gameObject.scene;
            var roots=scene.GetRootGameObjects();
            var buildings=roots.First(g=>g.name.StartsWith("05"));
            var view=roots.First(g=>g.name.StartsWith("08")).GetComponentInChildren<Camera>();
            view.orthographicSize=11.8f;
            view.transform.rotation=Quaternion.Euler(56,0,0);
            view.transform.position=map.start.position+Vector3.up*.85f-view.transform.forward*52;
            var shader=Shader.Find("MythicalWars/Story Water");
            foreach(string k in new[]{"River","Lake","Bog"})
            {
                var m=AssetDatabase.LoadAssetAtPath<Material>(Root+k+".mat");
                var tint=m.GetColor("_BaseColor");
                m.shader=shader;
                m.SetColor("_BaseColor",tint);
                EditorUtility.SetDirty(m);
                AssetDatabase.SaveAssetIfDirty(m);
            }
            var shade=Mat("SoftShadow","FFFFFF","MythicalWars/Story Shade");
            Part(map.traveler,"Тень",Vector3.up*.075f,new Vector3(1.7f,1.3f,1),shade,PrimitiveType.Quad,pitch:90);
            foreach(var t in buildings.GetComponentsInChildren<Transform>())
            {
                if(t.name.StartsWith("Мельница"))
                {
                    t.position=map.Surface(P(1383,764));
                    t.localScale=Vector3.one*.81f;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                }
                if(t.name=="Надвратная башня")
                {
                    t.localPosition=new Vector3(0,0,Mathf.Sign(t.localPosition.z)*7.5f);
                    t.localScale=new Vector3(1,.57f,1);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                }
                if(t.name=="Створка" || t.name=="Обруч")
                {
                    var q=t.localPosition;
                    q.z=Mathf.Sign(q.z)*4.68f;
                    t.localPosition=q;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                }
                if(!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))continue;
                var source=PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                if(!source || source.name=="CityGates" || source.name=="Picket")continue;
                float size=source.name switch
                {
                    "Palisade"=>4.25f, "Hearth"=>3, "RoadSign"=>1.5f, "Runestone"=>3.4f,
                    "Watchtower"=>6.8f, "CampTent"=>7, _=>9.6f
                };
                var shadow=Part(t,"Тень",new Vector3(.3f,.11f,.12f),new Vector3(size,size*.81f,1),shade,PrimitiveType.Quad,pitch:90);
                shadow.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            }
        }
        
        [MenuItem("Мифические войны/Путь Яромира/Оформить черновой маршрут")]
        public static void Detail()=>WithScene(scene=>{
            var roots=scene.GetRootGameObjects();
            var map=roots.Select(t=>t.GetComponent<StoryTrails>()).First(t=>t);
            var houses=roots.First(t=>t.name.StartsWith("05")).transform;
            var trees=roots.First(t=>t.name.StartsWith("06")).transform;
            if(houses.childCount!=0 || trees.childCount!=0)throw new InvalidOperationException("Поселения уже собраны");
            foreach(var t in map.network.routePoints)t.GetComponent<SphereCollider>().radius=5;
            var clear=new List<Vector3>();
            Settle(map,houses,clear);
            Grove(map,trees,clear,false);
            Grove(map,trees,clear,true);
            Finish(map);
        });
    }
}

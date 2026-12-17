using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MythicalWars.Game
{
    // Use the editable road joints in the scene. Lines that cross without a shared joint are not connections.
    internal sealed class HamletWorldWalk
    {
        private const string World = "СЮЖЕТНЫЙ МИР · черновик территории";
        private const string Layout = "07 · Дороги и блоки по Miro";
        internal static readonly Vector3 Seam = new Vector3(75.4f, 0, -18.3f);
        private readonly List<Vector3> nodes = new();
        private readonly List<Edge> edges = new();
        private readonly Dictionary<Vector2Int,int> ids = new();
        private readonly List<Transform> bridges = new();
        private readonly List<Transform> water = new();
        private readonly List<Bounds> blocked = new();
        private readonly List<(Vector3 p,float radius)> plazas = new();
        private readonly List<(Vector3 p,Bounds bounds)> landmarks = new();
        private HamletRoadFinish finish; internal HamletRouteProgress Progress; private bool Allowed(Edge e) => Progress == null || Progress.Allows(e.Requires);
        private Transform[] sourceLocations;
        private readonly int seamId;
        private Bounds limits = new Bounds(new Vector3(38,0,-23),new Vector3(76,0,45));
        private struct Edge { public int A,B; public float Width,Length; public string Requires; public bool OneWay; }
        private struct Hit { public Edge Edge; public float T; public Vector3 Point; }
        private HamletWorldWalk() { seamId = Node(Seam); }

        internal static HamletWorldWalk Create(Scene scene, Transform runtime, Shader meadowShader, Texture groundTiles, bool legacyOnly = false)
        {
            if (!legacyOnly)
                foreach (var root in scene.GetRootGameObjects())
                {
                    var compact = root.GetComponentInChildren<HamletRoadNetwork>(false);
                    if (compact && compact.segments.Length > 0) return FromCompact(compact);
                }
            Transform layout = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.activeInHierarchy && root.name == World) { layout = root.transform.Find(Layout); break; }
            var paths = layout ? layout.Find("Соединённые дороги") : null;
            if (!paths || !paths.gameObject.activeInHierarchy) return null;
            var walk = new HamletWorldWalk();
            var blocks = layout.Find("Крестики Miro · здесь нет прохода");
            if (blocks)
                foreach (var c in blocks.GetComponentsInChildren<Collider>())
                    walk.blocked.Add(c.bounds);
            var terrain=layout.Find("Основание, река и озеро");
            if(terrain)
                foreach(var tile in terrain.GetComponentsInChildren<MeshRenderer>())
                    if(tile.sharedMaterial && tile.sharedMaterial.name=="water")walk.water.Add(tile.transform);
            var bridgeRoot = layout.Find("Мосты на основном пути и к ополчению");
            if (bridgeRoot)
                foreach (Transform deck in bridgeRoot)
                    if (deck.gameObject.activeInHierarchy) walk.bridges.Add(deck);
            // A manually removed start marker need not disconnect an otherwise authored route.
            var routeAnchors = new Dictionary<string,Vector3>();
            var zones=layout.parent;
            foreach(Transform group in zones)
                if(group.gameObject.activeInHierarchy && group!=layout)
                    foreach(Transform point in group)
                    {
                        var sep=point.name.IndexOf(" · ",System.StringComparison.Ordinal);
                        if(sep>0 && point.gameObject.activeInHierarchy)
                            routeAnchors.TryAdd(point.name.Substring(0,sep),Flat(point.position));
                    }
            Material seamMaterial = null;
            var anchorObjects = new List<Transform>();
            var hiddenStrips=new List<MeshRenderer>();
            Vector3? first = null;
            foreach (Transform route in paths)
            {
                if (!route.gameObject.activeInHierarchy) continue;
                hiddenStrips.AddRange(route.GetComponentsInChildren<MeshRenderer>());
                var firstJoint = route.Find("Начало");
                var separator=route.name.IndexOf(" → ",System.StringComparison.Ordinal);
                bool hasStart=firstJoint && firstJoint.gameObject.activeInHierarchy;
                Vector3 last;
                if(hasStart)last=Flat(firstJoint.position);
                else if(separator<0 || !routeAnchors.TryGetValue(route.name.Substring(0,separator),out last))continue;
                if (route.name.StartsWith("OUT →", System.StringComparison.Ordinal))
                {
                    first = last;
                    var renderer = route.Find("Полотно 1")?.GetComponent<MeshRenderer>();
                    if (renderer) seamMaterial = renderer.sharedMaterial;
                }
                var strips=new List<(int index,Transform strip)>();
                foreach(Transform child in route)
                    if(child.gameObject.activeInHierarchy&&child.name.StartsWith("Полотно ",System.StringComparison.Ordinal)
                        &&int.TryParse(child.name.Substring("Полотно ".Length),out var index))
                        strips.Add((index,child));
                strips.Sort((a,b)=>a.index.CompareTo(b.index));
                int previous=0;
                foreach(var entry in strips)
                {
                    var strip=entry.strip;
                    var joint=route.Find("Стык "+entry.index);
                    var half=strip.forward*(Mathf.Max(.1f,strip.TransformVector(Vector3.forward).magnitude-.15f)*.5f);
                    var start=last;
                    if(!hasStart && previous==0)
                    {
                        var physicalStart=Flat(strip.position-half);
                        if(Vector3.Distance(last,physicalStart)>8f || !walk.ShortDryGap(last,physicalStart) ||
                           walk.CrossesBlock(last,physicalStart))break;
                    }
                    if(entry.index!=previous+1)
                    {
                        var startJoint=route.Find("Стык "+(entry.index-1));
                        start=Flat(startJoint&&startJoint.gameObject.activeInHierarchy?startJoint.position:strip.position-half);
                        // Editable decks may replace one or more removed road strips; only connect a real crossing.
                        // Do not infer a new route across the map. Only heal a short dry gap inside this one named route,
                        // or a gap that is covered by a hand-placed bridge.
                        bool bridge=walk.BridgeBetween(last,start);
                        if((bridge||walk.ShortDryGap(last,start))&&!walk.CrossesBlock(last,start))
                            walk.Add(last,start,bridge?5.1f:(strip.TransformVector(Vector3.right).magnitude>4f?8f:5.3f));
                    }
                    var end=Flat(joint&&joint.gameObject.activeInHierarchy?joint.position:strip.position+half);
                    if(!walk.CrossesBlock(start,end))
                        walk.Add(start,end,strip.TransformVector(Vector3.right).magnitude>4f?8.0f:5.3f);
                    last=end;
                    previous=entry.index;
                }
            }
            if (!first.HasValue || walk.edges.Count == 0) return null;
            var mid = new Vector3(83.4f,0,-14.5f);
            walk.Add(Seam,mid,5.3f);
            walk.Add(mid,first.Value,5.3f);
            var valid=new HashSet<string>{"MERCHANT","BEAST","CAMP","Q015","POLOTSK","Q005","Q010","JOIN","Q020","Q040","Q070","Q060","Q120","Q130","Q030","Q050","Q080"};
            foreach(Transform group in zones)
            {
                if(!group.gameObject.activeInHierarchy || group==layout)continue;
                foreach(Transform t in group)
                {
                    var sep=t.name.IndexOf(" · ",System.StringComparison.Ordinal);
                    if(sep<0)continue;
                    var id=t.name.Substring(0,sep);
                    if(!valid.Contains(id))continue;
                    anchorObjects.Add(t);
                    var point=Flat(t.position);
                    if(id=="POLOTSK"||id=="JOIN"||id=="Q005"||id=="Q010"||id=="CAMP")
                        walk.plazas.Add((point,id=="POLOTSK"||id=="JOIN"?7f:5.7f));
                    foreach(var mr in t.GetComponentsInChildren<MeshRenderer>())
                        if(mr.bounds.size.y>.4f)walk.landmarks.Add((point,mr.bounds));
                }
            }
            walk.sourceLocations = anchorObjects.ToArray();
            if (legacyOnly) return walk;
            if(meadowShader && groundTiles)
            {
                var ribbons=new List<(Vector3,Vector3,float)>();
                foreach(var e in walk.edges)ribbons.Add((walk.nodes[e.A],walk.nodes[e.B],e.Width));
                walk.finish=new HamletRoadFinish(runtime,meadowShader,groundTiles,ribbons,walk.plazas);
                foreach(var renderer in hiddenStrips)renderer.enabled=false;
            }
            else if(seamMaterial)
            {
                walk.PaintSeam(runtime,Seam,mid,seamMaterial);
                walk.PaintSeam(runtime,mid,first.Value,seamMaterial);
            }
            return walk;
        }

        private static HamletWorldWalk FromCompact(HamletRoadNetwork network)
        {
            var walk = new HamletWorldWalk();
            foreach(var e in network.segments) walk.Add(e.start,e.end,e.width,e.requires,e.oneWay);
            foreach(var p in network.plazas) walk.plazas.Add((p.center,p.radius));
            walk.blocked.AddRange(network.closedPassages);
            foreach(var b in network.bridgeDecks) if(b && b.gameObject.activeInHierarchy) walk.bridges.Add(b);
            foreach(var t in network.locations)
                if(t && t.gameObject.activeInHierarchy)
                    foreach(var mr in t.GetComponentsInChildren<MeshRenderer>())
                        if(mr.enabled && mr.bounds.size.y>.4f) walk.landmarks.Add((Flat(t.position),mr.bounds));
            return walk;
        }

        internal bool Export(HamletRoadNetwork network)
        {
            if(edges.Count < 20 || blocked.Count == 0) return false;
            var reached = new HashSet<int>{seamId};
            for(int i=0;i<nodes.Count;i++)
                foreach(var e in edges)
                {
                    if(reached.Contains(e.A)) reached.Add(e.B);
                    if(reached.Contains(e.B)) reached.Add(e.A);
                }
            if(reached.Count != nodes.Count) return false;
            network.segments = edges.ConvertAll(e=>new HamletRoadNetwork.Segment
                {start=nodes[e.A],end=nodes[e.B],width=e.Width}).ToArray();
            network.plazas = plazas.ConvertAll(p=>new HamletRoadNetwork.Plaza
                {center=p.p,radius=p.radius}).ToArray();
            network.closedPassages = blocked.ToArray();
            network.bridgeDecks = bridges.ToArray();
            network.locations = sourceLocations;
            return true;
        }

        private void PaintSeam(Transform parent,Vector3 a,Vector3 b,Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = "Стык деревни и тракта";
            obj.transform.SetParent(parent,false);
            var col = obj.GetComponent<Collider>(); if (col) Object.Destroy(col);
            var forward = b-a;
            obj.transform.position = (a+b)*.5f+Vector3.up*.053f;
            obj.transform.rotation = Quaternion.LookRotation(forward);
            obj.transform.localScale = new Vector3(3.8f,.08f,forward.magnitude+.27f);
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private bool ShortDryGap(Vector3 a,Vector3 b)
        {
            if(Vector3.Distance(a,b)>28f)return false;
            for(int i=0;i<=12;i++)
                foreach(var surface in water)
                {
                    var q=surface.InverseTransformPoint(Vector3.Lerp(a,b,i/12f));
                    if(Mathf.Abs(q.x)<=.51f&&Mathf.Abs(q.z)<=.51f)return false;
                }
            return true;
        }
        private bool BridgeBetween(Vector3 a,Vector3 b)
        {
            if(Vector3.Distance(a,b)>25f)return false;
            foreach(var deck in bridges)
            {
                var length=deck.TransformVector(Vector3.forward).magnitude;
                var x=deck.InverseTransformPoint(a);var y=deck.InverseTransformPoint(b);
                var center=(x+y)*.5f;
                if(Mathf.Abs(center.x)<.72f&&Mathf.Abs(center.z)<.55f&&
                   Mathf.Abs(x.x)<1.02f&&Mathf.Abs(y.x)<1.02f&&
                   Mathf.Max(Mathf.Abs(x.z),Mathf.Abs(y.z))<.5f+4f/Mathf.Max(1f,length))
                    return true;
            }
            return false;
        }
        private bool CrossesBlock(Vector3 from,Vector3 to)
        {
            // A road must not silently cross an authored barrier, even if a future edit moves one onto it.
            foreach (var b in blocked)
            {
                var center=Flat(b.center); var delta=to-from;
                var q=from+delta*Mathf.Clamp01(Vector3.Dot(center-from,delta)/Mathf.Max(.0001f,delta.sqrMagnitude));
                if (Mathf.Abs(center.x-q.x)<b.extents.x+.18f && Mathf.Abs(center.z-q.z)<b.extents.z+.18f) return true;
            }
            return false;
        }
        private static Vector3 Flat(Vector3 value) { value.y=0; return value; }
        private int Node(Vector3 p)
        {
            var key=new Vector2Int(Mathf.RoundToInt(p.x*100),Mathf.RoundToInt(p.z*100));
            if (ids.TryGetValue(key,out var id)) return id;
            id=nodes.Count; ids.Add(key,id);nodes.Add(p);limits.Encapsulate(p);return id;
        }
        private void Add(Vector3 a,Vector3 b,float width,string requires=null,bool oneWay=false)
        {
            var i=Node(a);var j=Node(b);
            if(i!=j) edges.Add(new Edge{A=i,B=j,Width=width,Length=Vector3.Distance(a,b),Requires=requires,OneWay=oneWay});
        }
        private bool InsideBlock(Vector3 p)
        {
            foreach(var b in blocked)
                if(Mathf.Abs(b.center.x-p.x)<b.extents.x+.25f&&Mathf.Abs(b.center.z-p.z)<b.extents.z+.25f)return true;
            return false;
        }
        private bool Pick(Vector3 point,out Hit hit)
        {
            hit=default;var best=float.PositiveInfinity;point=Flat(point);
            if(InsideBlock(point))return false;
            foreach(var e in edges)
            {
                if(!Allowed(e))continue; var a=nodes[e.A];var delta=nodes[e.B]-a;
                var t=Mathf.Clamp01(Vector3.Dot(point-a,delta)/delta.sqrMagnitude);
                var p=a+t*delta;var distance=(point-p).sqrMagnitude;
                var reach=e.Width*.5f;
                bool inPlaza=false;
                if(distance>reach*reach)
                    foreach(var plaza in plazas)
                        if((point-plaza.p).sqrMagnitude<plaza.radius*plaza.radius&&
                            ((a-plaza.p).sqrMagnitude<.01f||(nodes[e.B]-plaza.p).sqrMagnitude<.01f))
                        {inPlaza=true;break;}
                if(distance>=best || (distance>reach*reach&&!inPlaza) || CrossesBlock(point,p))continue;
                best=distance;hit=new Hit{Edge=e,T=t,Point=p};
            }
            return !float.IsPositiveInfinity(best);
        }

        internal List<Vector3> Plan(HamletPaths hamlet,Vector3 start,Vector3 target)
        {
            if(hamlet.CanStand(start)&&hamlet.CanStand(target))return hamlet.Plan(start,target);
            var fromVillage=hamlet.CanStand(start);
            var toVillage=hamlet.CanStand(target);
            Hit from=default,to=default;
            if(!fromVillage&&!Pick(start,out from))return null;
            if(!toVillage&&!Pick(target,out to))return null;
            var path=fromVillage?hamlet.Plan(start,Seam):new List<Vector3>();
            var tail=toVillage?hamlet.Plan(Seam,target):null;
            if(path==null || (toVillage&&tail==null))return null;
            if(!fromVillage&&!toVillage&&from.Edge.A==to.Edge.A&&from.Edge.B==to.Edge.B&&(!from.Edge.OneWay||Progress==null||from.T<=to.T)&&!CrossesBlock(start,target))
            {
                bool straight=true;
                for(int i=1;i<10;i++)
                    if(!Pick(Vector3.Lerp(start,target,i/10f),out _)){straight=false;break;}
                if(straight){Append(path,Flat(target));return path;}
            }
            if(!fromVillage)Append(path,from.Point);
            var hops=Graph(fromVillage,from,toVillage,to);
            if(hops==null)return null;
            foreach(var i in hops)Append(path,nodes[i]);
            if(toVillage) { foreach(var p in tail)Append(path,p); }
            else {Append(path,to.Point);Append(path,Flat(target));}
            return path;
        }

        private static void Append(List<Vector3> result,Vector3 p)
        {
            if(result.Count==0||(result[result.Count-1]-p).sqrMagnitude>.0001f)result.Add(p);
        }
        private List<int> Graph(bool fromVillage,Hit from,bool toVillage,Hit to)
        {
            int n=nodes.Count;var distances=new float[n];var parent=new int[n];var done=new bool[n];
            for(int i=0;i<n;i++){distances[i]=float.PositiveInfinity;parent[i]=-1;}
            if(fromVillage)distances[seamId]=0;
            else {if(!from.Edge.OneWay || Progress==null || from.T<.0001f) distances[from.Edge.A]=from.Edge.Length*from.T; distances[from.Edge.B]=from.Edge.Length*(1-from.T);}
            for(int i=0;i<n;i++)
            {
                int next=-1;var best=float.PositiveInfinity;
                for(int j=0;j<n;j++)if(!done[j]&&distances[j]<best){next=j;best=distances[j];}
                if(next<0)break;
                done[next]=true;
                foreach(var e in edges)
                {
                    if(!Allowed(e))continue; int other=e.A==next?e.B:e.B==next&&(!e.OneWay||Progress==null)?e.A:-1;
                    if(other<0||done[other]||best+e.Length>=distances[other])continue;
                    distances[other]=best+e.Length;parent[other]=next;
                }
            }
            var end=toVillage?seamId:to.Edge.OneWay&&Progress!=null ? (to.T>.9999f&&distances[to.Edge.B]<distances[to.Edge.A]+to.Edge.Length ? to.Edge.B : to.Edge.A) : distances[to.Edge.A]+to.Edge.Length*to.T<=distances[to.Edge.B]+to.Edge.Length*(1-to.T)?to.Edge.A:to.Edge.B;
            if(float.IsPositiveInfinity(distances[end]))return null;
            var result=new List<int>();for(int i=end;i>=0;i=parent[i])result.Add(i);
            result.Reverse();return result;
        }

        internal bool TryLandmark(Ray ray,float floor,out Vector3 point)
        {
            point=default;bool found=false;float best=floor-.05f;
            foreach(var l in landmarks)
                if(l.bounds.IntersectRay(ray,out var dist)&&dist>=0&&dist<best)
                {best=dist;point=l.p;found=true;}
            return found;
        }
        internal void Dispose() => finish?.Dispose();
        internal bool OnRoad(Vector3 p) => Pick(p,out _);
        internal Vector3 Center(Vector3 follow)
        {
            return new Vector3(Mathf.Clamp(follow.x,6,limits.max.x+5),0,Mathf.Clamp(follow.z,limits.min.z-5,limits.max.z+5));
        }
        internal float RaisedSurface(Vector3 p)
        {
            float height=0;
            foreach(var deck in bridges)
            {
                var relative=deck.InverseTransformPoint(p);
                if(Mathf.Abs(relative.x)>.50f || Mathf.Abs(relative.z)>.50f)continue;
                var deckHeight=deck.TransformPoint(new Vector3(0,.5f,0)).y;
                height=Mathf.Max(height,deckHeight*Mathf.Clamp01((.5f-Mathf.Abs(relative.z))*9f));
            }
            return Mathf.Max(height,OnRoad(p) && p.x>=Seam.x?.14f:0);
        }
    }
}
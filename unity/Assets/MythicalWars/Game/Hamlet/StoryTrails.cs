using System;
using System.Collections.Generic;
using UnityEngine;

namespace MythicalWars.Game
{
    // Endpoints are shared transforms. Interior knots use the same spline for paint and traversal.
    public sealed class StoryTrails : MonoBehaviour
    {
        [Serializable] public sealed class Trail
        {
            public string name;
            public Transform[] knots;
            public string requires;
            public bool oneWay, side;
            public float width = 4, reach = 4;
            public Transform barrier;
            public Vector3[] Samples()
            {
                var result = new List<Vector3>();
                for (int i=0; i<knots.Length-1; i++)
                {
                    Vector3 a=knots[Mathf.Max(0,i-1)].position, b=knots[i].position,
                        c=knots[i+1].position, d=knots[Mathf.Min(knots.Length-1,i+2)].position;
                    var m=(c-a).normalized * Vector3.Distance(b,c);
                    var n=(d-b).normalized * Vector3.Distance(b,c);
                    int count=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(b,c)*2.5f));
                    for(int j=0;j<count;j++)
                    {
                        float t=(float)j/count, u=1-t;
                        result.Add(b*(1+2*t)*u*u + c*(1+2*u)*t*t + t*u*(u*m-t*n));
                    }
                }
                result.Add(knots[knots.Length-1].position);
                return result.ToArray();
            }
        }

        public Trail[] trails;
        public Terrain land;
        public Transform start, traveler, destination;
        public HamletRoadNetwork network;
        public float waterLevel=3.25f;
        public float Ground(Vector3 p) => land.SampleHeight(p)+land.transform.position.y;
        public bool OnBridge(Vector3 p, out float y)
        {
            foreach(var deck in network.bridgeDecks)
            {
                var q=deck.InverseTransformPoint(p);
                var profile=network.SurfaceFor(deck);
                if(profile!=null)
                {
                    if(Mathf.Abs(q.x)<=profile.halfWidth && q.z>=profile.start && q.z<=profile.end)
                    {
                        y=Mathf.Max(Ground(p),deck.TransformPoint(0,profile.Height(q.z),q.z).y);
                        return true;
                    }
                    continue;
                }
                if(Mathf.Abs(q.x)<=1.85f && Mathf.Abs(q.z)<=.502f)
                {
                    y=deck.position.y;
                    return true;
                }
            }
            y=0;
            return false;
        }
        public Vector3 Surface(Vector3 p)
        {
            p.y=OnBridge(p,out var y)?y:Ground(p);
            return p;
        }

        // Find the first crossing of the height field, including the raised bridge decks.
        // Works with and without Unity's optional Terrain Physics module.
        public bool TryPick(Ray ray,out Vector3 hit)
        {
            hit=default;
            var size=land.terrainData.size;
            var origin=land.transform.position;
            if(ray.direction.y>=-.001f)return false;
            float top=Mathf.Max(0,(origin.y+size.y-ray.origin.y)/ray.direction.y);
            float bottom=(origin.y-ray.origin.y)/ray.direction.y;
            for(float far=top;far<=bottom+.25f;far+=.25f)
            {
                var point=ray.GetPoint(far);
                var local=point-origin;
                if(local.x<0 || local.x>size.x || local.z<0 || local.z>size.z)continue;
                if(point.y>Surface(point).y)continue;
                float low=far-.25f,high=far;
                for(int iteration=0;iteration<10;iteration++)
                {
                    float mid=(low+high)*.5f;
                    var p=ray.GetPoint(mid);
                    if(p.y>Surface(p).y)low=mid;else high=mid;
                }
                hit=Surface(ray.GetPoint(high));
                return hit.y>waterLevel+.18f;
            }
            return false;
        }

        internal sealed class Walk
        {
            const float Step=.4f;
            readonly StoryTrails map;
            readonly int w, h;
            readonly int[] cells, parent, queue;
            readonly int[] neighbours;
            readonly int[] adjacent;
            readonly int exit;
            readonly Vector3 forward;
            int open;
            readonly bool[] access;
            HamletRouteProgress last;
            string checkpoint;

            public Walk(StoryTrails data)
            {
                map=data;
                var size=data.land.terrainData.size;
                w=Mathf.CeilToInt(size.x/Step)+1;
                h=Mathf.CeilToInt(size.z/Step)+1;
                cells=new int[w*h];
                parent=new int[w*h];
                queue=new int[w*h];
                neighbours=new[]{1,-1,w,-w,w+1,w-1,-w+1,-w-1};
                var lines=data.trails;
                if(lines.Length>31) throw new InvalidOperationException("Split the trail mask before adding more roads.");
                adjacent=new int[lines.Length];
                access=new bool[lines.Length];
                for(int i=0;i<lines.Length;i++)
                {
                    var line=lines[i];
                    var knots=line.knots;
                    var end=knots[knots.Length-1];
                    if(line.oneWay)
                    {
                        exit=1<<i;
                        forward=(end.position-knots[0].position).normalized;
                    }
                    for(int j=0;j<lines.Length;j++)
                    {
                        var other=lines[j].knots;
                        if(other[0]==knots[0] || other[0]==end ||
                            other[other.Length-1]==knots[0] || other[other.Length-1]==end)
                            adjacent[i]|=1<<j;
                    }
                    foreach(var p in line.Samples())
                        Paint(p,line.reach,1<<i);
                }
                // A riverbed is impassable even if a nearby trail overlaps it.
                for(int i=0;i<cells.Length;i++)
                {
                    if(cells[i]==0)continue;
                    var p=Point(i);
                    if(!map.OnBridge(p,out _) && map.Ground(p)<map.waterLevel+.18f)cells[i]=0;
                    foreach(var deck in map.network.bridgeDecks)
                    {
                        var local=deck.InverseTransformPoint(p);
                        if(Mathf.Abs(local.z)<.49f && Mathf.Abs(local.x)>1.78f && Mathf.Abs(local.x)<6)
                            cells[i]=0;
                    }
                }
            }
            void Paint(Vector3 p,float r,int mask)
            {
                int center=Index(p), radius=Mathf.CeilToInt(r/Step);
                for(int z=-radius;z<=radius;z++)
                for(int x=-radius;x<=radius;x++)
                {
                    int i=center+x+z*w;
                    if(i<w || i>=cells.Length-w)continue;
                    var d=Point(i)-p;
                    if(d.x*d.x+d.z*d.z<=r*r)cells[i]|=mask;
                }
            }
            int Index(Vector3 p)
            {
                var q=(p-map.land.transform.position)/Step;
                int x=Mathf.RoundToInt(q.x), z=Mathf.RoundToInt(q.z);
                return x<1 || x>=w-1 || z<1 || z>=h-1 ? -1 : z*w+x;
            }
            Vector3 Point(int i) => map.land.transform.position+new Vector3(i%w*Step,0,i/w*Step);
            public void Refresh(HamletRouteProgress progress)
            {
                if(last==progress && checkpoint==progress.Checkpoint)return;
                last=progress;
                checkpoint=progress.Checkpoint;
                open=0;
                for(int i=0;i<map.trails.Length;i++)
                {
                    var t=map.trails[i];
                    bool allowed=progress.Allows(t.requires);
                    if(allowed)open|=1<<i;
                    if(t.barrier && (access[i]!=allowed || t.barrier.gameObject.activeSelf==allowed))
                        t.barrier.gameObject.SetActive(!allowed);
                    access[i]=allowed;
                }
            }
            bool Edge(int a,int b)
            {
                int from=cells[a]&open, to=cells[b]&open;
                if(from==0 || to==0)return false;
                if((from==exit || to==exit) && Vector3.Dot(Point(b)-Point(a),forward)<-.001f)return false;
                if((from&to)!=0)return true;
                for(int k=0;from!=0;k++,from>>=1)
                    if((from&1)!=0 && (adjacent[k]&to)!=0)return true;
                return false;
            }
            bool CanStep(int a,int b)
            {
                if(!Edge(a,b))return false;
                int d=b-a;
                if(Math.Abs(d)==1 || Math.Abs(d)==w)return true;
                int side=d-Math.Sign(d)*w;
                return Edge(a,a+side) && Edge(a,b-side) && Edge(a+side,b) && Edge(b-side,b);
            }
            public bool Straight(Vector3 a,Vector3 b)
            {
                int prev=Index(a);
                if(prev<0 || (cells[prev]&open)==0)return false;
                int steps=Mathf.CeilToInt(Vector3.Distance(a,b)/(.4f*Step));
                for(int j=1;j<=steps;j++)
                {
                    var p=Vector3.Lerp(a,b,j/(float)steps);
                    int next=Index(p);
                    if(next<0 || (next!=prev && !CanStep(prev,next)))return false;
                    prev=next;
                }
                return true;
            }
            // Flood only walkable cells, then remove waypoints solely with a swept segment test.
            public List<Vector3> Plan(Vector3 a, Vector3 b)
            {
                int src=Index(a), goal=Index(b);
                if(src<0 || goal<0 || (cells[goal]&open)==0)return null;
                // A click down the hill exit from the main road must not start a long detour.
                if((cells[goal]&open)==exit && (cells[src]&exit)!=0 && Vector3.Dot(b-a,forward)<0)return null;
                if(Straight(a,b))return new List<Vector3>{b};
                Array.Clear(parent,0,parent.Length);
                int count=1;
                queue[0]=src;
                parent[src]=-1;
                for(int head=0;head<count && parent[goal]==0;head++)
                {
                    int i=queue[head];
                    foreach(int off in neighbours)
                    {
                        int n=i+off;
                        if(parent[n]!=0 || !CanStep(i,n))continue;
                        parent[n]=i;
                        queue[count++]=n;
                    }
                }
                if(parent[goal]==0)return null;
                var raw=new List<Vector3>{b};
                for(int i=goal;i!=-1;i=parent[i])raw.Add(Point(i));
                var path=new List<Vector3>();
                for(int i=raw.Count-1;i>=0;)
                {
                    if(!Straight(a,raw[i]))return null;
                    while(i>0 && Straight(a,raw[i-1]))i--;
                    a=raw[i--];
                    path.Add(map.Surface(a));
                }
                return path;
            }
        }
    }
}

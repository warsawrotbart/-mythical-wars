using System.Collections.Generic;
using UnityEngine;
using static MythicalWars.Game.HamletPaths;

namespace MythicalWars.Game
{
    // One texel per plan unit. R is distance falloff on tracks, G contact shade, B surface variation.
    internal sealed class HamletMeadow
    {
        const int W=2048, H=1024, X=256, Y=224;
        readonly Color32[] mask = new Color32[W*H];
        readonly System.Random detail = new System.Random(812);
        readonly List<Vector2> trunks = new List<Vector2>();
        readonly List<Vector2> posts = new List<Vector2>();
        public void Post(float x,float y)
        {
            Brush(x,y,11,true);
            posts.Add(new Vector2(x,y));
        }
        readonly List<Vector3> roots = new List<Vector3>();
        readonly List<Vector3> positions = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> triangles = new List<int>();
        readonly Vector3 right;
        float Sample(float a,float b) => Mathf.Lerp(a,b,(float)detail.NextDouble());
        public HamletMeadow(Vector3 cameraRight) { right = cameraRight; }

        public void Brush(float x,float y,float radius,bool shadow)
        {
            int w=Mathf.CeilToInt(radius),h=Mathf.CeilToInt(radius*.62f);
            int cx=Mathf.RoundToInt(x)+X,cy=Mathf.RoundToInt(y)+Y;
            for(int j=Mathf.Max(0,cy-h);j<=Mathf.Min(H-1,cy+h);j++)
            for(int i=Mathf.Max(0,cx-w);i<=Mathf.Min(W-1,cx+w);i++)
            {
                float dx=(float)(i-cx)/w, dy=(float)(j-cy)/h;
                float f=1-dx*dx-dy*dy;
                if(f<=0)continue;
                ref var v=ref mask[j*W+i];
                byte weight=(byte)(255*f*f);
                if(shadow) { if(v.g<weight)v.g=weight; }
                else if(v.b<weight)v.b=weight;
            }
        }

        public void Road(Vector2 a,Vector2 b,float width)
        {
            var d=b-a;
            float radius=width*.81f;
            int x0=Mathf.Max(-X,Mathf.FloorToInt(Mathf.Min(a.x,b.x)-radius));
            int x1=Mathf.Min(W-X-1,Mathf.CeilToInt(Mathf.Max(a.x,b.x)+radius));
            int y0=Mathf.Max(-Y,Mathf.FloorToInt(Mathf.Min(a.y,b.y)-radius));
            int y1=Mathf.Min(H-Y-1,Mathf.CeilToInt(Mathf.Max(a.y,b.y)+radius));
            for(int y=y0;y<=y1;y++)
            for(int x=x0;x<=x1;x++)
            {
                var p=new Vector2(x,y)-a;
                float t=Mathf.Clamp01(Vector2.Dot(d,p)/d.sqrMagnitude);
                float r=(p-d*t).magnitude/radius;
                if(r>=1)continue;
                ref var v=ref mask[(y+Y)*W+x+X];
                var weight=(byte)(255*(1-r));
                if(v.r<weight)v.r=weight;
            }
        }

        public void Tree(float x,float y,float r,bool fir)
        {
            Brush(x+10*r,y+4*r,55*r,true);
            Brush(x,y,21*r,true);
            int kind=fir?detail.Next(3):detail.Next(3,6);
            float size=r*(fir?6.15f:5.25f);
            Sprite(x,y,size,kind,kind<3?.05f:.085f);
            trunks.Add(new Vector2(x,y));
        }

        // Face the fixed camera in azimuth only, keeping each base on the ground.
        void Sprite(float x,float y,float size,int kind,float foot)
        {
            var a=At(x,y,.035f)-Vector3.up*(foot*size);
            var extent=right*(size*.396f);
            var height=Vector3.up*size;
            int k=positions.Count;
            float u=(kind%3)/3f,v=kind<3?.5f:0;
            float u0=u+.003f,u1=u+1/3f-.003f;
            if(detail.Next(2)==0)(u0,u1)=(u1,u0);
            positions.Add(a-extent);positions.Add(a+extent);
            positions.Add(a+extent+height);positions.Add(a-extent+height);
            uv.Add(new Vector2(u0,v+.003f));uv.Add(new Vector2(u1,v+.003f));
            uv.Add(new Vector2(u1,v+.497f));uv.Add(new Vector2(u0,v+.497f));
            for(int j=0;j<4;j++)roots.Add(At(x,y));
            triangles.Add(k);triangles.Add(k+1);triangles.Add(k+2);
            triangles.Add(k+2);triangles.Add(k+3);triangles.Add(k);
        }

        void Herb(float x,float y,float size,int kind)
        {
            if(x< -250||x>1780||y< -210||y>790||Mathf.Abs(x-River(y))<75)return;
            int i=(Mathf.RoundToInt(y)+Y)*W+Mathf.RoundToInt(x)+X;
            if(mask[i].r>58)return;
            Sprite(x,y,size,kind,kind<3?.18f:.255f);
            Brush(x,y,size*5,true);
        }

        Mesh Batch(Transform root,Material mat,string name)
        {
            var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.SetVertices(positions);mesh.SetUVs(0,uv);mesh.SetUVs(1,roots);
            mesh.SetTriangles(triangles,0);
            var go=new GameObject(name);
            go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=mat;
            positions.Clear();uv.Clear();roots.Clear();triangles.Clear();
            return mesh;
        }

        public Texture2D Build(Transform root,List<Mesh> meshes,Material terrain,Material trees,Material herbs)
        {
            meshes.Add(Batch(root,trees,"Деревья"));
            foreach(var p in posts)
            {
                if(detail.Next(3)==0)continue;
                for(int j=0;j<4;j++)
                    Herb(p.x+Sample(-10,10),p.y+Sample(-6,6),Sample(.58f,1.08f),detail.Next(6));
            }
            foreach(var p in trunks)
                for(int n=0;n<7;n++) Herb(p.x+Sample(-30,30),p.y+Sample(-19,19),Sample(.85f,1.84f),detail.Next(3,6));
            for(int i=0;i<855;i++)
            {
                float x=Sample(-90,1630), y=Sample(-110,690);
                float density=Mathf.PerlinNoise(x*.012f,y*.018f);
                if(density<.45f)continue;
                int kind=detail.Next(12);
                if(kind>5)kind%=2;
                int count=detail.Next(6,16);
                float radius=Sample(8,27);
                for(int j=0;j<count;j++)
                    Herb(x+Sample(-radius,radius),y+Sample(-7,7),Sample(.50f,kind>=3?1.48f:1.32f),j%3==0?1:kind);
            }
            meshes.Add(Batch(root,herbs,"Подлесок и травы"));
            var tex=new Texture2D(W,H,TextureFormat.RGBA32,false,true)
                {name="Пути и тени",wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels32(mask);
            tex.Apply(false,true);
            terrain.SetTexture("_Trails",tex);
            var floor=new HamletMesh();
            floor.Quad(At(-1100,-580),At(2650,-580),At(2650,1200),At(-1100,1200),0xffffff);
            meshes.Add(floor.Attach(root,terrain,"Луг и дороги"));
            return tex;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using static MythicalWars.Game.HamletPaths;

namespace MythicalWars.Game
{
    internal sealed class HamletMesh
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> indices = new List<int>();
        readonly Dictionary<int,Color> palette = new Dictionary<int, Color>();

        Color Tint(int rgb,float shade)
        {
            if (!palette.TryGetValue(rgb,out var c))
            {
                c = new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
                if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear;
                palette.Add(rgb,c);
            }
            return c*shade;
        }
        void Face(Vector3 a,Vector3 b,Vector3 c,int color,float shade=1)
        {
            int k=vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            var col = (Color32)Tint(color,shade);
            colors.Add(col); colors.Add(col); colors.Add(col);
            indices.Add(k); indices.Add(k+1); indices.Add(k+2);
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color,float shade=1)
        {
            Face(a,b,c,color,shade); Face(a,c,d,color,shade);
        }
        public void Box(float x,float y,float z,float w,float d,float h,int color)
        {
            var a=At(x-w/2,y-d/2,z); var b=At(x+w/2,y-d/2,z);
            var c=At(x+w/2,y+d/2,z); var e=At(x-w/2,y+d/2,z);
            var u=Vector3.up*h;
            Quad(a+u,b+u,c+u,e+u,color,1.12f);
            Quad(a,b,b+u,a+u,color,.58f);
            Quad(b,c,c+u,b+u,color,.56f);
            Quad(c,e,e+u,c+u,color,.84f);
            Quad(e,a,a+u,e+u,color,.94f);
        }
        public void Cone(float x,float y,float z,float radius,float height,int color,int count=9,float squash=1)
        {
            var center=At(x,y,z);
            for(int i=0;i<count;i++)
            {
                float a=i*2*Mathf.PI/count, b=(i+1)*2*Mathf.PI/count;
                Vector3 Edge(float t)=>center+new Vector3(Mathf.Cos(t),0,Mathf.Sin(t)*squash)*radius;
                Face(Edge(a),Edge(b),center+Vector3.up*height,color,
                    height==0 ? 1 : .79f-.29f*Mathf.Cos(a)+.11f*Mathf.Sin(3*a));
            }
        }
        public void Roof(float x,float y,float z,float w,float d,float h,int color)
        {
            var a=At(x-w/2,y-d/2,z); var b=At(x+w/2,y-d/2,z);
            var c=At(x+w/2,y+d/2,z); var e=At(x-w/2,y+d/2,z);
            var l=At(x-w*.40f,y,z+h); var r=At(x+w*.40f,y,z+h);
            Quad(a,b,r,l,color,.62f); Quad(e,c,r,l,color);
            Face(a,e,l,color,1.15f); Face(b,c,r,color,.72f);
            Box(x,y,z+h,w*.86f,2,.09f,0x684934);
        }
        public Mesh Attach(Transform root,Material material,string name)
        {
            var mesh=new Mesh {name=name, indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(indices,0);
            var go=new GameObject(name);
            go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=material;
            return mesh;
        }
    }
}

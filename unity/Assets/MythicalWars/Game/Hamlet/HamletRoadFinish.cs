using System.Collections.Generic;
using UnityEngine;

namespace MythicalWars.Game
{
    // One world-aligned mask paints natural shoulders using the same atlas as the village.
    internal sealed class HamletRoadFinish
    {
        private const int Size=1280;
        private readonly Material field,road;
        private readonly Texture2D mask;
        private readonly Mesh floorMesh,roadMesh;
        internal GameObject RoadObject { get; private set; }

        internal HamletRoadFinish(Transform parent,Shader shader,Texture atlas,
            List<(Vector3 a,Vector3 b,float width)> lines,List<(Vector3 p,float radius)> plazas, bool bakeOnly=false)
        {
            var bounds=new Bounds(new Vector3(185,0,100),new Vector3(290,0,515));
            foreach(var l in lines){bounds.Encapsulate(l.a);bounds.Encapsulate(l.b);}
            var minX=bounds.min.x;var minZ=bounds.min.z;
            var spanX=bounds.size.x;var spanZ=bounds.size.z;
            var pixels=new Color32[Size*Size];
            void Stamp(Vector3 a,Vector3 b,float radius)
            {
                var ax=a.x;var az=a.z;var bx=b.x;var bz=b.z;
                int lx=Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(ax,bx)-radius-minX)*Size/spanX),0,Size-1);
                int hx=Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(ax,bx)+radius-minX)*Size/spanX),0,Size-1);
                int lz=Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(az,bz)-radius-minZ)*Size/spanZ),0,Size-1);
                int hz=Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(az,bz)+radius-minZ)*Size/spanZ),0,Size-1);
                var dx=bx-ax;var dz=bz-az;var len=Mathf.Max(.0001f,dx*dx+dz*dz);
                for(int z=lz;z<=hz;z++)
                for(int x=lx;x<=hx;x++)
                {
                    float wx=minX+(x+.5f)*spanX/Size,wz=minZ+(z+.5f)*spanZ/Size;
                    float t=Mathf.Clamp01(((wx-ax)*dx+(wz-az)*dz)/len);
                    float px=wx-ax-t*dx,pz=wz-az-t*dz;
                    float dist=Mathf.Sqrt(px*px+pz*pz);
                    float shoulders=Mathf.PerlinNoise(wx*.19f,wz*.19f)*.38f;
                    byte red=(byte)Mathf.RoundToInt(255*Mathf.Clamp01((radius+shoulders-dist)/1.12f));
                    int index=z*Size+x;
                    if(red>pixels[index].r)pixels[index]=new Color32(red,0,0,255);
                }
            }
            foreach(var l in lines) Stamp(l.a,l.b,l.width*.5f+.31f);
            foreach(var p in plazas) Stamp(p.p,p.p,p.radius+.20f);
            mask=new Texture2D(Size,Size,TextureFormat.RGBA32,false,true)
            {name="Проходимая полоса · грунт",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            mask.SetPixels32(pixels);mask.Apply(false,!bakeOnly);
            Material Build(float mode)
            {
                var m=new Material(shader){mainTexture=atlas};
                m.SetTexture("_Trails",mask);
                m.SetVector("_TrailUV",new Vector4(1/spanX,1/spanZ,-minX/spanX,-minZ/spanZ));
                m.SetFloat("_RoadPreview",mode);
                return m;
            }
            if(!bakeOnly) field=Build(1);
            road=Build(2);road.renderQueue=2990;
            Mesh Sheet(string name,Material material,float x0,float y)
            {
                var obj=new GameObject(name);obj.transform.SetParent(parent,false);
                var mesh=new Mesh{name=name};
                mesh.vertices=new[]{new Vector3(x0,y,minZ),new Vector3(bounds.max.x,y,minZ),
                    new Vector3(bounds.max.x,y,bounds.max.z),new Vector3(x0,y,bounds.max.z)};
                mesh.triangles=new[]{0,2,1,0,3,2};mesh.RecalculateBounds();
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                obj.AddComponent<MeshRenderer>().sharedMaterial=material;
                if(material==road) RoadObject=obj;
                return mesh;
            }
            if(!bakeOnly) floorMesh=Sheet("Луг и обочины новой карты",field,HamletWorldWalk.Seam.x,.007f);
            roadMesh=Sheet("Тракт · грунт, колеи и мягкие края",road,HamletWorldWalk.Seam.x,.130f);
        }

        internal void Dispose()
        {
            Object.Destroy(field);Object.Destroy(road);Object.Destroy(mask);
            Object.Destroy(floorMesh);Object.Destroy(roadMesh);
        }
    }
}
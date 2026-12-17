using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MythicalWars.Game
{
    // One orbit per map instance. Does not move the boot camera or the UI canvas.
    internal sealed class StoryCamera
    {
        const float DefaultPitch=53f, DefaultDistance=53f;
        const float MinPitch=24f, MaxPitch=84f, MinDistance=7f, MaxDistance=80f;
        readonly Camera view;
        readonly Transform rig;
        readonly StoryTrails map;
        readonly List<Renderer> foliage=new();
        readonly List<(Bounds bounds, Renderer[] parts)> buildings=new();
        readonly MaterialPropertyBlock block=new();
        static readonly int Traveler=Shader.PropertyToID("_Traveler");
        static readonly int Orbit=Shader.PropertyToID("_Orbit");
        float targetPitch=DefaultPitch, targetYaw, targetDistance=DefaultDistance;
        float pitch=DefaultPitch, yaw, distance=DefaultDistance;
        bool dragging;
        Vector3 lastFocus, lastPosition;
        bool placed;
        readonly List<Renderer> hidden=new();

        internal StoryCamera(Camera camera, StoryTrails trails)
        {
            view=camera;
            rig=view.transform;
            map=trails;
            view.orthographic=false;
            view.fieldOfView=32f;
            view.nearClipPlane=.1f;
            view.farClipPlane=180f;
            foreach(var root in map.gameObject.scene.GetRootGameObjects())
            {
                if(root.name.StartsWith("06 · "))
                    foliage.AddRange(root.GetComponentsInChildren<MeshRenderer>());
                if(!root.name.StartsWith("05 · "))continue;
                foreach(Transform group in root.transform)
                foreach(Transform prop in group)
                {
                    var parts=prop.GetComponentsInChildren<MeshRenderer>();
                    if(parts.Length==0)continue;
                    var bounds=parts[0].bounds;
                    foreach(var part in parts)bounds.Encapsulate(part.bounds);
                    if(bounds.size.y>2.7f)buildings.Add((bounds,parts));
                }
            }
        }

        internal Quaternion Heading=>Quaternion.Euler(0,yaw,0);
        internal void InputStep(float dt, bool overUi)
        {
            var mouse=Mouse.current;
            if(mouse!=null)
            {
                if(mouse.rightButton.wasPressedThisFrame)dragging=!overUi;
                if(!mouse.rightButton.isPressed)dragging=false;
                if(dragging)
                {
                    var delta=mouse.delta.ReadValue();
                    targetYaw=Mathf.Repeat(targetYaw+delta.x*.24f,360f);
                    targetPitch=Mathf.Clamp(targetPitch-delta.y*.19f,MinPitch,MaxPitch);
                }
                if(!overUi)
                {
                    float wheel=mouse.scroll.ReadValue().y;
                    if(Mathf.Abs(wheel)>10)wheel/=120f;
                    float increment=targetDistance*.11f;
                    targetDistance=Mathf.Clamp(targetDistance-wheel*increment,MinDistance,MaxDistance);
                }
            }
            if((Keyboard.current?.homeKey.wasPressedThisFrame??false) ||
                (mouse!=null && mouse.middleButton.wasPressedThisFrame))
            {
                targetYaw=0;
                targetPitch=DefaultPitch;
                targetDistance=DefaultDistance;
            }
            float t=1-Mathf.Exp(-16*dt);
            pitch=Mathf.Lerp(pitch,targetPitch,t);
            yaw=Mathf.LerpAngle(yaw,targetYaw,t);
            distance=Mathf.Lerp(distance,targetDistance,t);
        }

        internal void Place(Vector3 focus, Vector3 hero)
        {
            var rotation=Quaternion.Euler(pitch,yaw,0);
            var center=focus+Vector3.up*.85f;
            var pos=center-rotation*Vector3.forward*distance;
            // Keep the ground inside the frame even when looking outward near a boundary.
            Vector3 min=Vector3.zero,max=Vector3.zero;
            float half=Mathf.Tan(view.fieldOfView*.5f*Mathf.Deg2Rad);
            for(int i=0;i<4;i++)
            {
                var ray=rotation*new Vector3((i%2*2-1)*half*view.aspect,(i/2*2-1)*half,1);
                if(ray.y>=-.025f)continue;
                var edge=pos+ray*Mathf.Min(distance*3f,(focus.y-pos.y)/ray.y)-focus;
                min=Vector3.Min(min,edge);
                max=Vector3.Max(max,edge);
            }
            var origin=map.land.transform.position;
            var size=map.land.terrainData.size;
            float ClampAxis(float p,float start,float end) =>
                start<=end ? Mathf.Clamp(Mathf.Clamp(p,start,end)-p,-distance*.18f,distance*.18f) : 0f;
            pos.x+=ClampAxis(focus.x,origin.x-min.x+1,origin.x+size.x-max.x-1);
            pos.z+=ClampAxis(focus.z,origin.z-min.z+1,origin.z+size.z-max.z-1);
            if(pos.x>=origin.x && pos.x<=origin.x+size.x && pos.z>=origin.z && pos.z<=origin.z+size.z)
                pos.y=Mathf.Max(pos.y,map.Surface(pos).y+1.05f);
            rig.SetPositionAndRotation(pos,Quaternion.LookRotation(center-pos));

            var chest=hero+Vector3.up;
            block.SetVector(Traveler,new Vector4(chest.x,chest.y,chest.z,1));
            block.SetFloat(Orbit,1);
            foreach(var tree in foliage)tree.SetPropertyBlock(block);
            if(placed && (lastFocus-hero).sqrMagnitude<.0025f && (lastPosition-pos).sqrMagnitude<.0025f)return;
            lastFocus=hero; lastPosition=pos; placed=true;
            // Hide only the parts between the camera and the traveler, never the entire settlement.
            var sight=new Ray(chest,(pos-chest).normalized);
            float sightLength=Vector3.Distance(chest,pos);
            foreach(var part in hidden)part.forceRenderingOff=false;
            hidden.Clear();
            foreach(var building in buildings)
            {
                var bounds=building.bounds;
                bounds.Expand(1.4f);
                if(!bounds.IntersectRay(sight,out float hit) || hit>=sightLength)continue;
                foreach(var part in building.parts)
                {
                    var box=part.bounds;
                    box.Expand(.68f);
                    if(!box.IntersectRay(sight,out float depth) || depth>=sightLength)continue;
                    part.forceRenderingOff=true;
                    hidden.Add(part);
                }
            }
        }
    }
}

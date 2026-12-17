using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MythicalWars.Game
{
    [DisallowMultipleComponent]
    public sealed class HamletRoadNetwork : MonoBehaviour
    {
        [Serializable] public struct Segment
        {
            public Vector3 start, end;
            [Min(0.1f)] public float width; public string requires; public bool oneWay;
        }
        [Serializable] public struct Plaza
        {
            public Vector3 center;
            [Min(0.1f)] public float radius;
        }

        public Segment[] segments = Array.Empty<Segment>();
        public Transform[] routePoints = Array.Empty<Transform>(); public Plaza[] plazas = Array.Empty<Plaza>();
        public Bounds[] closedPassages = Array.Empty<Bounds>();
        public Transform[] bridgeDecks = Array.Empty<Transform>();
        [Serializable] public sealed class BridgeSurface
        {
            public Transform deck;
            [Min(.05f)] public float halfWidth = 1.75f;
            public float start = -.5f, end = .5f;
            public float[] heights = Array.Empty<float>();

            public float Height(float z)
            {
                float sample = Mathf.InverseLerp(start,end,z)*(heights.Length-1);
                int i = Mathf.Min(Mathf.FloorToInt(sample),heights.Length-2);
                return Mathf.Lerp(heights[i],heights[i+1],sample-i);
            }
        }
        public BridgeSurface[] bridgeSurfaces = Array.Empty<BridgeSurface>();

        public BridgeSurface SurfaceFor(Transform deck)
        {
            foreach(var surface in bridgeSurfaces)
                if(surface!=null && surface.deck==deck && surface.heights.Length>=2) return surface;
            return null;
        }
        public Transform[] locations = Array.Empty<Transform>();

#if UNITY_EDITOR
        public static bool ReadLegacyLayout(Scene scene, HamletRoadNetwork destination)
        {
            var walk = HamletWorldWalk.Create(scene, null, null, null, true);
            return walk != null && walk.Export(destination);
        }

        public GameObject BuildRoadPreview(Transform parent, Shader shader, Texture atlas)
        {
            var lines = new System.Collections.Generic.List<(Vector3,Vector3,float)>();
            var yards = new System.Collections.Generic.List<(Vector3,float)>();
            foreach (var e in segments) lines.Add((e.start,e.end,e.width));
            foreach (var p in plazas) yards.Add((p.center,p.radius));
            return new HamletRoadFinish(parent,shader,atlas,lines,yards,true).RoadObject;
        }
#endif
    }
}

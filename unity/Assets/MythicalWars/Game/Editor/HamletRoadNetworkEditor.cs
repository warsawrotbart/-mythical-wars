using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Game.Editor
{
    [CustomEditor(typeof(HamletRoadNetwork))]
    internal sealed class HamletRoadNetworkEditor : UnityEditor.Editor
    {
        bool editing;
        public override void OnInspectorGUI()
        {
            var n=(HamletRoadNetwork)target;
            EditorGUILayout.HelpBox("Тракт редактируется одной сеткой. Потяните точку в Scene, затем нажмите «Обновить поверхность». Общие точки развилки двигаются вместе.",MessageType.Info);
            editing=GUILayout.Toggle(editing,"Показать контрольные точки тракта","Button");
            if(GUILayout.Button("Обновить поверхность тракта")) Rebuild(n);
            DrawDefaultInspector();
        }

        void OnSceneGUI()
        {
            if(!editing)return;
            var n=(HamletRoadNetwork)target;
            var points=n.segments.SelectMany(e=>new[]{e.start,e.end}).Distinct().ToArray();
            foreach(var p in points)
            {
                var pos=p+Vector3.up*.23f;
                var size=HandleUtility.GetHandleSize(pos)*.065f;
                EditorGUI.BeginChangeCheck();
                var moved=Handles.Slider2D(pos,Vector3.up,Vector3.right,Vector3.forward,size,Handles.SphereHandleCap,new Vector2(.25f,.25f))-Vector3.up*.23f;
                if(!EditorGUI.EndChangeCheck())continue;
                Undo.RecordObject(n,"Move route point");
                for(int i=0;i<n.segments.Length;i++)
                {
                    if((n.segments[i].start-p).sqrMagnitude<.0001f) n.segments[i].start=moved;
                    if((n.segments[i].end-p).sqrMagnitude<.0001f) n.segments[i].end=moved;
                }
                for(int i=0;i<n.plazas.Length;i++)
                    if((n.plazas[i].center-p).sqrMagnitude<.0001f)n.plazas[i].center=moved;
                EditorUtility.SetDirty(n);
            }
        }

        static void Rebuild(HamletRoadNetwork n)
        {
            var mf=n.GetComponent<MeshFilter>(); var mr=n.GetComponent<MeshRenderer>();
            if(!mf || !mr || !mf.sharedMesh || !mr.sharedMaterial)return;
            var material=mr.sharedMaterial;
            var texture=material.GetTexture("_Trails");
            if(!texture || !material.mainTexture)return;
            var preview=n.BuildRoadPreview(null,material.shader,material.mainTexture);
            var newMesh=preview.GetComponent<MeshFilter>().sharedMesh;
            var newMaterial=preview.GetComponent<MeshRenderer>().sharedMaterial;
            var newMask=newMaterial.GetTexture("_Trails");
            Undo.RecordObjects(new Object[]{texture,mf.sharedMesh,material},"Update route surface");
            EditorUtility.CopySerialized(newMask,texture);
            EditorUtility.CopySerialized(newMesh,mf.sharedMesh);
            material.SetVector("_TrailUV",newMaterial.GetVector("_TrailUV"));
            EditorUtility.SetDirty(texture); EditorUtility.SetDirty(mf.sharedMesh); EditorUtility.SetDirty(material);
            DestroyImmediate(newMesh); DestroyImmediate(newMaterial); DestroyImmediate(newMask); DestroyImmediate(preview);
            AssetDatabase.SaveAssets();
        }
    }
}

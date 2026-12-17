using System.Collections;
using System.Linq;

using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MythicalWars.Game.Tests
{
    public sealed class YaromirRouteTests
    {
        const string MapPath="Assets/MythicalWars/Scenes/Belchitsy_Prototype.unity";
        [UnityTest]
        public IEnumerator RoadChecks()
        {
            yield return new EnterPlayMode();
            if(SceneManager.GetActiveScene().path!=MapPath)
            {
                // Let the menu finish its animation before releasing the start scene.
                yield return new WaitForSecondsRealtime(2);
                yield return SceneManager.LoadSceneAsync(MapPath,LoadSceneMode.Single);
            }
            CheckBoth();
            yield return new ExitPlayMode();
        }

        [MenuItem("Мифические войны/Путь Яромира/Проверить маршрут в Play Mode")]
        public static void CheckBoth()
        {
            Assert.That(Application.isPlaying);
            var controller=Object.FindFirstObjectByType<HamletPrototype>();
            Assert.IsNotNull(controller);
            Run(controller,true,true);
            Run(controller,false,false);
            Debug.Log("ROUTE_OK both orders, two bridges, side trip, reverse denied, final gate, free movement");
        }
        static void Run(HamletPrototype controller,bool campFirst,bool side)
        {
            var map=controller.storyMap;
            var progress=new HamletRouteProgress(false,false);
            controller.ConfigureRoute(progress,null);
            controller.ResetWalk();
            Assert.AreEqual(2,map.network.bridgeDecks.Length);
            var view=controller.GetComponent<Camera>();
            foreach(var surface in new[]{map.start,map.network.bridgeDecks[0],map.network.bridgeDecks[1]})
            {
                var surfacePoint=map.Surface(surface.position);
                var ray=view.ScreenPointToRay(view.WorldToScreenPoint(surfacePoint));
                Assert.IsTrue(map.TryPick(ray,out var hit),
                    "Ground click missed "+surface.name);
                Assert.Less(Vector3.Distance(hit,surfacePoint),.2f,surface.name);
            }
            Assert.AreEqual(4,map.land.terrainData.terrainLayers.Length);
            Assert.AreEqual(15,map.network.routePoints.Length);
            Assert.IsFalse(map.network.routePoints.Any(t=>t.name.StartsWith("MERCHANT ")));
            Transform Point(string id)=>map.network.locations.Single(t=>t.name.StartsWith(id+" · "));
            float seconds=0;
            void Denied(string id)=>Assert.IsFalse(controller.Go(Point(id).position),"Unexpected access "+id+" from "+controller.Position);
            void Walk(Vector3 dest,string label)
            {
                Assert.IsTrue(controller.Go(dest),"Unreachable "+label+" from "+controller.Position+" to "+dest);
                for(int i=0;i<3200 && controller.Moving;i++)
                {
                    controller.Tick(.075f);
                    seconds+=.075f;
                    Assert.Greater(controller.Position.y,map.waterLevel,"Wet feet at "+controller.Position);
                }
                Assert.Less(Vector3.Distance(controller.Position,dest),.22f,label);
            }
            void Visit(string id,bool mark=true)
            {
                Walk(Point(id).position,id);
                if(!mark)return;
                Assert.AreEqual(Point(id),controller.NearRoutePoint(),"No trigger "+id);
                progress.Complete(id);
            }
            Denied("Q015");
            var start=controller.Position;
            controller.Steer(Vector3.right,7);
            Assert.That(controller.Position.x-start.x,Is.InRange(2f,6f),"Free walk must stop at edge");
            Walk(map.Surface(start+Vector3.left*1.35f),"Free click");
            var bridge=map.network.bridgeDecks[0];
            var nearBank=map.Surface(bridge.TransformPoint(0,0,-.48f));
            var farBank=map.Surface(bridge.TransformPoint(0,0,.48f));
            var crest=map.Surface(bridge.position);
            Assert.Greater(crest.y,Mathf.Max(nearBank.y,farBank.y)+.35f,"Walk surface must follow the arched boards");
            Walk(nearBank,"Bridge approach");
            Walk(farBank,"Bridge forward");
            Walk(nearBank,"Bridge reverse");
            Assert.IsFalse(controller.Go(bridge.TransformPoint(3,0,0)),"Water beside bridge must stay blocked");
            Walk(crest,"North bridge");
            float before=controller.Position.x;
            controller.Steer(Vector3.right,3);
            Assert.Less(controller.Position.x-before,2.4f);
            Visit("BEAST");Denied("Q015");Visit("CAMP");Visit("Q015");
            Denied("GATE_IN");Visit("Q000");Visit("GATE_IN",false);Visit("GATE_OUT",false);
            Walk(map.network.bridgeDecks[1].position,"East bridge");
            Visit("SPLIT",false);
            Visit(campFirst?"Q010":"Q005");
            Denied("UNLOCK");Denied("Q030");Denied("Q040");
            var at=controller.Position;
            controller.Steer((Point("UNLOCK").position-at).normalized,30);
            Assert.Less(Vector3.Distance(controller.Position,at),6);
            Visit(campFirst?"Q005":"Q010");
            Visit("UNLOCK",false);
            if(side)
            {
                Denied("Q050");Visit("Q030");Denied("Q080");Visit("Q050");
                Visit("Q080",false);
                var middle=map.Surface((Point("Q080").position+Point("JOIN").position)*.5f);
                Assert.IsFalse(controller.Go(middle));
                progress.Complete("Q080");
                Walk(middle,"Exit");
                if(controller.Go(middle+Vector3.back*4))
                {
                    controller.Tick(.4f);
                    Assert.Greater(controller.Position.z,middle.z,"Cannot walk backwards on the exit");
                }
                Visit("JOIN",false);
                var join=controller.Position;
                Assert.IsFalse(controller.Go(middle),"Short exit cannot be entered from the road");
                controller.Steer(Vector3.back,12);
                Assert.Less(Vector3.Distance(join,controller.Position),5);
                // Returning by the long road is legal. The short reverse segment is not.
                Assert.IsFalse(map.trails.Last().barrier.gameObject.activeSelf);
            }
            else Visit("JOIN",false);
            Denied("Q020");Visit("Q040");Visit("Q020");Visit("Q070");Visit("Q060");
            Denied("Q130");Visit("Q120");Visit("Q130");
            Assert.Less(seconds,600);
            Debug.Log($"ROUTE_TIME first={(campFirst?"Q010":"Q005")} optional={side} seconds={seconds:F1}");
        }
    }
}

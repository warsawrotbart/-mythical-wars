using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static MythicalWars.Game.HamletPaths;

namespace MythicalWars.Game
{
    [RequireComponent(typeof(Camera))]
    public sealed class HamletPrototype : MonoBehaviour
    {
        public StoryTrails storyMap;
        StoryTrails.Walk walk;
        StoryCamera storyCamera;
        Animator walker;
        bool standalone;
        SkinnedMeshRenderer travelerSkin;
        bool fitted;
        Vector3 facing;
        float walkRate, groundSpeed;
        const float MapWalkSpeed=1.8f;
        public bool useGroundedGait;
        GroundedGait groundedGait;
        YaromirStoryMotion storyMotion;
        internal void CelebrateRoute() => storyMotion?.Cheer();
        [Min(.1f)] public float walkStrideSpeed=1.65f;
        public Shader surface;
        public Shader meadowShader, foliageShader;
        public Texture2D groundTiles, forest, meadowPlants;
        Material soil, trees, herbs;
        Texture2D trailMask;
        [Range(1.5f,6)] public float speed = 3.6f;
        internal readonly HamletPaths paths = new HamletPaths();
        internal static readonly Vector3 StartPoint = At(896,223);
        internal Vector3 Position { get; private set; }
        internal bool HasStoryRoute => route && route.routePoints.Length > 0;
        internal bool Moving => path != null && waypoint < path.Count;
        readonly List<Mesh> meshes = new List<Mesh>();
        Camera view;
        HamletRoadNetwork route;
        System.Action routeChanged;
        Transform previousPoint;
        HamletRouteProgress progress;
        internal void ConfigureRoute(HamletRouteProgress state, System.Action changed)
        {
            progress=state; routeChanged=changed;
            standalone=false;
            walk?.Refresh(state);
            if(worldWalk!=null) worldWalk.Progress=state;
            if(route && !string.IsNullOrEmpty(state.Checkpoint))
            {
                foreach(var t in route.routePoints)
                    if(t && t.name.StartsWith(state.Checkpoint+" · ",System.StringComparison.Ordinal))
                    { Position=follow=storyMap ? storyMap.Surface(t.position) : new Vector3(t.position.x,0,t.position.z); Place(); break; }
            }
        }
        internal Transform NearRoutePoint()
        {
            if(!route || Moving)return null;
            Transform best=null;float distance=storyMap ? float.PositiveInfinity : 10.25f;
            foreach(var t in route.routePoints)
            {
                if(!t)continue;
                var delta=t.position-Position;
                var d=delta.x*delta.x+delta.z*delta.z;
                if(storyMap && t.TryGetComponent<SphereCollider>(out var zone) && d>zone.radius*zone.radius)continue;
                if(d<distance){best=t;distance=d;}
            }
            return best;
        }
        HamletWorldWalk worldWalk;
        MeshRenderer worldForest;
        MaterialPropertyBlock worldForestProperties;
        Material ground, actor;
        Transform scene, body, left, right, marker;
        List<Vector3> path;
        int waypoint;
        float stride, markUntil;
        Vector3 follow, velocity;
        static readonly int Traveler = Shader.PropertyToID("_Traveler");

        void Awake()
        {
            view=GetComponent<Camera>();
            view.orthographic=true;
            if(storyMap)
            {
                route=storyMap.network;
                storyCamera=new StoryCamera(view,storyMap);
                body=storyMap.traveler;
                walker=body.GetComponentInChildren<Animator>();
                travelerSkin=body.GetComponentInChildren<SkinnedMeshRenderer>();
                storyMotion=YaromirStoryMotion.TryCreate(body,walker);
                if(storyMotion!=null)
                {
                    walker=storyMotion.Animator;
                    travelerSkin=walker.GetComponentInChildren<SkinnedMeshRenderer>();
                    FitBootSoles();
                }
                else if(walker)
                {
                    walker.applyRootMotion=false;
                    walker.speed=0;
                    if(useGroundedGait && walker.isHuman && walker.avatar && walker.avatar.isValid)
                    {
                        FitBootSoles();
                        groundedGait=new GroundedGait(walker,body);
                        walker.enabled=false;
                    }
                }
                marker=storyMap.destination;
                walk=new StoryTrails.Walk(storyMap);
                progress=new HamletRouteProgress(false,false);
                standalone=true;
                walk.Refresh(progress);
                ResetWalk();
                return;
            }
            view.orthographicSize=7.2f;
            view.nearClipPlane=.1f;
            view.farClipPlane=110;
            view.clearFlags=CameraClearFlags.SolidColor;
            view.backgroundColor=new Color32(52,82,69,255);
            transform.rotation=Quaternion.Euler(38,28,0);
            scene=new GameObject("Хутор").transform; UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(scene.gameObject,gameObject.scene);
            ground=new Material(surface);
            actor=new Material(surface);
            soil=new Material(meadowShader){mainTexture=groundTiles};
            trees=new Material(foliageShader){mainTexture=forest};
            herbs=new Material(foliageShader){mainTexture=meadowPlants};
            herbs.SetFloat("_Herb",1);
            var meadow=new HamletMeadow(transform.right);
            meshes.Add(new HamletLayout(paths,meadow).Build(scene,ground));
            trailMask=meadow.Build(scene,meshes,soil,trees,herbs);
            body=Child("Яромир",scene);
            var torso=new HamletMesh();
            torso.Cone(0,0,.50f,.46f,.94f,0x195063,10,.78f);
            torso.Box(0,0,1.08f,12,5,.31f,0x215d69);
            torso.Box(0,0,1.39f,7,4,.34f,0xc08b64);
            torso.Box(0,1,1.64f,8,5,.17f,0x502f21);
            torso.Box(0,2,1.46f,8,2,.19f,0x502f21);
            torso.Box(0,0,1.29f,13,6,.10f,0x933c29);
            for(int i=-1;i<=1;i+=2)
            {
                torso.Box(i*6,0,.84f,3,3,.44f,0x543d2f);
                torso.Box(i*6,0,.77f,3,3,.11f,0xbd8660);
            }
            meshes.Add(torso.Attach(body,actor,"Cloak"));
            var shield=Child("Shield",body);
            shield.localPosition=new Vector3(0,1,-.33f);
            shield.localRotation=Quaternion.Euler(-90,0,0);
            var disc=new HamletMesh();
            disc.Cone(0,0,0,.355f,.03f,0xc3a470,16);
            disc.Cone(0,0,.034f,.31f,.035f,0x674428,16);
            disc.Cone(0,0,.08f,.095f,.04f,0xc3a470);
            meshes.Add(disc.Attach(shield,actor,"Oak"));
            Transform Leg(float side)
            {
                var joint=Child("Step",body);
                joint.localPosition=new Vector3(side*.126f,.62f,0);
                var leg=new HamletMesh();
                leg.Box(0,0,-.52f,3.8f,2.4f,.55f,0x49332b);
                leg.Box(0,-.65f,-.60f,4,4,.16f,0x35261e);
                meshes.Add(leg.Attach(joint,actor,"Boot"));
                return joint;
            }
            left=Leg(-1); right=Leg(1);
            var shade=new HamletMesh();
            shade.Cone(0,0,0,.41f,0,0x484731,12,.73f);
            meshes.Add(shade.Attach(body,actor,"Shadow"));
            marker=Child("Destination",scene);
            var mark=new HamletMesh();
            mark.Cone(0,0,0,.25f,.055f,0xffdb82,8);
            meshes.Add(mark.Attach(marker,actor,"Point"));
            worldWalk=HamletWorldWalk.Create(gameObject.scene,scene,meadowShader,groundTiles);
            foreach(var root in gameObject.scene.GetRootGameObjects())
            {
                var road=root.GetComponentInChildren<HamletRoadNetwork>(); if(road)route=road;
                if(!road || !road.transform.parent)continue;
                var forestObject=road.transform.parent.Find("Лес");
                if(!forestObject || !forestObject.TryGetComponent(out worldForest))continue;
                if(worldForest.sharedMaterial && worldForest.sharedMaterial.shader==foliageShader)
                    worldForestProperties=new MaterialPropertyBlock();
                break;
            }
            ResetWalk();
        }
        static Transform Child(string name,Transform parent)
        {
            var child=new GameObject(name).transform;
            child.SetParent(parent,false);
            return child;
        }
        internal void ResetWalk()
        {
            Position=follow=storyMap ? storyMap.Surface(storyMap.start.position) : StartPoint;
            path=null;
            velocity=Vector3.zero;
            body.rotation=Quaternion.Euler(0,118,0);
            facing=body.forward;
            walkRate=groundSpeed=0;
            groundedGait?.Reset();
            storyMotion?.Reset();
            if(walker && storyMotion==null)walker.speed=0;
            marker.gameObject.SetActive(false);
            Place();
        }
        internal bool Go(Vector3 point)
        {
            walk?.Refresh(progress);
            var next=storyMap ? walk.Plan(Position,storyMap.Surface(point)) : worldWalk == null ? paths.Plan(Position,point) : worldWalk.Plan(paths,Position,point);
            if(next==null)
            {
                if(storyMap){path=null;marker.gameObject.SetActive(false);}
                return false;
            }
            path=next;
            waypoint=0;
            marker.position=(next.Count>0?next[next.Count-1]:point)+Vector3.up*.21f;
            marker.gameObject.SetActive(true);
            markUntil=Time.unscaledTime+1.4f;
            return true;
        }
        void Update()
        {
            if(storyMap)
            {
                walk.Refresh(progress);
                bool overUi=UnityEngine.EventSystems.EventSystem.current?.IsPointerOverGameObject() ?? false;
                storyCamera.InputStep(Time.unscaledDeltaTime,overUi);
                var keys=Keyboard.current;
                var dir=Vector3.zero;
                if(keys!=null)
                {
                    if(keys.aKey.isPressed || keys.leftArrowKey.isPressed)dir.x--;
                    if(keys.dKey.isPressed || keys.rightArrowKey.isPressed)dir.x++;
                    if(keys.sKey.isPressed || keys.downArrowKey.isPressed)dir.z--;
                    if(keys.wKey.isPressed || keys.upArrowKey.isPressed)dir.z++;
                    if(standalone && keys.eKey.wasPressedThisFrame) MarkLocal();
                    if(standalone && keys.rKey.wasPressedThisFrame)
                    {
                        progress=new HamletRouteProgress(false,false);
                        walk.Refresh(progress);
                        ResetWalk();
                    }
                }
                var mouse=Mouse.current;
                bool sprint=storyMotion!=null && keys!=null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed);
                float pace=sprint ? 3.2f : Mathf.Min(speed,MapWalkSpeed);
                groundSpeed=Mathf.MoveTowards(groundSpeed,dir!=Vector3.zero || Moving ? pace : 0f,5.5f*Time.deltaTime);
                if(dir!=Vector3.zero)Steer(storyCamera.Heading*dir,Time.deltaTime,groundSpeed);
                else if(mouse!=null && mouse.leftButton.wasPressedThisFrame && !overUi && !mouse.rightButton.isPressed)
                {
                    var screen=mouse.position.ReadValue();
                    if(!standalone || screen.y<Screen.height-90 || screen.x>510)
                    {
                        var ray=view.ScreenPointToRay(screen);
                        if(storyMap.TryPick(ray,out var hit))Go(hit);
                    }
                }
                Tick(Time.deltaTime,groundSpeed);
                if(routeChanged!=null)
                {
                    var nearby=NearRoutePoint();
                    if(nearby!=previousPoint){previousPoint=nearby;routeChanged();}
                }
                return;
            }
            if(progress==null && Keyboard.current!=null && Keyboard.current.rKey.wasPressedThisFrame) ResetWalk();
            var pointer=Pointer.current;
            if(pointer!=null && pointer.press.wasPressedThisFrame && !(UnityEngine.EventSystems.EventSystem.current?.IsPointerOverGameObject() ?? false))
            {
                var ray=view.ScreenPointToRay(pointer.position.ReadValue());
                if(new Plane(Vector3.up,0).Raycast(ray,out var distance)) Go(worldWalk!=null && worldWalk.TryLandmark(ray,distance,out var anchor) ? anchor : ray.GetPoint(distance));
            }
            Tick(Time.deltaTime); if(routeChanged != null) { var at=NearRoutePoint(); if(at!=previousPoint){previousPoint=at;routeChanged();} }
        }
        internal void Steer(Vector3 direction,float dt,float? runtimeSpeed=null)
        {
            path=null;
            float leftToGo=(runtimeSpeed??speed)*dt;
            var step=direction.normalized;
            while(leftToGo>0)
            {
                float distance=Mathf.Min(.12f,leftToGo);
                var d=step*distance;
                if(!walk.Straight(Position,Position+d))
                {
                    if(d.x!=0 && walk.Straight(Position,Position+Vector3.right*d.x))d.z=0;
                    else if(d.z!=0 && walk.Straight(Position,Position+Vector3.forward*d.z))d.x=0;
                    else break;
                }
                Position=storyMap.Surface(Position+d);
                facing=d;
                leftToGo-=distance;
            }
        }
        void MarkLocal()
        {
            var t=NearRoutePoint();
            if(t && standalone && !progress.Has(t.name.Split(' ')[0]))
            { progress.Complete(t.name.Split(' ')[0]); walk.Refresh(progress); CelebrateRoute(); }
        }
        void OnGUI()
        {
            if(!storyMap || !standalone || !enabled)return;
            foreach(var point in route.routePoints)
            {
                if(!point || (point.position-Position).sqrMagnitude>280)continue;
                var screen=view.WorldToScreenPoint(point.position+Vector3.up*2.7f+Vector3.forward*2.35f);
                if(screen.z<0 || screen.y>Screen.height-90 || screen.y<28)continue;
                var name=point.name;
                GUI.Box(new Rect(screen.x-107,Screen.height-screen.y-26,214,24),
                    name.Substring(name.IndexOf(" · ",System.StringComparison.Ordinal)+3));
            }
            var t=NearRoutePoint();
            GUI.Box(new Rect(12,12,488,70),"ТЕСТ КАРТЫ    •    WASD / клик по земле    •    R — сначала");
            string label=t ? t.name.Substring(t.name.IndexOf(" · ",System.StringComparison.Ordinal)+3) : "";
            if(t && !progress.Has(t.name.Split(' ')[0]))
            {
                if(GUI.Button(new Rect(22,40,468,32),"E   ·   "+label+"   —   отметить пройденным")) MarkLocal();
            }
            else GUI.Label(new Rect(28,42,455,28),t ? label+"   ✓" : "Подойдите к указателю события. Прогресс не сохраняется.");
        }
        internal void Tick(float dt,float? runtimeSpeed=null)
        {
            float remaining=(runtimeSpeed??speed)*dt;
            while(Moving && remaining>0)
            {
                var delta=path[waypoint]-Position;
                if(storyMap)delta.y=0;
                if(delta.sqrMagnitude<.000001f){waypoint++;continue;}
                var step=Mathf.Min(remaining,delta.magnitude);
                if(storyMap)
                {
                    facing=delta;
                    Position=storyMap.Surface(Position+delta*(step/delta.magnitude));
                    if(step>=delta.magnitude-.00001f)waypoint++;
                }
                else
                {
                    body.rotation=Quaternion.LookRotation(delta);
                    Position=Vector3.MoveTowards(Position,path[waypoint],step);
                    if(Position==path[waypoint])waypoint++;
                }
                stride+=step*4.8f;
                remaining-=step;
            }
            if(storyMap)
            {
                var travel=Position-body.position;
                travel.y=0;
                float actual=dt>0 ? travel.magnitude/dt : 0;
                if(facing.sqrMagnitude>.00001f)
                    body.rotation=Quaternion.RotateTowards(body.rotation,Quaternion.LookRotation(facing),420f*dt);
                if(walker && storyMotion==null)
                {
                    float target=actual>.03f ? Mathf.Clamp(actual/walkStrideSpeed,.45f,2.4f) : 0f;
                    walkRate=Mathf.MoveTowards(walkRate,target,10f*dt);
                    walker.speed=walkRate;
                }
                Position=storyMap.Surface(Position);
                if(!Moving || Time.unscaledTime>markUntil)marker.gameObject.SetActive(false);
                follow=Vector3.SmoothDamp(follow,Position,ref velocity,.13f,Mathf.Infinity,dt);
                Place();
                groundedGait?.Step(travel.magnitude,dt,storyMap);
                storyMotion?.Tick(travel.magnitude,dt);
                return;
            }
            float swing=Moving?Mathf.Sin(stride)*27:0;
            left.localRotation=Quaternion.Euler(swing,0,0);
            right.localRotation=Quaternion.Euler(-swing,0,0);
            if(!Moving||Time.unscaledTime>markUntil) marker.gameObject.SetActive(false);
            follow=Vector3.SmoothDamp(follow,Position,ref velocity,.14f,Mathf.Infinity,dt);
            Place();
        }
        void Place()
        {
            if(storyMap)
            {
                body.position=Position;
                storyCamera.Place(follow,Position);
                return;
            }
            float y=-Position.z*12.32f, x=Position.x*20;
            bool onDeck=(x>=1094&&x<=1286&&y>297&&y<351)||(x>=1084&&x<=1181&&y>=143&&y<=169);
            body.position=Position+Vector3.up*Mathf.Max(onDeck?.17f:.048f,worldWalk?.RaisedSurface(Position)??0);
            var p=body.position+Vector3.up*.90f;
            var focus=new Vector4(p.x,p.y,p.z,1);
            ground.SetVector(Traveler,focus);
            trees.SetVector(Traveler,focus);
            herbs.SetVector(Traveler,focus);
            if(worldForest && worldForestProperties!=null)
            {
                worldForest.GetPropertyBlock(worldForestProperties);
                worldForestProperties.SetVector(Traveler,focus);
                worldForest.SetPropertyBlock(worldForestProperties);
            }
            // Leave a margin outside the walkable area so the hero stays visible at the edges.
            Vector3 center=new Vector3(Mathf.Clamp(follow.x,6,70.8f),0,
                Mathf.Clamp(follow.z,-41,-6));
            if(worldWalk!=null) center=Vector3.Lerp(center,worldWalk.Center(follow),Mathf.InverseLerp(70.8f,76f,follow.x));
            transform.position=center-transform.forward*52;
        }
        // Fit the rendered soles, not the FBX pivot or the oversized skinned bounds.
        void FitBootSoles()
        {
            if(!travelerSkin || !travelerSkin.sharedMesh || walker.transform==body)return;
            Transform FindFoot(HumanBodyBones bone,string label)
            {
                if(walker.isHuman)return walker.GetBoneTransform(bone);
                foreach(var joint in walker.GetComponentsInChildren<Transform>())
                    if(joint.name==label)return joint;
                return null;
            }
            var leftFoot=FindFoot(HumanBodyBones.LeftFoot,"Left_Foot");
            var rightFoot=FindFoot(HumanBodyBones.RightFoot,"Right_Foot");
            if(!leftFoot || !rightFoot)return;

            var posed=new Mesh();
            try
            {
                travelerSkin.BakeMesh(posed);
                var l=body.InverseTransformPoint(leftFoot.position);
                var r=body.InverseTransformPoint(rightFoot.position);
                var toTraveler=body.worldToLocalMatrix*travelerSkin.localToWorldMatrix;
                float sole=float.PositiveInfinity;
                foreach(var vertex in posed.vertices)
                {
                    var q=toTraveler.MultiplyPoint3x4(vertex);
                    var dl=q-l;
                    var dr=q-r;
                    if(dl.x*dl.x+dl.z*dl.z<.09f || dr.x*dr.x+dr.z*dr.z<.09f)
                        sole=Mathf.Min(sole,q.y);
                }
                if(float.IsInfinity(sole) || float.IsNaN(sole) || Mathf.Abs(sole)>.55f)return;
                walker.transform.position+=body.TransformVector(Vector3.up*(.018f-sole));
            }
            finally { Destroy(posed); }
        }

        void LateUpdate()
        {
            // The imported humanoid clip shifts the pelvis vertically on its first evaluation.
            // Keep the correction on this instance and preserve the gait's vertical movement.
            if(!storyMap || storyMotion!=null || groundedGait!=null || fitted || !travelerSkin || !walker || !walker.isInitialized)return;
            var bounds=travelerSkin.bounds;
            if(bounds.center.y-body.position.y<3)return;
            walker.transform.position+=Vector3.up*(body.position.y+.02f-bounds.min.y);
            fitted=true;
        }
        void OnDestroy()
        {
            storyMotion?.Dispose();
            if(scene) Destroy(scene.gameObject);
            foreach(var mesh in meshes) if(mesh) Destroy(mesh);
            if(ground) Destroy(ground);
            if(actor) Destroy(actor);
            if(herbs) Destroy(herbs);
            if(trees) Destroy(trees);
            if(soil) Destroy(soil);
            if(trailMask) Destroy(trailMask);
            worldWalk?.Dispose();
        }

        // Grounded, in-place gait for the map rig. The imported retargeted take
        // changes its root height and barely translates its feet on this avatar.
        sealed class GroundedGait
        {
            readonly Transform root, hips;
            readonly Vector3 hipHome;
            readonly LegPose leftLeg, rightLeg;
            readonly Transform leftArm, rightArm, leftElbow, rightElbow;
            readonly Quaternion leftArmHome,rightArmHome,leftElbowHome,rightElbowHome;
            readonly float stepLength;
            const float Stance=.62f;
            float phase, blend;

            public GroundedGait(Animator rig, Transform root)
            {
                this.root=root;
                hips=rig.GetBoneTransform(HumanBodyBones.Hips);
                hipHome=hips.localPosition;
                leftLeg=new LegPose(rig,root,HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot);
                rightLeg=new LegPose(rig,root,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot);
                stepLength=Mathf.Clamp(leftLeg.Length*.76f,.46f,.68f);
                leftArm=rig.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                rightArm=rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
                leftElbow=rig.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                rightElbow=rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
                leftArmHome=leftArm.localRotation; rightArmHome=rightArm.localRotation;
                leftElbowHome=leftElbow.localRotation; rightElbowHome=rightElbow.localRotation;
            }

            public void Reset() { phase=0; blend=0; }

            public void Step(float travel,float dt,StoryTrails map)
            {
                float measured=dt>0 ? travel/dt : 0f;
                blend=Mathf.MoveTowards(blend,Mathf.Clamp01(measured/.45f),6f*dt);
                phase=Mathf.Repeat(phase+travel/(stepLength*2),1);
                // Bend slightly at rest so both legs have room to reach the deck on slopes.
                hips.localPosition=hipHome;
                hips.position+=Vector3.up*(-.045f-.018f*blend-.018f*blend*Mathf.Cos(phase*Mathf.PI*4));
                Solve(leftLeg,phase,map);
                Solve(rightLeg,Mathf.Repeat(phase+.5f,1),map);
                float swing=.16f*blend*Mathf.Cos(phase*2*Mathf.PI);
                Arm(leftArm,leftElbow,leftArmHome,leftElbowHome,-1,swing);
                Arm(rightArm,rightElbow,rightArmHome,rightElbowHome,1,-swing);
            }

            void Arm(Transform arm,Transform elbow,Quaternion armHome,Quaternion elbowHome,int side,float swing)
            {
                arm.localRotation=armHome; elbow.localRotation=elbowHome;
                var direction=root.TransformDirection(new Vector3(side*.22f,-1,swing));
                arm.rotation=Quaternion.FromToRotation(elbow.position-arm.position,direction)*arm.rotation;
                if(elbow.childCount==0)return;
                var forearm=root.TransformDirection(new Vector3(side*.11f,-1,swing+.23f));
                elbow.rotation=Quaternion.FromToRotation(elbow.GetChild(0).position-elbow.position,forearm)*elbow.rotation;
            }

            void Solve(LegPose leg,float p,StoryTrails map)
            {
                bool swing=p>=Stance;
                float t=swing?(p-Stance)/(1f-Stance):p/Stance;
                float forward=swing?Mathf.SmoothStep(-.5f,.5f,t):.5f-t;
                // The planted foot moves backwards in local space exactly as the body moves forward.
                var target=root.TransformPoint(leg.Home)+root.forward*(stepLength*2f*Stance*forward*blend);
                float plane=map.Surface(target).y;
                // Don't pull a foot under the bridge when its toe happens to cross the rail.
                target.y+=Mathf.Clamp(plane-root.position.y,-.18f,.18f);
                if(swing)target.y+=.13f*blend*Mathf.Sin(t*Mathf.PI);
                leg.Solve(target,root.forward);
            }

            sealed class LegPose
            {
                public readonly Vector3 Home;
                readonly Transform thigh,shin,foot;
                readonly Quaternion thighHome,shinHome,footHome;
                readonly float upper,lower;
                public float Length=>upper+lower;

                public LegPose(Animator a,Transform root,HumanBodyBones h,HumanBodyBones k,HumanBodyBones f)
                {
                    thigh=a.GetBoneTransform(h); shin=a.GetBoneTransform(k); foot=a.GetBoneTransform(f);
                    thighHome=thigh.localRotation; shinHome=shin.localRotation;
                    footHome=Quaternion.Inverse(root.rotation)*foot.rotation;
                    Home=root.InverseTransformPoint(foot.position);
                    upper=Vector3.Distance(thigh.position,shin.position);
                    lower=Vector3.Distance(shin.position,foot.position);
                }

                public void Solve(Vector3 target,Vector3 forward)
                {
                    thigh.localRotation=thighHome; shin.localRotation=shinHome;
                    Vector3 delta=target-thigh.position;
                    float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(upper-lower)+.005f,upper+lower-.005f);
                    Vector3 axis=delta.normalized, knee=Vector3.ProjectOnPlane(forward,axis).normalized;
                    float along=(upper*upper-lower*lower+distance*distance)/(2*distance);
                    var bend=axis*along+knee*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
                    thigh.rotation=Quaternion.FromToRotation(shin.position-thigh.position,bend)*thigh.rotation;
                    shin.rotation=Quaternion.FromToRotation(foot.position-shin.position,thigh.position+axis*distance-shin.position)*shin.rotation;
                    foot.rotation=Quaternion.LookRotation(forward)*footHome;
                }
            }
        }
    }
}

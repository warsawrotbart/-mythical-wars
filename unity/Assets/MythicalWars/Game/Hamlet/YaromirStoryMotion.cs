using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace MythicalWars.Game
{
    // Pathfinding owns movement and ground height. The recovered FBX only supplies poses.
    internal sealed class YaromirStoryMotion : IDisposable
    {
        const string Resource = "Story/YaromirMotion/Yaromir_4_Animations";
        static readonly string[] Names = { "wait.001", "walk.001", "run.001", "cheer.001" };
        readonly PlayableGraph graph;
        readonly AnimationMixerPlayable mixer;
        readonly AnimationClipPlayable[] plays = new AnimationClipPlayable[4];
        readonly AnimationClip[] clips;
        readonly float[] weights = { 1, 0, 0, 0 };
        float idleTime, stridePhase, cheerLeft;
        internal Animator Animator { get; }

        internal static YaromirStoryMotion TryCreate(Transform traveler, Animator backup)
        {
            var model = Resources.Load<GameObject>(Resource);
            if (!model || !backup || backup.transform == traveler) return null;
            var available = Resources.LoadAll<AnimationClip>(Resource);
            var clips = Array.ConvertAll(Names, name => Array.Find(available, clip => clip.name == name));
            if (Array.Exists(clips, clip => !clip || clip.length <= 0)) return null;

            var visual = UnityEngine.Object.Instantiate(model, traveler, false);
            visual.name = "Yaromir - recovered motion";
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, backup.transform.localRotation);
            visual.transform.localScale = backup.transform.localScale;
            if (!visual.GetComponentInChildren<SkinnedMeshRenderer>())
            {
                UnityEngine.Object.Destroy(visual);
                return null;
            }
            var anim = visual.GetComponent<Animator>();
            if (!anim) anim = visual.AddComponent<Animator>();
            anim.runtimeAnimatorController = null;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var motion = new YaromirStoryMotion(anim, clips);
            backup.gameObject.SetActive(false);
            return motion;
        }

        YaromirStoryMotion(Animator animator, AnimationClip[] clips)
        {
            Animator = animator;
            this.clips = clips;
            graph = PlayableGraph.Create("Yaromir map poses");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, clips.Length);
            for (int i = 0; i < clips.Length; i++)
            {
                plays[i] = AnimationClipPlayable.Create(graph, clips[i]);
                plays[i].SetApplyFootIK(false);
                plays[i].SetSpeed(0);
                graph.Connect(plays[i], 0, mixer, i);
                mixer.SetInputWeight(i, weights[i]);
            }
            var output = AnimationPlayableOutput.Create(graph, "Yaromir", animator);
            output.SetSourcePlayable(mixer);
            graph.Play();
            graph.Evaluate(0);
        }

        internal void Cheer() => cheerLeft = clips[3].length;
        internal void Reset()
        {
            cheerLeft = idleTime = stridePhase = 0;
            weights[0] = 1;
            for (int i = 1; i < weights.Length; i++) weights[i] = 0;
            Tick(0, 0);
        }

        internal void Tick(float distance, float dt)
        {
            float speed = dt > 0 ? distance / dt : 0;
            if (speed > .1f) cheerLeft = 0;
            else cheerLeft = Mathf.Max(0, cheerLeft - dt);
            float run = Mathf.InverseLerp(1.95f, 3.2f, speed);
            float moving = Mathf.InverseLerp(.03f, .65f, speed);
            float t = 1 - Mathf.Exp(-dt * 13);
            float cycleDistance = Mathf.Lerp(1.7f, 2.45f, run);
            stridePhase = Mathf.Repeat(stridePhase + distance / cycleDistance, 1);
            idleTime = Mathf.Repeat(idleTime + dt, clips[0].length);
            plays[0].SetTime(idleTime);
            plays[1].SetTime(stridePhase * clips[1].length);
            plays[2].SetTime(stridePhase * clips[2].length);
            if (cheerLeft > 0) plays[3].SetTime(clips[3].length - cheerLeft);
            float sum = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                float target = cheerLeft > 0 ? (i == 3 ? 1f : 0f)
                    : i == 0 ? 1-moving : i == 1 ? moving*(1-run) : i == 2 ? moving*run : 0;
                weights[i] = Mathf.Lerp(weights[i], target, t);
                sum += weights[i];
            }
            for (int i = 0; i < weights.Length; i++) mixer.SetInputWeight(i, weights[i] / sum);
            graph.Evaluate(0);
        }

        public void Dispose()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}


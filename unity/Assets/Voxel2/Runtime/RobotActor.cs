using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Voxel2
{
    // Plays a robot's shipped Animator controller, or one of its FBX clips directly through a playable.
    // Locomotion parameters found in every controller: Walk (bool), WalkSpeed (float), Attack (trigger).
    public class RobotActor : MonoBehaviour
    {
        public const string WalkParam = "Walk", SpeedParam = "WalkSpeed", AttackParam = "Attack";

        public Animator Animator;
        public RobotEntry Entry;
        public bool ClipMode { get; private set; }
        public int ClipIndex { get; private set; } = -1;
        PlayableGraph graph;
        AnimationClipPlayable cp;
        bool hasWalk, hasSpeed, hasAttack, paramsRead;
        public bool WalkRequested { get; private set; }
        public float SpeedRequested { get; private set; } = 1f;
        public bool GraphValid => graph.IsValid();

        public void Init(RobotEntry e)
        {
            Entry = e;
            Animator = GetComponentInChildren<Animator>();
            if (Animator == null) Animator = gameObject.AddComponent<Animator>();
            Animator.applyRootMotion = false;
            PlayController();
        }

        public void PlayController()
        {
            DestroyGraph();
            ClipMode = false; ClipIndex = -1;
            Animator.runtimeAnimatorController = Entry.controller;
            if (Entry.controller != null && !paramsRead && Animator.isActiveAndEnabled)   // read once, while active
            {
                paramsRead = true;
                foreach (var p in Animator.parameters)
                {
                    if (p.name == WalkParam) hasWalk = true;
                    else if (p.name == SpeedParam) hasSpeed = true;
                    else if (p.name == AttackParam) hasAttack = true;
                }
            }
        }

        public void PlayClip(int index)
        {
            if (index < 0 || index >= Entry.clips.Length) return;
            DestroyGraph();
            Animator.runtimeAnimatorController = null;
            graph = PlayableGraph.Create("Voxel2Clip");
            var output = AnimationPlayableOutput.Create(graph, "clip", Animator);
            cp = AnimationClipPlayable.Create(graph, Entry.clips[index]);
            output.SetSourcePlayable(cp);
            graph.Play();
            ClipMode = true; ClipIndex = index;
        }

        public void SetLocomotion(bool walk, float speedMultiplier)
        {
            if (ClipMode || Animator == null) return;
            WalkRequested = walk; SpeedRequested = speedMultiplier;
            if (hasWalk) Animator.SetBool(WalkParam, walk);
            if (hasSpeed) Animator.SetFloat(SpeedParam, speedMultiplier);
        }

        // The controller's rest values (Walk false, WalkSpeed 1). Call while the object is active.
        public void RestLocomotion() { SetLocomotion(false, 1f); }

        public void Attack() { if (!ClipMode && hasAttack) Animator.SetTrigger(AttackParam); }

        void Update()
        {
            if (ClipMode && graph.IsValid() && cp.IsValid() && cp.GetTime() >= Entry.clips[ClipIndex].length) cp.SetTime(0);
        }

        void DestroyGraph() { if (graph.IsValid()) graph.Destroy(); }
        public void Release() { DestroyGraph(); ClipMode = false; ClipIndex = -1; }
        void OnEnable() { if (Entry != null && Animator != null && Animator.runtimeAnimatorController == null) PlayController(); }
        void OnDisable() { DestroyGraph(); if (ClipMode) { ClipMode = false; ClipIndex = -1; } }
        void OnDestroy() { DestroyGraph(); }
    }
}

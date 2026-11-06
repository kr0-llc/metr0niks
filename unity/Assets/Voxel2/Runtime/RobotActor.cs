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
        public readonly OneShot Shot = new OneShot();
        bool oneShot, controllerShot;
        string[] clipNames = new string[0];
        public string[] ClipNames => clipNames;
        public int[] ClipOrder { get; private set; } = new int[0];
        public int JumpClip { get; private set; } = -1;
        public ActionState State => Shot.State;
        PlayableGraph graph;
        AnimationClipPlayable cp;
        bool hasWalk, hasSpeed, hasAttack, paramsRead;
        public bool WalkRequested { get; private set; }
        public float SpeedRequested { get; private set; } = 1f;
        public bool GraphValid => graph.IsValid();

        public void Init(RobotEntry e)
        {
            Entry = e;
            clipNames = new string[e.clips.Length];
            for (int i = 0; i < clipNames.Length; i++) clipNames[i] = e.clips[i] != null ? e.clips[i].name : "";
            ClipOrder = ClipLayout.Order(clipNames);
            JumpClip = ClipLayout.Find(clipNames, "Jump");
            Animator = GetComponentInChildren<Animator>();
            if (Animator == null) Animator = gameObject.AddComponent<Animator>();
            Animator.applyRootMotion = false;
            PlayController();
        }

        public void PlayController()
        {
            if (!oneShot) Shot.Reset();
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
            oneShot = controllerShot = false;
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

        void Update() { Tick(Time.deltaTime); }

        public void Tick(float dt)
        {
            if (oneShot || controllerShot)
            {
                Shot.Tick(dt);
                if (oneShot && graph.IsValid() && cp.IsValid())
                {
                    if (Shot.Held) { cp.SetTime(Entry.clips[Shot.Clip].length); cp.Pause(); }   // Death holds its last frame
                    else if (!Shot.Active) { oneShot = false; PlayController(); }
                }
                else if (controllerShot && !Shot.Active) controllerShot = false;
            }
            else if (ClipMode && graph.IsValid() && cp.IsValid() && cp.GetTime() >= Entry.clips[ClipIndex].length) cp.SetTime(0);
        }

        // Plays one clip over the locomotion through the playable path, then hands back to the controller.
        // Death (and any clip that locks) stops movement; Death holds until ResetActor.
        public void PlayOneShot(int index, bool locks)
        {
            if (index < 0 || index >= Entry.clips.Length || State == ActionState.Dead) return;
            PlayClip(index);
            oneShot = true; controllerShot = false;
            Shot.Start(index, Entry.clips[index].length, locks, clipNames[index] == "Death");
        }

        // Left mouse / F: the controller's Attack trigger (movement pauses for the clip). Falls back to the clip.
        public bool FireAttack()
        {
            int ai = ClipLayout.Find(clipNames, "Attack");
            if (ai < 0 || State != ActionState.Free) return false;
            if (!ClipMode && hasAttack)
            {
                Animator.SetTrigger(AttackParam);
                Shot.Start(ai, Entry.clips[ai].length, true, false); controllerShot = true;
            }
            else PlayOneShot(ai, true);
            return true;
        }

        public void ResetActor()
        {
            Shot.Reset(); oneShot = controllerShot = false;
            PlayController();
            RestLocomotion();
        }

        void DestroyGraph() { if (graph.IsValid()) graph.Destroy(); }
        public void Release() { DestroyGraph(); ClipMode = false; ClipIndex = -1; oneShot = controllerShot = false; Shot.Reset(); }
        void OnEnable() { if (Entry != null && Animator != null && Animator.runtimeAnimatorController == null) PlayController(); }
        void OnDisable() { DestroyGraph(); if (ClipMode) { ClipMode = false; ClipIndex = -1; } }
        void OnDestroy() { DestroyGraph(); }
    }
}

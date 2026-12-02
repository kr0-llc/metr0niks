using UnityEngine;

namespace FrameMech
{
    public static class FmRig
    {
        // The clips bind from the Armature object, not the prefab root, and most pack prefabs ship without an Animator.
        public static Animator Wire(GameObject body, RuntimeAnimatorController controller, Avatar rig)
        {
            foreach (var a in body.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            var armature = body.transform.Find("Armature");
            var anim = armature.gameObject.AddComponent<Animator>();
            anim.avatar = rig;
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            armature.gameObject.AddComponent<FmPin>().Root = armature.Find("Root");
            return anim;
        }
    }

    // The clips carry their travel on the Root bone: Fly_F_loop runs 60 m ahead of the mech and snaps back each second.
    // Pinning Root keeps the body on the pilot; FmPilot's speeds match the clips, so the feet still plant.
    public class FmPin : MonoBehaviour
    {
        public Transform Root;

        void LateUpdate() { Root.localPosition = Vector3.zero; }
    }
}

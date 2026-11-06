using UnityEngine;

namespace FrameMech
{
    public static class FmRig
    {
        // The clips bind from the Armature object, not the prefab root, and most pack prefabs ship without an Animator.
        public static Animator Wire(GameObject body, RuntimeAnimatorController controller, Avatar rig)
        {
            foreach (var a in body.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            var anim = body.transform.Find("Armature").gameObject.AddComponent<Animator>();
            anim.avatar = rig;
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return anim;
        }
    }
}

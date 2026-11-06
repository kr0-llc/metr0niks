using UnityEngine;

namespace Voxel2
{
    // Sits behind the torso aim and looks at the mech's chest.
    public class ChaseCamera : MonoBehaviour
    {
        public MechRig Target;
        public float Back = 22f, Up = 5f;

        void LateUpdate()
        {
            if (Target == null) return;
            var aim = Quaternion.Euler(0f, Target.AimYaw, 0f);
            var chest = Target.transform.position + Vector3.up * (Target.Height * 0.65f);
            var want = chest - aim * Vector3.forward * Back + Vector3.up * Up;
            float k = 1f - Mathf.Exp(-10f * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, want, k);
            transform.rotation = Quaternion.LookRotation(chest + aim * Vector3.forward * 6f - transform.position, Vector3.up);
        }
    }
}

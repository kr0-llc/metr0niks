using UnityEngine;

namespace Voxel2
{
    // Sits behind the torso aim and looks at the mech's chest.
    public class ChaseCamera : MonoBehaviour
    {
        public MechRig Target;
        public float BackPerHeight = 3.4f, UpPerHeight = 0.77f;   // 22 m back and 5 m up for the 6.5 m Deluxe mech

        // Mouse-orbit mode (the package's FollowPlayer.cs): a pivot on the unit, yaw and pitch from the mouse,
        // damped toward the wanted rotation. Yaw is also what third-person movement is relative to.
        public bool Orbit;
        public float Yaw, Pitch = DriveTuning.DefaultPitch;
        Quaternion orbitRot = Quaternion.identity;

        public void AddOrbit(float dxPixels, float dyPixels)
        {
            Yaw = DriveMath.Wrap180(Yaw + dxPixels * DriveTuning.MouseDegPerPixel);
            Pitch = Mathf.Clamp(Pitch - dyPixels * DriveTuning.MouseDegPerPixel, DriveTuning.PitchMin, DriveTuning.PitchMax);
        }

        public void SnapBehind(float yaw) { Yaw = yaw; Pitch = DriveTuning.DefaultPitch; orbitRot = Quaternion.Euler(Pitch, Yaw, 0f); }

        void LateUpdate()
        {
            if (Target == null) return;
            if (Orbit)
            {
                var pivot = Target.transform.position + Vector3.up * (Target.Height * 0.65f);
                orbitRot = Quaternion.Lerp(orbitRot, Quaternion.Euler(Pitch, Yaw, 0f), Time.deltaTime * DriveTuning.OrbitDamping);
                transform.rotation = orbitRot;
                transform.position = pivot - orbitRot * Vector3.forward * (Target.Height * BackPerHeight);
                return;
            }
            var aim = Quaternion.Euler(0f, Target.AimYaw, 0f);
            var chest = Target.transform.position + Vector3.up * (Target.Height * 0.65f);
            var want = chest - aim * Vector3.forward * (Target.Height * BackPerHeight) + Vector3.up * (Target.Height * UpPerHeight);
            float k = 1f - Mathf.Exp(-10f * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, want, k);
            transform.rotation = Quaternion.LookRotation(chest + aim * Vector3.forward * (Target.Height * 0.9f) - transform.position, Vector3.up);
        }
    }
}

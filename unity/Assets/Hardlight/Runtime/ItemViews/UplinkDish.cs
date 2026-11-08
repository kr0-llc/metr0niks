using UnityEngine;

namespace Hardlight.Runtime
{
    // The Uplink antenna's dish idles in a slow sweep: a yaw swing and a small nod. A pure view; the swing is off under reduced effects.
    public sealed class UplinkDish : MonoBehaviour
    {
        public Transform Dish;
        float phase;

        void Awake() { phase = Random.value * 6.28f; }

        void Update()
        {
            if (Dish == null) return;
            bool calm = Feel.FeelSettings.Reduced;
            float t = Time.time + phase;
            Dish.localRotation = Quaternion.Euler(-50f + (calm ? 0f : Mathf.Sin(t * 0.7f) * 6f), calm ? 0f : Mathf.Sin(t * 0.45f) * 35f, 0f);
        }
    }
}

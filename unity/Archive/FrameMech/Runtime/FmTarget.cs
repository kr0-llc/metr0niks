using UnityEngine;

namespace FrameMech
{
    // Soaks hits, bursts, comes back.
    public class FmTarget : MonoBehaviour
    {
        public int Health = 30;
        public float Respawn = 5f;
        public Material Glow;
        public RuntimeAnimatorController Controller;
        public Avatar Rig;

        Renderer[] parts;
        Collider col;
        int left;
        float down;

        void Start()
        {
            parts = GetComponentsInChildren<Renderer>();
            col = GetComponent<Collider>();
            left = Health;
            if (Controller == null) return;
            var a = FmRig.Wire(transform.GetChild(0).gameObject, Controller, Rig);
            a.Play("Idle_1", 0, Random.value);
        }

        public void Hit(int damage, Vector3 at)
        {
            if (down > 0f) return;
            left -= damage;
            FmBlast.At(at, 0.8f, Glow);
            if (left > 0) return;
            FmBlast.At(col.bounds.center, col.bounds.extents.y * 1.2f, Glow);
            down = Respawn; col.enabled = false;
            foreach (var r in parts) r.enabled = false;
        }

        void Update()
        {
            if (down <= 0f || (down -= Time.deltaTime) > 0f) return;
            left = Health; col.enabled = true;
            foreach (var r in parts) r.enabled = true;
        }
    }
}

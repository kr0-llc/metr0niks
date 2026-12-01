using UnityEngine;

namespace SailOut.Foundry
{
    /// <summary>Cheap fire flicker for a point light: two noise octaves around its authored intensity, plus a small position wobble. No allocations.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class FoundryFlicker : MonoBehaviour
    {
        public float Amount = 0.25f, Speed = 7f;
        Light _light; float _base, _seed; Vector3 _home;

        void Awake() { _light = GetComponent<Light>(); _base = _light.intensity; _seed = Random.value * 100f; _home = transform.localPosition; }

        void Update()
        {
            float t = Time.time * Speed + _seed;
            float n = Mathf.PerlinNoise(t, 0.3f) * 0.65f + Mathf.PerlinNoise(t * 2.7f, 7.1f) * 0.35f;   // 0..1
            _light.intensity = _base * (1f - Amount + 2f * Amount * n);
            transform.localPosition = _home + new Vector3(n - 0.5f, 0f, Mathf.PerlinNoise(t, 5.5f) - 0.5f) * 0.6f;
        }
    }
}

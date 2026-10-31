using UnityEngine;

namespace Metr0niks.Proof
{
    // Smoke test for the agent-to-editor loop: spins at a fixed rate and counts frames,
    // so a CLI eval can confirm play mode is actually advancing.
    public class Spinner : MonoBehaviour
    {
        public float degreesPerSecond = 90f;
        public int frames;

        void Update()
        {
            transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.World);
            frames++;
        }
    }
}

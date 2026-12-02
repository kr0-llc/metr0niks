using UnityEngine;

namespace SailOut
{
    // Bell-E's armour (kr0 2026-12-01: drones shoot, maintenance droids repair). The shared API between the drone and droid work:
    // drones call Damage, a repair droid calls Heal. Owned by the drones workstream (plan 2026-12-01); the droid work only calls it.
    public class SoHealth : MonoBehaviour
    {
        public static SoHealth Player;   // the mech's, set in Awake
        public static bool God;          // U-4: the console's `god`: the player mech takes no damage (off by default, off on every Play)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { God = false; }
        public float Max = 300f, Hp = 300f;
        public bool Down => Hp <= 0f;
        public event System.Action<float, Vector3> OnDamage;   // amount, from
        public event System.Action<float> OnHeal;

        void Awake() { if (GetComponent<SoMech>()) Player = this; Hp = Max; }

        public void Damage(float amount, Vector3 from)
        {
            if (Down || amount <= 0f) return;
            if (God && this == Player) return;
            Hp = Mathf.Max(0f, Hp - amount);
            OnDamage?.Invoke(amount, from);
        }

        public void Heal(float amount)
        {
            if (amount <= 0f) return;
            float was = Hp; Hp = Mathf.Min(Max, Hp + amount);
            if (Hp > was) OnHeal?.Invoke(Hp - was);
        }
    }
}

using UnityEngine;

namespace CircuitForms
{
    // A target mech: flinches, falls after a few hits, stands up again.
    public class CfDummy : MonoBehaviour
    {
        public RuntimeAnimatorController Controller;
        public Avatar Rig;
        public int Health = 4;
        public float RespawnTime = 4f;
        Animator anim;
        int hp;
        float downT, flinchT;

        void Start()
        {
            anim = GetComponentInChildren<Animator>();
            anim.avatar = Rig;
            anim.runtimeAnimatorController = Controller;
            anim.applyRootMotion = false;
            hp = Health;
        }

        public void Hit(Vector3 from, int damage)
        {
            if (downT > 0f) return;
            var flat = from - transform.position; flat.y = 0f;
            if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat);
            hp -= damage;
            if (hp <= 0) { downT = RespawnTime; anim.CrossFadeInFixedTime("Mech_Die", 0.05f, 0, 0f); return; }
            flinchT = 0.5f;
            anim.CrossFadeInFixedTime("Mech_GetHit", 0.05f, 0, 0f);
        }

        void Update()
        {
            if (flinchT > 0f && (flinchT -= Time.deltaTime) <= 0f) anim.CrossFadeInFixedTime("Mech_Idle", 0.2f);
            if (downT > 0f && (downT -= Time.deltaTime) <= 0f) { hp = Health; anim.CrossFadeInFixedTime("Mech_Idle", 0.3f); }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace SailOut
{
    /// <summary>
    /// A Foundry hazard (kr0 2026-12-06: "include hazards"; kr0's standing wish: hazards players activate or shoot to help them beat enemies). SailOut view and
    /// simple rules only, nothing in Hardlight's Sim. Four kinds, placed by the Foundry builder from the layout's `hazards` block:
    ///   Slag  - a molten pool: burns what stands in it every second it stands there (ground enemies 25/s, the boss a quarter, a pilot 10/s); drones fly over it.
    ///   Burst - fuel barrels that take a few deliberate hits (4 within 2 s, a light gun's round counts 1, anything heavier 2), glow for 1.2 s, then blow once:
    ///           300 at the centre to 150 at the edge to drones and ground enemies, a quarter to the boss, at most 40 to a pilot.
    ///   Drop  - a load hung on chains: the same hits drop it after the 1.2 s tell; 600 to what is under it (a drone below the load too), a quarter to the boss, 60 to a pilot.
    ///   Pour  - a slag pour across a side lane on a timer: 2 s of warning (lights and the strip flash), then 4 s of molten metal (50/s to ground enemies, a
    ///           quarter to the boss, 10/s to a pilot), then 18 s quiet.
    /// A hazard never hurts the maintenance droids, never damages the boss's weak point, and each Burst and Drop fires once per raid (Arm() resets it).
    /// Cue(kind, where) is the sound and juice hook.
    /// </summary>
    public class SoHazard : MonoBehaviour
    {
        public enum Kind { Slag, Burst, Drop, Pour }
        public Kind Type;
        public float Radius = 6f;                 // Slag, Burst, Drop: the area; Pour: half the strip's width
        public Vector3 PourSize = new Vector3(8f, 0f, 60f);   // Pour: the strip (x by z, turned with the hazard)
        public Transform Load;                    // Drop: what falls
        public Renderer[] Glow;                   // the tell: these flash while warning and burning
        public Light Lamp;
        public float PourQuiet = 18f, PourWarn = 2f, PourBurn = 4f, PourOffset;

        public static readonly List<SoHazard> All = new List<SoHazard>();
        public static event System.Action<Kind, Vector3, string> Cue;   // (kind, where, "warn" | "fire" | "burn" | "spent")
        public static int Fired;                  // how many hazards went off this run (the scripted check reads it)

        public bool Spent { get; private set; }
        public bool Warning => warnLeft > 0f;
        public bool Burning => Type == Kind.Slag || (Type == Kind.Pour && pourPhase == 2);
        public int Hits => hits.Count;
        public float DamageDealt { get; private set; }

        SoTarget target;
        readonly List<float> hits = new List<float>();
        float warnLeft, glowT, pourClock, dropVel;
        int pourPhase;                            // 0 quiet, 1 warning, 2 burning
        Vector3 loadHome;
        MaterialPropertyBlock mpb;
        Color baseEmission = new Color(1f, 0.35f, 0.08f);
        readonly HashSet<SoDrone> hitDrones = new HashSet<SoDrone>();

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Start()
        {
            mpb = new MaterialPropertyBlock();
            if (Type == Kind.Burst || Type == Kind.Drop)
            {   // the weapons' own path: a SoTarget whose armour counts hits and lets no damage through (the vault cameras use the same seam)
                var host = Type == Kind.Drop && Load ? Load.gameObject : gameObject;
                target = host.AddComponent<SoTarget>(); target.enabled = false; target.Health = target.Max = 1e6f;
                target.Armour = (dmg, at, push, light) => { if (!Spent && warnLeft <= 0f) Struck(light ? 1 : 2); return 0f; };
            }
            if (Load) loadHome = Load.position;
            pourClock = PourOffset;
        }

        void Struck(int weight)
        {
            float now = Time.time;
            for (int i = 0; i < weight; i++) hits.Add(now);
            hits.RemoveAll(t => now - t > 2f);
            if (hits.Count >= 4) Trip();
        }

        /// <summary>Starts the tell, as four hits do (the scripted check and the console use it).</summary>
        public void Trip()
        {
            if (Spent || warnLeft > 0f || (Type != Kind.Burst && Type != Kind.Drop)) return;
            warnLeft = 1.2f; Cue?.Invoke(Type, transform.position, "warn");
        }

        /// <summary>A new raid: every Burst and Drop is back, the loads back on their chains.</summary>
        public void Arm()
        {
            Spent = false; warnLeft = 0f; hits.Clear(); DamageDealt = 0f; dropVel = 0f;
            if (Load) { Load.position = loadHome; Load.gameObject.SetActive(true); }
            gameObject.SetActive(true);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            glowT += dt;
            if (warnLeft > 0f)
            {
                warnLeft -= dt;
                Tell(Mathf.Repeat(glowT * 8f, 1f) < 0.5f ? 4f : 0.6f);
                if (warnLeft <= 0f) Fire();
                return;
            }
            switch (Type)
            {
                case Kind.Slag: Burn(transform.position, Radius, 25f, 10f, dt); Tell(1.6f + Mathf.Sin(glowT * 2.3f) * 0.4f); break;
                case Kind.Pour: PourTick(dt); break;
                case Kind.Drop:
                    if (Spent && Load && Load.gameObject.activeSelf)
                    {   // the load falls, hits the floor, lies there a moment, goes
                        dropVel += 30f * dt; Load.position += Vector3.down * dropVel * dt;
                        if (Load.position.y <= transform.position.y + 0.5f) { Load.position = new Vector3(Load.position.x, transform.position.y + 0.5f, Load.position.z); dropVel = 0f; }
                    }
                    else if (!Spent) Tell(1f + Mathf.Sin(glowT * 3f) * 0.3f);
                    break;
                default: if (!Spent) Tell(1f + Mathf.Sin(glowT * 3f) * 0.3f); break;
            }
        }

        void Fire()
        {
            Spent = true; Fired++;
            Cue?.Invoke(Type, transform.position, "fire");
            if (Type == Kind.Burst)
            {
                Blast(transform.position + Vector3.up * 1.5f, Radius, 300f, 150f, 40f, 0f);
                Flash(transform.position + Vector3.up * 2f, Radius * 2.5f, new Color(1f, 0.5f, 0.15f));
                foreach (var r in GetComponentsInChildren<Renderer>()) if (!(r is ParticleSystemRenderer)) r.enabled = false;   // the barrels are gone
            }
            else if (Type == Kind.Drop)
            {
                dropVel = 4f;
                Blast(transform.position + Vector3.up * 1f, Radius, 600f, 600f, 60f, 18f);
                Flash(transform.position + Vector3.up * 1f, Radius * 2f, new Color(1f, 0.8f, 0.5f));
            }
            Tell(0f);
        }

        void PourTick(float dt)
        {
            pourClock += dt;
            float cycle = PourQuiet + PourWarn + PourBurn, t = Mathf.Repeat(pourClock, cycle);
            int phase = t < PourQuiet ? 0 : t < PourQuiet + PourWarn ? 1 : 2;
            if (phase != pourPhase) { pourPhase = phase; Cue?.Invoke(Kind.Pour, transform.position, phase == 1 ? "warn" : phase == 2 ? "burn" : "spent"); if (phase == 2) Fired++; }
            if (phase == 1) Tell(Mathf.Repeat(glowT * 6f, 1f) < 0.5f ? 3f : 0.4f);
            else if (phase == 2) { Tell(3.5f); BurnStrip(dt); }
            else Tell(0.15f);
            foreach (var r in Glow) if (r && r.name.StartsWith("pour stream")) r.enabled = phase == 2;
        }

        /// <summary>Skips a Pour to the start of its warning (the scripted check uses it).</summary>
        public void PourNow() { if (Type == Kind.Pour) pourClock = PourQuiet - 0.01f; }

        void Tell(float k)
        {
            if (Glow != null)
                foreach (var r in Glow)
                {
                    if (!r) continue;
                    r.GetPropertyBlock(mpb); mpb.SetColor("_EmissionColor", baseEmission * k); mpb.SetColor("_BaseColor", Color.Lerp(new Color(0.2f, 0.06f, 0.02f), new Color(1f, 0.5f, 0.15f), Mathf.Clamp01(k / 3f))); r.SetPropertyBlock(mpb);
                }
            if (Lamp) Lamp.intensity = 60f + 260f * k;
        }

        // ---- damage

        bool InStrip(Vector3 p)
        {
            var l = Quaternion.Inverse(transform.rotation) * (p - transform.position);
            return Mathf.Abs(l.x) <= PourSize.x * 0.5f && Mathf.Abs(l.z) <= PourSize.z * 0.5f && l.y < 3f && l.y > -1f;
        }

        void BurnStrip(float dt)
        {
            var h = SoHealth.Player;
            if (h && InStrip(h.transform.position)) { h.Damage(10f * dt, transform.position); DamageDealt += 10f * dt; }
            var j = SoJuggernaut.Instance;
            if (j && j.Target && InStrip(j.transform.position)) { BossHit(j, 50f * dt); }
        }

        void Burn(Vector3 c, float r, float enemyPerSec, float pilotPerSec, float dt)
        {
            var h = SoHealth.Player;
            if (h && Flat(h.transform.position, c) <= r && Mathf.Abs(h.transform.position.y - c.y) < 3f) { h.Damage(pilotPerSec * dt, c); DamageDealt += pilotPerSec * dt; }
            var j = SoJuggernaut.Instance;
            if (j && j.Target && Flat(j.transform.position, c) <= r + j.Radius * 0.5f && Mathf.Abs(j.transform.position.y - c.y) < 3f) BossHit(j, enemyPerSec * dt);
        }

        void Blast(Vector3 c, float r, float centre, float edge, float pilotMax, float shove)
        {
            hitDrones.Clear();
            foreach (var d in SoDrone.All.ToArray())
            {
                if (!d || d.Dead || !hitDrones.Add(d)) continue;
                float dist = Type == Kind.Drop ? Flat(d.transform.position, c) : Vector3.Distance(d.transform.position, c);   // a drop: anything under the load, as low as 9 m
                if (dist > r + (Type == Kind.Drop ? 0f : 2f)) continue;
                if (Type == Kind.Drop && d.transform.position.y > (Load ? loadHome.y : c.y + 9f)) continue;   // a drone anywhere under the falling load, not above it
                float dmg = Mathf.Lerp(centre, edge, Mathf.Clamp01(dist / r));
                d.Hit(dmg, d.transform.position, (d.transform.position - c).normalized * 14f + Vector3.up * 6f); DamageDealt += dmg;
            }
            var j = SoJuggernaut.Instance;
            if (j && j.Target && Flat(j.transform.position, c) <= r + j.Radius) BossHit(j, Mathf.Lerp(centre, edge, Mathf.Clamp01(Flat(j.transform.position, c) / (r + j.Radius))));
            var h = SoHealth.Player;
            if (h)
            {
                float dist = Flat(h.transform.position, c);
                if (dist <= r && Mathf.Abs(h.transform.position.y - c.y) < 6f)
                {
                    float dmg = pilotMax * (1f - Mathf.Clamp01(dist / r) * 0.5f); h.Damage(dmg, c); DamageDealt += dmg;
                    if (shove > 0f) { var m = h.GetComponentInParent<SoMech>(); if (m) { var away = h.transform.position - c; away.y = 0f; if (away.sqrMagnitude < 0.01f) away = Vector3.forward; m.Warp(h.transform.position + away.normalized * Mathf.Max(0f, r + 1f - dist), m.transform.eulerAngles.y, false); } }
                }
            }
        }

        // a quarter to the boss, through its body (its armour rules apply), never the weak point
        void BossHit(SoJuggernaut j, float dmg)
        {
            var at = j.transform.position + Vector3.up * j.Height * 0.3f - j.transform.forward * j.Radius;
            float h0 = j.Hp; j.Target.Hit(dmg * 0.25f, at, Vector3.zero); DamageDealt += Mathf.Max(0f, h0 - j.Hp);
        }

        static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        static void Flash(Vector3 at, float range, Color c)
        {
            var go = new GameObject("hazard flash"); go.transform.position = at;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = range; l.intensity = 1800f; l.shadows = LightShadows.None;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.duration = 0.6f; m.loop = false; m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 1.2f); m.startSpeed = new ParticleSystem.MinMaxCurve(8f, 26f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1.6f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.35f, 0.08f)); m.gravityModifier = 1.2f; m.maxParticles = 260;
            var e = ps.emission; e.rateOverTime = 0f; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 220) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 1.2f;
            var pr = go.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = SoBellE.SoftDot(), color = new Color(1f, 0.6f, 0.2f) };   // soft dots, not squares
            ps.Play();
            go.AddComponent<SoHazardFade>().Light = l;
            Destroy(go, 2.5f);
        }
    }

    // the blast light dies away over half a second
    public class SoHazardFade : MonoBehaviour
    {
        public Light Light; float t;
        void Update() { t += Time.deltaTime; if (Light) Light.intensity = Mathf.Lerp(1800f, 0f, t / 0.5f); }
    }
}

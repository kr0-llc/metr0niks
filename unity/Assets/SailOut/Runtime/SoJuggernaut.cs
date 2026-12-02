using System.Collections.Generic;
using UnityEngine;
using R = SailOut.SoJuggernautRules;

namespace SailOut
{
    // U-1: the Juggernaut, the Uplink boss (design/gdd.md, The Juggernaut, the Uplink boss; numbers in SoJuggernautRules, tuning 1, solo).
    // SoUplinkMission.Activate calls Begin: a red streak and a ring mark the spot 18 m from the terminal on the side away from the pilot, and
    // 8 s later it lands there with an 18-damage stomp within 9 m. Then it walks (6 m/s, a gallop of 8.1 when the mech is over 30 m off,
    // never past 8.4 nor the mech's top speed, x1.25 enraged) and runs its kit, each move with a red ground tell: the charge (a lane), the shield
    // block (every second one a ricochet block: stopped saw shots spray back as three red bolts), the chest core windows, the ground smash,
    // grab and throw of a drone, the rubble hurl, called drones (two every 16 s, at most 4, tethered to it, dying with it), the shoulder bash
    // (a ring round its feet), enrage at the last third. A Perfect rocket lock that lands on it staggers it (Stagger, also for other heavies).
    // Left out in SailOut: the pillar slam (no tearable pillars), the enraged tick packs (riot drones are the only State unit, plan 2026-12-01),
    // Blackout and camper rules (no such systems here).
    // Hits come through a disabled SoTarget on its body (Bell-E's saw, rockets and artillery, the Breaker's arms) and its Armour hook.
    // Read API for the HUD: Instance, Hp, MaxHp, Phase (0..2), Enraged, Landed, CoreOpen, Blocking, Name; beats for the juicer: OnBeat, OnHurt.
    public class SoJuggernaut : MonoBehaviour
    {
        public static SoJuggernaut Instance { get; private set; }
        public string Name => "JUGGERNAUT";
        public float MaxHp => R.Health;
        public float Hp => target ? Mathf.Max(0f, target.Health) : landed ? 0f : R.Health;
        public int Phase => target ? R.Phase(target.Health, R.Health) : 0;   // read straight from its health, so a hit's phase shows the same frame
        int phaseSeen;
        public bool Enraged => Phase >= 2;
        public bool Landed => landed;
        public bool Dead { get; private set; }
        public bool Incoming => !landed && !Dead;
        public float LandIn => Mathf.Max(0f, landT);
        public Vector3 LandAt { get; private set; }
        public bool CoreOpen => coreT > 0f && !Dead;
        public bool Blocking => move == Move.Block && !Dead;
        public bool Ricocheting => Blocking && R.Ricochet(blocks);
        public string MoveName => move.ToString();
        public float Height => H;
        public float Radius => Rad;
        public SoTarget Target => target;
        public int CalledAlive { get { own.RemoveAll(d => !d || d.Dead || d.Lifting); return own.Count; } }
        public Vector3 CorePoint => core ? core.position : transform.position + Vector3.up * H * 0.55f + transform.forward * Rad * 0.8f;
        public IReadOnlyDictionary<string, int> Counts => counts;

        // Beats the juicer and the check can listen to: "warn", "land", "stomp", "<move> tell", "<move>" (the hit), "blocked", "ricochet", "core open",
        // "grab", "drop", "throw", "call", "phase 1", "phase 2", "stagger", "hit mech", "die". The point is where it happens.
        public event System.Action<string, Vector3> OnBeat;
        public event System.Action<float, Vector3, bool> OnHurt;   // damage taken, where, into the open core

        enum Move { Incoming, Walk, ChargeTell, Charge, Recover, BlockTell, Block, SmashTell, SmashOut, GrabTell, Hold, HurlTell, Call, BashTell, Stagger, Dead }
        Move move = Move.Incoming;
        float moveT, landT, t;                      // seconds in this move, to the landing, since the landing
        float nextBlock, nextGrab, nextHurl, nextSmash, nextCall, nextCharge, nextBash, coreT, close, staggerPend = -9f;
        int blocks;
        bool landed;
        float H = 12f, Rad = 4.4f, speedNow, gait;
        Vector3 chargeDir, lockAt, ringAt; bool chargeHit;
        SoUplinkMission mission; SoMech mech; CharacterController mcc; SoTarget target; SoBellE belle; SoChaseCam cam;
        readonly List<SoDrone> own = new List<SoDrone>();
        SoDrone held; float heldHp; GameObject slab;
        readonly Dictionary<string, int> counts = new Dictionary<string, int>();

        // view
        Transform view, model, core, body, torso, upper, fore, small, thighR, thighL, head, superHand, smallHand;
        readonly Transform[] plates = new Transform[5];
        readonly Dictionary<Transform, Quaternion> rest = new Dictionary<Transform, Quaternion>();
        Renderer coreR; Renderer[] plateR; MaterialPropertyBlock mpb;
        Ring tellRing, tellFill, waveRing, landRing; LineRenderer streak, lane; readonly List<LineRenderer> tethers = new List<LineRenderer>();
        float waveT = -1f, waveMax; Vector3 waveAt; float flash, deadT, shake;
        Vector3 shoveV; float shoveT;
        static Material lineMat, boltMat;

        sealed class Bolt { public GameObject Go; public Vector3 Pos, Vel; public float Life, Dmg; }
        sealed class Lob { public GameObject Go; public Vector3 From, To; public float T; public bool Drone; }
        readonly List<Bolt> bolts = new List<Bolt>();
        readonly List<Lob> lobs = new List<Lob>();

        static int Level => SoDrones.LevelMask;

        // ------------------------------------------------------------------ start and stop

        /// The activation: the warning streak and ring go up at the landing spot; it lands 8 s later. prefab null: a primitive stand-in.
        public static SoJuggernaut Begin(SoUplinkMission m, GameObject prefab, Vector3 terminal, Vector3 pilot)
        {
            Clear();
            var go = new GameObject("Juggernaut");
            go.layer = SoDrone.Layer;
            var j = go.AddComponent<SoJuggernaut>();
            Instance = j;
            j.mission = m; j.mech = m ? m.Mech : null; j.mcc = j.mech ? j.mech.GetComponent<CharacterController>() : null;
            if (j.mcc) j.H = Mathf.Clamp(2.5f * j.mcc.height * j.mech.transform.lossyScale.y, 9f, 18f);   // 2.5 mech heights, as Hardlight's
            j.Rad = 0.37f * j.H;
            j.LandAt = j.PickSpot(terminal, pilot);
            go.transform.position = j.LandAt;
            var away = j.LandAt - pilot; away.y = 0f;
            go.transform.rotation = Quaternion.LookRotation(away.sqrMagnitude > 0.1f ? -away.normalized : Vector3.forward);
            j.landT = R.Land;
            j.BuildView(prefab);
            j.view.gameObject.SetActive(false);
            j.Beat("warn", j.LandAt);
            return j;
        }

        /// R or a new run: the boss, its bolts, lobs and called drones go.
        public static void Clear()
        {
            if (Instance) { foreach (var d in Instance.own) if (d) Destroy(d.gameObject); Destroy(Instance.gameObject); }
            Instance = null;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (belle) { belle.OnRelease -= OnRelease; belle.OnRocketHit -= OnRocketHit; }
            foreach (var b in bolts) if (b.Go) Destroy(b.Go);
            foreach (var l in lobs) if (l.Go) Destroy(l.Go);
            if (held) Destroy(held.gameObject);
            if (slab) Destroy(slab);
        }

        // 18 m from the terminal on the side away from the pilot, on the terminal's floor, at least 12 m from the mech and 8 m from the console.
        Vector3 PickSpot(Vector3 terminal, Vector3 pilot)
        {
            var away = terminal - pilot; away.y = 0f;
            if (away.sqrMagnitude < 0.1f) away = Vector3.forward;
            away.Normalize();
            Vector3 fallback = terminal + away * R.LandFrom; bool any = false;
            for (int k = 0; k < 24; k++)
            {
                float off = (k + 1) / 2 * 15f * (k % 2 == 0 ? 1f : -1f);
                var dir = Quaternion.Euler(0f, off, 0f) * away;
                var p = terminal + dir * R.LandFrom;
                if (!Physics.Raycast(new Vector3(p.x, terminal.y + 20f, p.z), Vector3.down, out var h, 40f, Level, QueryTriggerInteraction.Ignore)) continue;
                if (Mathf.Abs(h.point.y - terminal.y) > 4f) continue;
                var f = h.point;
                if (!any) { fallback = f; any = true; }
                if (Flat(f, pilot) < R.LandMechClear || Flat(f, terminal) < R.LandNodeClear) continue;
                if (Physics.CheckSphere(f + Vector3.up * (Rad + 1.5f), Rad * 0.7f, Level, QueryTriggerInteraction.Ignore)) continue;
                return f;
            }
            return fallback;
        }

        // ------------------------------------------------------------------ the clock

        [Unity.Pipeline.MethodReload.MethodReload] public void Update()
        {
            float dt = Time.deltaTime;
            if (!mech) { if (mission) mech = mission.Mech; if (!mech) return; mcc = mech.GetComponent<CharacterController>(); }
            StepBolts(dt); StepLobs(dt); StepShove(dt); StepWave(dt);
            flash = Mathf.Max(0f, flash - dt); shake = Mathf.Max(0f, shake - dt);
            if (Dead) { StepDead(dt); Pose(dt); return; }
            if (!landed)
            {
                landT -= dt;
                DrawWarning();
                if (landT <= 0f) Touchdown();
                return;
            }
            if (target && target.Health <= 0f) { Die(); return; }
            t += dt; moveT += dt; coreT -= dt;
            int ph = Phase;
            if (ph != phaseSeen) { phaseSeen = ph; Beat("phase " + ph, transform.position); if (Enraged) Beat("enrage", transform.position); }
            bool mechDown = SoHealth.Player && SoHealth.Player.Down;

            // the shoulder bash's closeness count (on the floor plan within 9 m, within 12 m of its height)
            var mp = mech.transform.position; float dist = Flat(mp, transform.position);
            bool near = !mechDown && dist <= R.ShoulderNear + Rad * 0.5f && mp.y - transform.position.y <= R.ShoulderRise && mp.y - transform.position.y >= -4f;
            close = R.Closeness(close, dt, near, CoreOpen);

            switch (move)
            {
                case Move.Walk: Think(dist, mechDown, dt); break;
                case Move.ChargeTell:
                    Face(mp, R.Turn * 2f, dt); chargeDir = Dir(mp);
                    if (moveT >= R.ChargeTell) { Go(Move.Charge); chargeHit = false; Beat("charge", transform.position); }
                    break;
                case Move.Charge: StepCharge(dt); break;
                case Move.Recover:
                    if (moveT >= R.ChargeRecover)
                    {
                        // from the second phase a charge chains straight into the ground smash
                        if (Phase >= 1 && Grounded() && dist >= R.SmashLo && dist <= R.SmashHi + Rad) StartSmash();
                        else Go(Move.Walk);
                    }
                    break;
                case Move.BlockTell: Face(mp, R.BlockTurn, dt); if (moveT >= R.BlockTell) { Go(Move.Block); Beat(Ricocheting ? "block ricochet" : "block", transform.position); } break;
                case Move.Block:
                    Face(mp, R.BlockTurn, dt);
                    if (moveT >= R.BlockHold) { OpenCore(R.CoreAfterBlock); Go(Move.Walk); }
                    break;
                case Move.SmashTell:
                {
                    if (moveT < R.SmashTell - R.SmashLock) { Face(mp, R.Turn, dt); ringAt = Floor(transform.position + Dir(mp) * Mathf.Min(R.SmashAhead + Rad * 0.5f, Mathf.Max(dist, Rad + 1f))); }
                    if (moveT >= R.SmashTell) Smash();
                    break;
                }
                case Move.SmashOut: if (moveT >= 0.6f) Go(Move.Walk); break;
                case Move.GrabTell:
                    if (!held || held.Dead) { held = null; Go(Move.Walk); break; }
                    Face(held.transform.position, R.Turn, dt);
                    if (moveT >= R.GrabTell) TakeHeld();
                    break;
                case Move.Hold: StepHold(dt); break;
                case Move.HurlTell:
                    if (moveT < R.HurlTell - R.HurlLock) { ringAt = Floor(mp); Face(mp, R.Turn, dt); }
                    if (moveT >= R.HurlTell) { Throw(slab, false); slab = null; Go(Move.Walk); Beat("hurl", ringAt); }
                    break;
                case Move.Call:
                    if (moveT >= R.CallTell) { CallDrones(); Go(Move.Walk); }
                    break;
                case Move.BashTell: if (moveT >= R.ShoulderTell) Bash(); break;
                case Move.Stagger: if (moveT >= R.Stagger) Go(Move.Walk); break;
            }
            BodyBlock();
            DrawTells();
            Pose(dt);
        }

        // A free walk: pick the next move by its clock, else close on the mech.
        void Think(float dist, bool mechDown, float dt)
        {
            var mp = mech.transform.position;
            bool sees = !mechDown && Sees(mp);
            if (!mechDown && close >= R.ShoulderDwell && t >= nextBash) { Go(Move.BashTell); nextBash = t + R.ShoulderGap(Enraged); close = 0f; Beat("bash tell", transform.position); return; }
            if (t >= nextBlock) { blocks++; nextBlock = t + R.BlockGap(Enraged); Go(Move.BlockTell); Beat("block tell", transform.position); return; }
            if (!mechDown && t >= nextSmash && Grounded() && dist >= R.SmashLo && dist <= R.SmashHi + Rad) { StartSmash(); return; }
            if (sees && t >= nextCharge && dist <= R.ChargeRange && dist > Rad + 3f) { nextCharge = t + R.ChargeGap(Enraged); Go(Move.ChargeTell); Beat("charge tell", transform.position); return; }
            if (!mechDown && t >= nextGrab && dist >= R.ThrowLo && dist <= R.ThrowHi && TryGrab()) return;
            if (sees && t >= nextHurl && dist >= R.HurlLo && dist <= R.HurlHi) { StartHurl(); return; }
            if (t >= nextCall && CalledAlive < R.CallMax) { nextCall = t + R.CallGap(Enraged); Go(Move.Call); Beat("call tell", transform.position); return; }
            // walk toward the mech, stopping just off it
            float want = mechDown ? 0f : dist > Rad + 5f ? R.Speed(Enraged, dist, MechTop()) : 0f;
            speedNow = Mathf.MoveTowards(speedNow, want, 10f * dt);
            Face(mp, R.Turn, dt);
            Step(transform.forward * speedNow, dt);
        }

        float MechTop() => mech ? Mathf.Max(mech.RunSpeed, 6f) : R.MaxSpeed;

        void Go(Move m) { move = m; moveT = 0f; if (m != Move.Walk) speedNow = 0f; }

        void StartSmash() { nextSmash = t + R.SmashGap(Phase); Go(Move.SmashTell); ringAt = Floor(transform.position + transform.forward * R.SmashAhead); Beat("smash tell", ringAt); }

        void StartHurl()
        {
            nextHurl = t + R.HurlGap(Enraged);
            Go(Move.HurlTell); ringAt = Floor(mech.transform.position);
            slab = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(slab.GetComponent<Collider>());
            slab.name = "rubble slab"; slab.transform.localScale = new Vector3(3.2f, 1.2f, 2.4f) * (H / 12f);
            slab.GetComponent<Renderer>().sharedMaterial = SlabMat();
            Beat("hurl tell", ringAt);
        }

        // ------------------------------------------------------------------ moves

        void StepCharge(float dt)
        {
            var step = chargeDir * R.ChargeSpeed;
            bool blocked = !Step(step, dt, true);
            if (!chargeHit && mech && !(SoHealth.Player && SoHealth.Player.Down))
            {
                var mp = mech.transform.position;
                if (Flat(mp, transform.position) <= Rad + 2f && Mathf.Abs(mp.y - transform.position.y) < H * 0.8f)
                {
                    chargeHit = true;
                    var side = Vector3.Cross(Vector3.up, chargeDir) * Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, chargeDir), mp - transform.position) + 0.001f);
                    HurtMech(R.ChargeDmg, transform.position);
                    Shove((chargeDir + side * 0.6f).normalized * R.ChargeShove, R.ShoulderPushTime);
                }
            }
            if (blocked || moveT >= R.ChargeTime) { Go(Move.Recover); if (blocked) { Shake(0.6f); Beat("charge wall", transform.position); } }
        }

        void Smash()
        {
            Go(Move.SmashOut); OpenCore(R.CoreAfterSmash);
            waveAt = ringAt; waveT = 0f; waveMax = R.WaveR;
            Shake(0.9f);
            Beat("smash", ringAt);
            if (mech && !(SoHealth.Player && SoHealth.Player.Down))
            {
                float d = Vector3.Distance(Flat3(mech.transform.position), Flat3(ringAt));
                float dmg = R.Smash(d, Grounded());
                if (dmg > 0f) HurtMech(dmg, ringAt);
            }
        }

        void Bash()
        {
            Go(Move.Walk);
            Beat("bash", transform.position); Shake(0.5f);
            if (!mech || (SoHealth.Player && SoHealth.Player.Down)) return;
            var mp = mech.transform.position; float dy = mp.y - transform.position.y;
            if (Flat(mp, transform.position) <= R.ShoulderR + Rad * 0.5f && dy <= R.ShoulderUp && dy >= -4f)
            {
                HurtMech(R.ShoulderDmg, transform.position);
                var o = mp - transform.position; o.y = 0f; if (o.sqrMagnitude < 0.01f) o = -transform.forward;
                Shove(o.normalized * R.ShoulderPush, R.ShoulderPushTime);
            }
        }

        // Grab: the nearest drone within 16 m (a living one, not lifting, not a guard asleep on its post), snatched over 0.9 s.
        bool TryGrab()
        {
            SoDrone best = null; float bd = float.MaxValue;
            foreach (var d in SoDrone.All)
            {
                if (!d || d.Dead || d.Lifting || d.Asleep || !d.enabled) continue;
                float f = Vector3.Distance(d.transform.position, transform.position + Vector3.up * H * 0.5f) - Rad;
                if (f <= R.GrabReach && f < bd) { bd = f; best = d; }
            }
            if (!best) { nextGrab = t + 0.5f; return false; }
            held = best; heldHp = best.Health; nextGrab = t + R.GrabEvery;
            Go(Move.GrabTell); Beat("grab tell", best.transform.position);
            return true;
        }

        void TakeHeld()
        {
            held.enabled = false;   // its own brain stops while it is in the fist (no fire, no flight); its collider still takes hits
            heldHp = held.Health;
            Go(Move.Hold); ringAt = Floor(mech.transform.position);
            Beat("grab", held.transform.position);
        }

        void StepHold(float dt)
        {
            if (!held) { Go(Move.Walk); return; }
            // a held unit takes double damage: what a hit took this frame is taken again
            if (held.Health < heldHp) { float lost = heldHp - held.Health; held.Health -= lost; flash = 0.08f; }
            heldHp = held.Health;
            if (held.Health <= 0f || held.Dead) { DropHeld(); Go(Move.Walk); return; }   // shot dead in the fist: the grip breaks
            if (moveT < R.HoldTime - R.HurlLock) { ringAt = Floor(mech.transform.position); Face(mech.transform.position, R.Turn, dt); }
            if (moveT >= R.HoldTime)
            {
                var d = held; held = null;
                Destroy(d);   // the drone's body flies as the lob; a thrown drone pays nothing
                foreach (var c in d.GetComponentsInChildren<Collider>()) Destroy(c);
                own.Remove(d);
                Throw(d.gameObject, true);
                Go(Move.Walk); Beat("throw", ringAt);
            }
        }

        // The grip breaks (stagger, shot dead): the unit falls and fights on, or finishes dying.
        void DropHeld()
        {
            if (!held) return;
            var d = held; held = null;
            d.enabled = true;
            if (d.Health <= 0f && !d.Dead) d.Die();
            Beat("drop", d.transform.position);
        }

        void Throw(GameObject go, bool drone)
        {
            if (!go) return;
            go.transform.SetParent(null, true);
            lobs.Add(new Lob { Go = go, From = go.transform.position, To = ringAt, T = 0f, Drone = drone });
        }

        void CallDrones()
        {
            var dr = SoDrones.Instance; if (!dr) return;
            int n = Mathf.Min(R.CallSize, R.CallMax - CalledAlive);
            for (int i = 0; i < n; i++)
            {
                var dir = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                var p = transform.position + dir * Random.Range(R.CallLo, R.CallHi);
                if (Physics.Raycast(new Vector3(p.x, transform.position.y + 30f, p.z), Vector3.down, out var h, 60f, Level, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
                var d = dr.SpawnAt(p + Vector3.up * 9f, true);
                if (!d) continue;
                d.Marked = true; d.name = "Orb drone (Juggernaut's)";
                own.Add(d);
            }
            Beat("call", transform.position);
        }

        void OpenCore(float secs) { coreT = Mathf.Max(coreT, secs); Beat("core open", CorePoint); }

        /// A Perfect stagger (a Perfect rocket lock landing on it, or a Perfect heavy): the move stops, the block drops, the grip breaks.
        public void Stagger()
        {
            if (!landed || Dead) return;
            if (move == Move.Hold || move == Move.GrabTell) DropHeld();
            if (slab) { Destroy(slab); slab = null; }
            Go(Move.Stagger); Shake(0.4f);
            Beat("stagger", transform.position);
        }

        void OnRelease(SoGrade g, SoMob m) { if (g == SoGrade.Perfect && target && m.Target == target) staggerPend = Time.time; }
        void OnRocketHit(Vector3 at, bool homed)
        {
            if (!homed || Time.time - staggerPend > 4f) return;
            if (Vector3.Distance(at, transform.position + Vector3.up * H * 0.5f) > Rad + H * 0.6f) return;
            staggerPend = -9f; Stagger();
        }

        // ------------------------------------------------------------------ landing and death

        void DrawWarning()
        {
            float k = 1f - landT / R.Land;
            if (streak)
            {
                streak.enabled = true;
                float top = 160f - 140f * Mathf.Clamp01((k - 0.85f) / 0.15f);
                streak.SetPosition(0, LandAt + Vector3.up * top); streak.SetPosition(1, LandAt + Vector3.up * 0.3f);
                var c = new Color(1f, 0.12f, 0.1f, 0.35f + 0.5f * Mathf.Abs(Mathf.Sin(Time.time * (4f + 10f * k))));
                streak.startColor = streak.endColor = c;
            }
            landRing.Draw(LandAt, R.StompR, new Color(1f, 0.15f, 0.1f, 0.9f), 0.35f);
            tellFill.Draw(LandAt, R.StompR * k, new Color(1f, 0.15f, 0.1f, 0.6f), 0.2f);
            // the body drops in over the last 0.6 s
            if (landT < 0.6f)
            {
                view.gameObject.SetActive(true);
                view.localPosition = Vector3.up * (landT / 0.6f) * 70f;
            }
        }

        void Touchdown()
        {
            landed = true; landT = 0f; t = 0f;
            view.gameObject.SetActive(true); view.localPosition = Vector3.zero;
            if (streak) streak.enabled = false;
            landRing.Off(); tellFill.Off();
            // the body: a capsule on the drone layer (Bell-E's shots and locks hit it, the mech and the drones' sight pass it) and a disabled SoTarget
            var cap = gameObject.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, H * 0.45f, 0f); cap.radius = Rad; cap.height = H * 0.9f;
            var rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            target = gameObject.AddComponent<SoTarget>();
            target.enabled = false;   // its dummy motion stays off: shoves and knockback don't move it
            target.Health = target.Max = R.Health;
            target.Armour = Armour;
            nextBlock = R.BlockFirst; nextGrab = R.GrabFirst; nextHurl = R.HurlFirst; nextSmash = R.SmashFirst; nextCall = R.CallFirst; nextCharge = 2f; nextBash = 0f;
            Go(Move.Walk);
            belle = FindFirstObjectByType<SoBellE>();
            if (belle) { belle.OnRelease += OnRelease; belle.OnRocketHit += OnRocketHit; }
            cam = Camera.main ? Camera.main.GetComponent<SoChaseCam>() : null;
            Shake(1f);
            waveAt = transform.position; waveT = 0f; waveMax = R.StompR;
            Beat("land", transform.position);
            if (mech && !(SoHealth.Player && SoHealth.Player.Down) && Flat(mech.transform.position, transform.position) <= R.StompR + Rad * 0.5f) { HurtMech(R.StompDmg, transform.position); Beat("stomp", transform.position); }
        }

        void Die()
        {
            if (Dead) return;
            Dead = true; Go(Move.Dead); deadT = 0f; coreT = 0f;
            DropHeld(); if (slab) { Destroy(slab); slab = null; }
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
            SoTarget.All.Remove(target);
            // the drones it called die with it
            foreach (var d in own) if (d && !d.Dead && !d.Lifting) { d.enabled = true; d.Die(); }
            own.Clear();
            foreach (var l in tethers) if (l) l.enabled = false;
            tellRing.Off(); tellFill.Off(); if (lane) lane.enabled = false;
            Shake(1.2f);
            var fx = SoDroneFx.Get(); fx.Death(transform.position + Vector3.up * H * 0.5f, Vector3.up * 4f); fx.Hit(CorePoint, Vector3.up, 120f);
            Beat("die", transform.position);
        }

        void StepDead(float dt)
        {
            deadT += dt;
            if (view) { float k = Mathf.Clamp01(deadT / 1.4f); view.localRotation = Quaternion.Euler(0f, 0f, 80f * k * k); view.localPosition = Vector3.down * H * 0.15f * k; }
        }

        /// Dev and test hook (console `boss kill`, SoUplinkCheck): kills it now through its own health, or cancels a landing still to come.
        public string DevKill()
        {
            if (Dead) return "the Juggernaut is already down";
            if (!landed) { landT = 0f; Touchdown(); }
            target.Health = 0f; Die();
            return "Juggernaut killed";
        }

        // ------------------------------------------------------------------ hits on it

        // The SoTarget's Armour hook: the shield, the core and the armour (SoJuggernautRules.Damage). A stopped saw shot on a ricochet block sprays back.
        float Armour(float raw, Vector3 at, Vector3 push, bool light)
        {
            if (!landed || Dead) return 0f;
            var o = at - transform.position; o.y = 0f;
            float bearing = o.sqrMagnitude > 0.01f ? Vector3.SignedAngle(transform.forward, o, Vector3.up) : 0f;
            bool blocked = Blocking && R.InShield(bearing);
            bool coreHit = Vector3.Distance(at, CorePoint) <= H * 0.2f;
            float dmg = R.Damage(raw, light, coreHit, CoreOpen, blocked);
            if (blocked)
            {
                Beat("blocked", at);
                if (light && R.Ricochet(blocks)) Ricochet(at, raw);
                return 0f;
            }
            flash = 0.12f;
            OnHurt?.Invoke(dmg, at, coreHit && CoreOpen);
            return dmg;
        }

        void Ricochet(Vector3 at, float shot)
        {
            int n = R.Bolts(bolts.Count); if (n <= 0) return;
            var from = transform.position + Vector3.up * H * 0.5f + transform.forward * (Rad + R.RicochetOut);
            var to = mech ? mech.transform.position + Vector3.up * 2.4f - from : transform.forward;
            var flat = new Vector3(to.x, 0f, to.z).normalized; float up = to.y / Mathf.Max(1f, new Vector2(to.x, to.z).magnitude);
            for (int i = 0; i < n; i++)
            {
                float yaw = (i - 1) * R.RicochetSpread;
                var dir = (Quaternion.Euler(0f, yaw, 0f) * flat + Vector3.up * up).normalized;
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(go.GetComponent<Collider>());
                go.name = "ricochet bolt"; go.transform.localScale = Vector3.one * 0.7f; go.GetComponent<Renderer>().sharedMaterial = BoltMat();
                var tr = go.AddComponent<TrailRenderer>(); tr.time = 0.18f; tr.widthMultiplier = 0.45f; tr.sharedMaterial = LineMat(); tr.startColor = new Color(1f, 0.2f, 0.15f, 0.9f); tr.endColor = new Color(1f, 0.1f, 0.1f, 0f);
                go.transform.position = from;
                bolts.Add(new Bolt { Go = go, Pos = from, Vel = dir * R.RicochetSpeed, Life = R.RicochetLife, Dmg = R.BoltDamage(shot) });
            }
            Beat("ricochet", from);
        }

        void StepBolts(float dt)
        {
            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                var b = bolts[i]; b.Life -= dt;
                var step = b.Vel * dt; bool gone = b.Life <= 0f;
                if (!gone && Physics.Raycast(b.Pos, step.normalized, step.magnitude, Level, QueryTriggerInteraction.Ignore)) gone = true;
                b.Pos += step;
                if (!gone && mech && !(SoHealth.Player && SoHealth.Player.Down) && Vector3.Distance(b.Pos, mech.transform.position + Vector3.up * 2.4f) < 2.2f) { HurtMech(b.Dmg, b.Pos); gone = true; }
                if (gone) { if (b.Go) Destroy(b.Go); bolts.RemoveAt(i); continue; }
                b.Go.transform.position = b.Pos;
            }
        }

        void StepLobs(float dt)
        {
            for (int i = lobs.Count - 1; i >= 0; i--)
            {
                var l = lobs[i]; l.T += dt / R.LobFlight;
                if (!l.Go) { lobs.RemoveAt(i); continue; }
                float k = Mathf.Clamp01(l.T);
                var p = Vector3.Lerp(l.From, l.To, k) + Vector3.up * (4f * 8f * k * (1f - k));
                l.Go.transform.position = p; l.Go.transform.Rotate(220f * dt, 90f * dt, 0f, Space.Self);
                if (k < 1f) continue;
                // the burst: 26 within 3 m, 14 within 7 m, to mechs only
                if (mech && !(SoHealth.Player && SoHealth.Player.Down))
                {
                    float dmg = R.Lob(Vector3.Distance(Flat3(mech.transform.position), Flat3(l.To)));
                    if (dmg > 0f) HurtMech(dmg, l.To);
                }
                var fx = SoDroneFx.Get(); fx.Hit(l.To + Vector3.up * 0.5f, Vector3.up, 60f); fx.Death(l.To + Vector3.up, Vector3.up * 3f);
                waveAt = l.To; waveT = 0f; waveMax = R.LobFar;
                Shake(0.5f);
                Beat(l.Drone ? "throw land" : "hurl land", l.To);
                Destroy(l.Go); lobs.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------------ the mech

        void HurtMech(float dmg, Vector3 from)
        {
            var h = SoHealth.Player; if (!h || h.Down) return;
            h.Damage(dmg, from);
            Beat("hit mech", mech ? mech.transform.position : from);
            if (cam) cam.Shake(0.5f, 0.3f);
        }

        void Shove(Vector3 v, float secs) { shoveV = v / Mathf.Max(0.05f, secs); shoveT = secs; }

        void StepShove(float dt)
        {
            if (shoveT <= 0f || !mcc || !mcc.enabled) return;
            shoveT -= dt;
            mcc.Move(shoveV * dt);
        }

        // Its body is solid to the mech (the mech's own layer passes the drone layer): push the mech out of its round.
        void BodyBlock()
        {
            if (!mcc || !mcc.enabled) return;
            var mp = mech.transform.position; var o = mp - transform.position; float dy = mp.y - transform.position.y; o.y = 0f;
            float min = Rad + mcc.radius * mech.transform.lossyScale.x;
            if (dy > H * 0.85f || dy < -3f || o.magnitude >= min) return;
            var n = o.sqrMagnitude > 0.01f ? o.normalized : -transform.forward;
            mcc.Move(n * (min - o.magnitude));
        }

        bool Grounded() => mcc && mcc.isGrounded;

        bool Sees(Vector3 mp) => !Physics.Linecast(transform.position + Vector3.up * H * 0.6f, mp + Vector3.up * 2.4f, Level, QueryTriggerInteraction.Ignore);

        // ------------------------------------------------------------------ movement

        void Face(Vector3 at, float rate, float dt)
        {
            var d = at - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), rate * Mathf.Rad2Deg * dt);
        }

        Vector3 Dir(Vector3 at) { var d = at - transform.position; d.y = 0f; return d.sqrMagnitude > 0.01f ? d.normalized : transform.forward; }

        // One step on its floor: slides along walls, climbs at most 1.5 m, never walks off a drop of more than 6 m. False when a wall stopped it.
        bool Step(Vector3 v, float dt, bool charging = false)
        {
            var d = v * dt; if (d.sqrMagnitude < 1e-6f) return true;
            var p = transform.position; bool clear = true;
            var c = p + Vector3.up * (H * 0.5f);
            if (Physics.SphereCast(c, Rad * 0.6f, d.normalized, out var w, d.magnitude + Rad * 0.4f, Level, QueryTriggerInteraction.Ignore))
            {
                clear = false;
                var n = w.normal; n.y = 0f;
                if (n.sqrMagnitude > 0.01f) d -= Vector3.Project(d, n.normalized);
            }
            var q = p + d;
            if (!Physics.Raycast(q + Vector3.up * 3f, Vector3.down, out var g, 9f, Level, QueryTriggerInteraction.Ignore)) return false;
            if (g.point.y - p.y > 1.5f) return false;
            q.y = Mathf.MoveTowards(p.y, g.point.y, 12f * dt + 0.2f);
            transform.position = q;
            gait += d.magnitude / (H * 0.55f);
            // a charge slides along what it brushes and stops only on a wall it meets head on (it keeps under a third of its speed)
            return charging ? d.magnitude >= v.magnitude * dt * 0.33f : clear;
        }

        Vector3 Floor(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 6f, Vector3.down, out var h, 30f, Level, QueryTriggerInteraction.Ignore)) return h.point;
            return p;
        }

        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
        static Vector3 Flat3(Vector3 a) => new Vector3(a.x, 0f, a.z);

        void Shake(float a) { shake = Mathf.Max(shake, 0.25f); if (cam && !SoDroneFx.Reduced) { cam.Shake(a, 0.4f); cam.Punch(a * 0.6f, 0f); } }

        void Beat(string what, Vector3 at)
        {
            counts.TryGetValue(what, out int n); counts[what] = n + 1;
            OnBeat?.Invoke(what, at);
        }

        // ------------------------------------------------------------------ the view (plain and readable; the juicer adds the feel)

        void BuildView(GameObject prefab)
        {
            mpb = new MaterialPropertyBlock();
            view = new GameObject("view").transform; view.SetParent(transform, false);
            if (prefab)
            {
                model = Instantiate(prefab, view).transform; model.name = "so_juggernaut";
                model.localScale = Vector3.one * (H / SoJuggernautModel.BuiltHeight);
            }
            else model = SoJuggernautModel.Stand(view).transform;
            foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var r in model.GetComponentsInChildren<Renderer>()) { r.gameObject.layer = SoDrone.Layer; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
            body = Find("body"); torso = Find("torso"); upper = Find("SuperUpperArm"); fore = Find("SuperForearm"); small = Find("SmallArm");
            thighR = Find("ThighR"); thighL = Find("ThighL"); head = Find("Head");
            superHand = Find("held anchor super"); smallHand = Find("held anchor small");
            for (int i = 0; i < 5; i++) plates[i] = Find("shield plate " + i);
            var pr = new List<Renderer>(); foreach (var p in plates) if (p) pr.AddRange(p.GetComponentsInChildren<Renderer>()); plateR = pr.ToArray();
            foreach (var tr in new[] { body, torso, upper, fore, small, thighR, thighL, head }) if (tr) rest[tr] = tr.localRotation;
            for (int i = 0; i < 5; i++) if (plates[i]) rest[plates[i]] = plates[i].localRotation;
            // the chest core: a glowing ball on the chest front, dim while shut, bright pink-white while open
            var cg = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(cg.GetComponent<Collider>()); cg.name = "chest core";
            core = cg.transform; core.SetParent(torso ? torso : view, true);
            core.position = transform.position + Vector3.up * H * 0.55f + transform.forward * Rad * 0.85f;
            core.localScale = Vector3.one * (H * 0.16f) / Mathf.Max(0.0001f, core.parent.lossyScale.x);
            coreR = cg.GetComponent<Renderer>(); coreR.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            // tells: rings on the ground, the charge lane, the landing streak, tethers to its drones
            tellRing = new Ring(transform, "tell ring"); tellFill = new Ring(transform, "tell fill"); waveRing = new Ring(transform, "wave ring"); landRing = new Ring(transform, "land ring");
            streak = Line("landing streak", 2.2f); streak.positionCount = 2;
            lane = Line("charge lane", 1f); lane.positionCount = 2; lane.enabled = false;
        }

        Transform Find(string n)
        {
            foreach (var tr in model.GetComponentsInChildren<Transform>(true)) if (tr.name == n) return tr;
            return null;
        }

        LineRenderer Line(string n, float w)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false);
            var l = go.AddComponent<LineRenderer>(); l.useWorldSpace = true; l.widthMultiplier = w; l.sharedMaterial = LineMat();
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.numCapVertices = 2;
            return l;
        }

        static Material LineMat() { if (!lineMat) lineMat = new Material(Shader.Find("Sprites/Default")); return lineMat; }
        static Material BoltMat() { if (!boltMat) { boltMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); boltMat.SetColor("_BaseColor", new Color(1f, 0.25f, 0.2f)); } return boltMat; }
        static Material slabMat;
        static Material SlabMat() { if (!slabMat) slabMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.42f, 0.4f, 0.38f) }; return slabMat; }

        static readonly Color Red = new Color(1f, 0.14f, 0.1f, 0.95f), RedSoft = new Color(1f, 0.14f, 0.1f, 0.55f);

        // Every attack's tell: a red ring where it lands that fills as the tell runs (and goes white when locked), the charge's lane, tethers.
        void DrawTells()
        {
            float k;
            switch (move)
            {
                case Move.SmashTell:
                    k = moveT / R.SmashTell; bool lockS = moveT >= R.SmashTell - R.SmashLock;
                    tellRing.Draw(ringAt, R.SmashR, lockS ? Color.white : Red, 0.4f); tellFill.Draw(ringAt, R.WaveR * k, RedSoft, 0.2f); break;
                case Move.Hold:
                    k = moveT / R.HoldTime; bool lockH = moveT >= R.HoldTime - R.HurlLock;
                    tellRing.Draw(ringAt, R.LobFar, lockH ? Color.white : Red, 0.35f); tellFill.Draw(ringAt, R.LobNear + (R.LobFar - R.LobNear) * k, RedSoft, 0.2f); break;
                case Move.HurlTell:
                    k = moveT / R.HurlTell; bool lockR = moveT >= R.HurlTell - R.HurlLock;
                    tellRing.Draw(ringAt, R.LobFar, lockR ? Color.white : Red, 0.35f); tellFill.Draw(ringAt, R.LobFar * k, RedSoft, 0.2f); break;
                case Move.BashTell:
                    k = moveT / R.ShoulderTell;
                    tellRing.Draw(Floor(transform.position), R.ShoulderR + Rad * 0.5f, Red, 0.45f); tellFill.Draw(Floor(transform.position), (R.ShoulderR + Rad * 0.5f) * k, RedSoft, 0.25f); break;
                case Move.ChargeTell:
                    tellRing.Off(); tellFill.Off();
                    break;
                default: tellRing.Off(); tellFill.Off(); break;
            }
            if (lane)
            {
                bool on = move == Move.ChargeTell;
                lane.enabled = on;
                if (on)
                {
                    var a = transform.position + Vector3.up * 0.4f; var dir = move == Move.ChargeTell ? Dir(mech.transform.position) : chargeDir;
                    lane.SetPosition(0, a); lane.SetPosition(1, a + dir * (R.ChargeSpeed * R.ChargeTime));
                    lane.widthMultiplier = Rad * 2f;
                    float p = moveT / R.ChargeTell; lane.startColor = lane.endColor = new Color(1f, 0.12f, 0.1f, 0.25f + 0.45f * p);
                }
            }
            // tethers: a red line from its chest to every drone it called (and to the one it reaches for)
            int ti = 0;
            var chest = transform.position + Vector3.up * H * 0.7f;
            foreach (var d in own)
            {
                if (!d || d.Dead || d.Lifting) continue;
                if (ti >= tethers.Count) { var l = Line("tether", 0.25f); l.positionCount = 2; tethers.Add(l); }
                var tl = tethers[ti++]; tl.enabled = true; tl.SetPosition(0, chest); tl.SetPosition(1, d.transform.position);
                float a = 0.35f + 0.25f * Mathf.Sin(Time.time * 6f + ti);
                tl.startColor = new Color(1f, 0.15f, 0.1f, a); tl.endColor = new Color(1f, 0.15f, 0.1f, a * 0.5f);
                tl.widthMultiplier = move == Move.GrabTell && d == held ? 0.6f : 0.25f;
            }
            if (move == Move.GrabTell && held && !own.Contains(held))
            {
                if (ti >= tethers.Count) { var l = Line("tether", 0.6f); l.positionCount = 2; tethers.Add(l); }
                var tl = tethers[ti++]; tl.enabled = true; tl.SetPosition(0, chest); tl.SetPosition(1, held.transform.position); tl.startColor = tl.endColor = Red; tl.widthMultiplier = 0.6f;
            }
            for (; ti < tethers.Count; ti++) tethers[ti].enabled = false;
        }

        void StepWave(float dt)
        {
            if (waveT < 0f) { waveRing.Off(); return; }
            waveT += dt; float r = waveT * R.WaveSpeed;
            if (r > waveMax) { waveT = -1f; waveRing.Off(); return; }
            waveRing.Draw(waveAt, r, new Color(1f, 0.6f, 0.4f, 1f - r / waveMax), 0.6f);
        }

        // A plain pose on Hardlight's pivots: a knuckle walk, the lean of a charge, arms up for the smash, the shield arm across the chest,
        // the small arm overhead holding a drone, the super arm up with the slab, the shoulder drop, a roar. Hand-set angles, no Hardlight pose maths.
        void Pose(float dt)
        {
            if (!view) return;
            float stride = Mathf.Sin(gait * Mathf.PI), walkK = Mathf.Clamp01(speedNow / R.Walk);
            Vector3 up = Vector3.zero, sm = Vector3.zero; float lean = 18f * walkK, roll = 0f, hip = 18f * walkK * stride, plate = 0f, bob = 0f;
            switch (move)
            {
                case Move.ChargeTell: lean = 35f * Mathf.Clamp01(moveT / R.ChargeTell); up = new Vector3(20f, 0f, 0f); break;
                case Move.Charge: lean = 40f; hip = 30f * Mathf.Sin(moveT * 14f); up = new Vector3(30f * Mathf.Sin(moveT * 14f + Mathf.PI), 0f, 0f); bob = Mathf.Abs(Mathf.Sin(moveT * 14f)) * 0.5f; break;
                case Move.Recover: lean = 40f * (1f - moveT / R.ChargeRecover); break;
                case Move.BlockTell: up = new Vector3(-70f, 0f, 0f) * Mathf.Clamp01(moveT / R.BlockTell); plate = Mathf.Clamp01(moveT / R.BlockTell); break;
                case Move.Block: up = new Vector3(-70f, 0f, 0f); plate = 1f; lean = 8f; break;
                case Move.SmashTell: { float k = Mathf.Clamp01(moveT / R.SmashTell); up = sm = new Vector3(-150f * k, 0f, 0f); lean = -15f * k; break; }
                case Move.SmashOut: up = sm = new Vector3(-40f * (1f - moveT / 0.6f), 0f, 0f); lean = 45f * (1f - moveT / 0.6f); break;
                case Move.GrabTell: sm = new Vector3(-95f * Mathf.Clamp01(moveT / R.GrabTell), 0f, 0f); lean = 20f; break;
                case Move.Hold: sm = new Vector3(-165f, 0f, 0f); lean = -6f; break;
                case Move.HurlTell: up = new Vector3(-165f * Mathf.Clamp01(moveT / 0.5f), 0f, 0f); lean = -10f; break;
                case Move.Call: lean = -22f * Mathf.Sin(Mathf.Clamp01(moveT / R.CallTell) * Mathf.PI); break;
                case Move.BashTell: roll = 22f * Mathf.Clamp01(moveT / R.ShoulderTell); lean = 25f; break;
                case Move.Stagger: lean = -18f * (1f - moveT / R.Stagger); roll = 8f * Mathf.Sin(moveT * 30f) * (1f - moveT / R.Stagger); break;
                case Move.Dead: lean = 10f; break;
            }
            if (move == Move.Walk) up = new Vector3(-22f * walkK * Mathf.Sin(gait * Mathf.PI + Mathf.PI), 0f, 0f);
            Set(body, new Vector3(lean, 0f, roll)); Set(upper, up); Set(small, sm);
            Set(thighR, new Vector3(-hip, 0f, 0f)); Set(thighL, new Vector3(hip, 0f, 0f));
            Set(head, new Vector3(-lean * 0.6f, 0f, 0f));
            if (model) model.localPosition = Vector3.up * (bob + Mathf.Abs(stride) * 0.25f * walkK) + (shake > 0f ? Random.insideUnitSphere * 0.15f : Vector3.zero);
            for (int i = 0; i < 5; i++)
                if (plates[i] && fore)
                {
                    plates[i].localPosition = Hardlight.Runtime.JuggernautBody.ShieldPlatePos(i, plate);
                    plates[i].localRotation = Hardlight.Runtime.JuggernautBody.ShieldPlateRot(i, plate);
                }
            // ricochet plates glow red; the core lights while open; a hit flashes the core white
            if (plateR != null)
            {
                mpb.Clear(); mpb.SetColor("_BaseColor", Ricocheting ? new Color(2.2f, 0.35f, 0.3f) : Color.white);
                foreach (var r in plateR) if (r) r.SetPropertyBlock(mpb);
            }
            if (coreR)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 12f);
                var c = Dead ? new Color(0.1f, 0.05f, 0.05f) : CoreOpen ? Color.Lerp(new Color(1f, 0.3f, 0.6f), Color.white, pulse * 0.6f) * 2.5f : new Color(0.35f, 0.08f, 0.12f);
                if (flash > 0f && !Dead) c = Color.Lerp(c, Color.white * 3f, flash / 0.12f);
                coreR.material.SetColor("_BaseColor", c);
                core.localScale = Vector3.one * (H * (CoreOpen ? 0.2f : 0.14f)) / Mathf.Max(0.0001f, core.parent.lossyScale.x);
            }
        }

        void LateUpdate()
        {
            // the held drone rides the small hand; the slab the super hand
            if (held && (move == Move.Hold || (move == Move.GrabTell && moveT >= R.GrabTell * 0.7f)))
                held.transform.position = smallHand ? smallHand.position : transform.position + Vector3.up * H * 1.1f;
            if (slab && move == Move.HurlTell)
                slab.transform.position = superHand ? superHand.position + Vector3.up * 1f : transform.position + Vector3.up * H * 1.15f;
        }

        void Set(Transform tr, Vector3 euler) { if (tr && rest.TryGetValue(tr, out var q)) tr.localRotation = Quaternion.Euler(euler) * q; }

        // A flat ring on the ground (48 segments), drawn at y + 0.35.
        sealed class Ring
        {
            readonly LineRenderer l; readonly Vector3[] pts = new Vector3[49];
            public Ring(Transform parent, string name)
            {
                var go = new GameObject(name); go.transform.SetParent(parent, false);
                l = go.AddComponent<LineRenderer>(); l.useWorldSpace = true; l.positionCount = 49; l.sharedMaterial = LineMat();
                l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.enabled = false;
            }
            public void Draw(Vector3 c, float r, Color col, float w)
            {
                if (r < 0.1f) { Off(); return; }
                for (int i = 0; i < 49; i++) { float a = i / 48f * Mathf.PI * 2f; pts[i] = new Vector3(c.x + Mathf.Cos(a) * r, c.y + 0.35f, c.z + Mathf.Sin(a) * r); }
                l.SetPositions(pts); l.widthMultiplier = w; l.startColor = l.endColor = col; l.enabled = true;
            }
            public void Off() { if (l) l.enabled = false; }
        }

        // ------------------------------------------------------------------ plain boss bar (only while the game HUD is off; SoGameHud draws its own)

        void OnGUI()
        {
            if (SoGameHud.On || SoInput.HideUi || Dead && deadT > 4f) return;
            var sz = SoUi.Begin();
            var r = new Rect(sz.x * 0.5f - 300f, sz.y - 96f, 600f, 22f);
            if (!landed)
            {
                GUI.Label(new Rect(r.x, r.y - 6f, r.width, 30f), $"<color=#ff3b30><b>JUGGERNAUT INBOUND  {LandIn:0.0}</b></color>", SoUi.Small);
                return;
            }
            SoUi.Fill(new Rect(r.x - 3f, r.y + 22f, r.width + 6f, 18f), new Color(0.05f, 0.03f, 0.06f, 0.85f));
            SoUi.Fill(new Rect(r.x, r.y + 25f, r.width * Hp / MaxHp, 12f), CoreOpen ? new Color(1f, 0.5f, 0.75f) : new Color(0.9f, 0.15f, 0.12f));
            for (int i = 1; i <= 2; i++) SoUi.Fill(new Rect(r.x + r.width * i / 3f - 1f, r.y + 23f, 2f, 16f), Color.white);
            string tag = Dead ? "DOWN" : Blocking ? (Ricocheting ? "RICOCHET BLOCK" : "BLOCKING") : CoreOpen ? "CORE OPEN" : Enraged ? "ENRAGED" : "PHASE " + (Phase + 1);
            GUI.Label(new Rect(r.x, r.y - 4f, r.width, 26f), $"<b>{Name}</b>   {Hp:0} / {MaxHp:0}   {tag}", SoUi.Small);
        }

        // ------------------------------------------------------------------ console

        [SoCommand("boss", "the Juggernaut: kill, hp <n>, stagger, status", Args = "kill|hp|stagger|status")]
        static string Cmd(string[] a)
        {
            var j = Instance;
            if (!j) return "no Juggernaut (it lands 8 s after the Uplink is activated: uplink activate)";
            switch (a.Length > 0 ? a[0] : "status")
            {
                case "kill": return j.DevKill();
                case "stagger": j.Stagger(); return "staggered";
                case "hp":
                    if (!j.landed || a.Length < 2 || !float.TryParse(a[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float h)) return "boss hp <n> (after it lands)";
                    j.target.Health = Mathf.Clamp(h, 0f, j.MaxHp); return $"hp {j.Hp:0}";
            }
            return $"{j.Name} {(j.Landed ? "landed" : "inbound " + j.LandIn.ToString("0.0") + " s")}, hp {j.Hp:0}/{j.MaxHp:0}, phase {j.Phase}, move {j.MoveName}, core {(j.CoreOpen ? "open" : "shut")}, drones {j.CalledAlive}";
        }
    }
}

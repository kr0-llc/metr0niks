using System.Collections.Generic;
using UnityEngine;
using static Hardlight.Runtime.Garage.GarageKit;

namespace Hardlight.Runtime.Garage
{
    // The crew in the garage bay at work (kr0 2026-11-08: "add some npcs in the background of the garage that sometimes walk around or
    // work"; Garage finish slice b: the named crew at their places, lore place.garage). Transform motion only, on unscaled time; nothing
    // reads the sim. Walkers pace a short line behind the mech and pause at each end. The named crew work at their stations: Spooky J
    // welds at his bench (the arc burns in bursts and throws real sparks), Dz33 types at her rig of screens, Dao sorts parts at their
    // counter. Each looks up and lifts an arm when their tab opens (Beat); Dao rings the register on a buy (Ring). Reduced effects: still.
    public sealed class GarageCrew : MonoBehaviour
    {
        public enum Work { Tablet, Weld, Crouch, Rig, Counter }   // Rig (Dz33), Counter (Dao) appended; Weld is Spooky J's bench

        /// A built crew figure: the root (feet), the head on its neck pivot and the two arms on their shoulder pivots (rest = identity).
        public sealed class Figure
        {
            public Transform Root, Head, ArmL, ArmR;
            /// A canon standee (round 3): the card the cut-out hangs on, its renderer and size. Null on a block figure.
            public Transform Card; public SpriteRenderer Art; public float Height, Width;
            /// What the standee does this frame: a hop (m), a lean toward the lens and a roll (degrees), a breath (scale), a tint.
            public float Hop, Lean, Roll, Breath; public Color Tint = Color.white;
        }

        sealed class Walker { public Transform T; public Vector3 A, B; public float Speed, Pause, Phase; public float BaseY; }
        sealed class Worker { public Transform T; public Work Kind; public float Yaw, Phase; public Vector3 Pos; public Light Arc; public Transform Spark, Hand; public Figure Fig; public float BeatT = -1f; }

        readonly List<Walker> walkers = new List<Walker>();
        readonly List<Worker> workers = new List<Worker>();
        public int Walkers => walkers.Count;
        public int Workers => workers.Count;
        /// The welder's sparks and puffs go through the bay's pooled particles (set by GarageStage).
        public GarageAmbient Ambient;
        /// Dao's register drawer (set by GarageStage); Ring slides it out.
        public Transform Drawer; Vector3 drawerAt; float ringT = -1f;
        /// 0..1 while the welder's arc burns (GarageFx's crackle follows it).
        public float ArcLevel { get; private set; }
        public const float BeatTime = 1.4f, RingTime = 0.75f;
        bool wasReduced, weldOn;

        // A walker paces a to b and back, `speed` m/s, `pause` s at each end. Points are in the stage's local frame, on the floor.
        public void AddWalker(Transform t, Vector3 a, Vector3 b, float speed, float pause, float phase)
        {
            walkers.Add(new Walker { T = t, A = a, B = b, Speed = speed, Pause = pause, Phase = phase, BaseY = t.localPosition.y });
            Pose(walkers[walkers.Count - 1], 0f);
        }

        public void AddWorker(Transform t, Work kind, float phase, Light arc = null, Transform spark = null, Transform hand = null)
            => workers.Add(new Worker { T = t, Kind = kind, Yaw = t.localEulerAngles.y, Phase = phase, Pos = t.localPosition, Arc = arc, Spark = spark, Hand = hand });

        /// A named crew member at their station.
        public void AddCrew(Figure f, Work kind, float phase, Light arc = null)
            => workers.Add(new Worker { T = f.Root, Kind = kind, Yaw = f.Root.localEulerAngles.y, Phase = phase, Pos = f.Root.localPosition, Arc = arc, Fig = f });

        /// The figure working this station, or null.
        public Figure At(Work kind) { foreach (var k in workers) if (k.Kind == kind) return k.Fig; return null; }

        /// The crew member at this station looks up and lifts an arm (their tab opened). Reduced effects: nothing moves.
        public void Beat(Work kind) { foreach (var k in workers) if (k.Kind == kind) k.BeatT = 0f; }

        /// Dao rings up a buy: the register drawer slides out and back, their hand comes down on the counter.
        public void Ring() { ringT = 0f; }

        // Where a walker is at time t: there and back along A-B, with a pause at each end. Pure, so EditMode can check it stays on the line.
        public static Vector3 WalkAt(Vector3 a, Vector3 b, float speed, float pause, float t, out Vector3 heading, out bool moving)
        {
            float len = Vector3.Distance(a, b), leg = len / Mathf.Max(0.01f, speed), cycle = 2f * (leg + pause);
            float u = Mathf.Repeat(t, cycle);
            if (u < leg) { heading = (b - a).normalized; moving = true; return Vector3.Lerp(a, b, u / leg); }
            u -= leg;
            if (u < pause) { heading = (b - a).normalized; moving = false; return b; }
            u -= pause;
            if (u < leg) { heading = (a - b).normalized; moving = true; return Vector3.Lerp(b, a, u / leg); }
            heading = (a - b).normalized; moving = false; return a;
        }

        /// A beat's swing, 0..1..0 over BeatTime (sin ease).
        public static float BeatEnv(float t) => t < 0f || t >= BeatTime ? 0f : Mathf.Sin(Mathf.PI * t / BeatTime);

        void Pose(Walker w, float t)
        {
            var p = WalkAt(w.A, w.B, w.Speed, w.Pause, t + w.Phase, out var h, out bool moving);
            p.y = w.BaseY + (moving ? Mathf.Abs(Mathf.Sin((t + w.Phase) * 7f)) * 0.12f : 0f);   // a step bob
            w.T.localPosition = p;
            if (h.sqrMagnitude > 1e-4f)
            {
                var want = Quaternion.LookRotation(-h, Vector3.up);                              // a crew figure faces its local -Z
                w.T.localRotation = Quaternion.RotateTowards(w.T.localRotation, want, 240f * Mathf.Max(Time.unscaledDeltaTime, 1f / 60f));
            }
        }

        void Update()
        {
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            bool reduced = Feel.FeelSettings.Reduced;
            if (reduced)
            {
                if (!wasReduced) { wasReduced = true; Rest(); }
                ArcLevel = 0f; return;                                                       // everyone holds still; the arc glows steady and dim
            }
            wasReduced = false;
            foreach (var w in walkers) if (w.T != null) Pose(w, t);
            foreach (var k in workers)
            {
                if (k.T == null) continue;
                float s = t + k.Phase;
                float env = 0f;
                if (k.BeatT >= 0f) { k.BeatT += dt; env = BeatEnv(k.BeatT); if (k.BeatT >= BeatTime) k.BeatT = -1f; }
                switch (k.Kind)
                {
                    case Work.Tablet:   // turns between the mech and the tablet, taps it now and then
                        k.T.localRotation = Quaternion.Euler(0, k.Yaw + Mathf.Sin(s * 0.45f) * 28f, 0);
                        if (k.Hand != null) k.Hand.localScale = Vector3.one * (Mathf.Repeat(s, 1.7f) < 0.18f ? 0.85f : 1f);
                        break;
                    case Work.Weld: Weld(k, s, env); break;
                    case Work.Crouch:   // bobs over the part
                        k.T.localPosition = k.Pos + Vector3.up * (Mathf.Sin(s * 1.6f) * 0.12f);
                        k.T.localRotation = Quaternion.Euler(Mathf.Sin(s * 1.6f) * 4f, k.Yaw, 0);
                        break;
                    case Work.Rig: Rig(k, s, env); break;
                    case Work.Counter: Counter(k, s, env, dt); break;
                }
            }
        }

        // Spooky J: the arc burns in bursts (2.2 s of every 3.2), the torch hand circles the seam, his head bowed to it; between bursts he
        // lifts the torch and looks the weld over. His beat: the arc goes out, he looks up and raises his free hand.
        void Weld(Worker k, float s, float env)
        {
            bool on = Mathf.Repeat(s, 3.2f) < 2.2f && env <= 0f;
            float f = on ? 0.55f + 0.45f * Mathf.PerlinNoise(s * 23f, k.Phase) : 0f;
            ArcLevel = Mathf.MoveTowards(ArcLevel, on ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            if (k.Arc != null) k.Arc.intensity = 3.2f * f;
            if (k.Spark != null) k.Spark.localScale = Vector3.one * (0.12f + 0.3f * f);
            if (on != weldOn) { weldOn = on; if (Ambient != null) Ambient.Weld(on); }
            var fg = k.Fig; if (fg == null) return;
            if (fg.Card != null) { Breathe(fg, s, env, k.Phase); fg.Tint = Color.Lerp(Color.white, new Color(0.82f, 0.97f, 1f), 0.6f * f); }   // the arc lights him cyan
            float lift = on ? 0f : 1f;
            fg.ArmR.localRotation = Quaternion.Euler(on ? Mathf.Sin(s * 4.2f) * 5f : -14f, 0f, on ? Mathf.Cos(s * 4.2f) * 4f : 0f);
            fg.ArmL.localRotation = Quaternion.Euler(110f * env, 0f, -25f * env);
            fg.Head.localRotation = Quaternion.Euler(Mathf.Lerp(-18f + 8f * lift, 6f, env), Mathf.Lerp(Mathf.Sin(s * 0.3f) * 8f * lift, 0f, env), 0f);
        }

        // Dz33: two-handed typing, her head sweeping across her screens. Her beat: she turns to the lens and lifts the cyan wrist rig.
        void Rig(Worker k, float s, float env)
        {
            var fg = k.Fig; if (fg == null) return;
            if (fg.Card != null)   // her screens glow on her: a cool cyan wash that flickers with the scrolling lines
            {
                Breathe(fg, s, env, k.Phase);
                float glow = 0.22f + 0.08f * Mathf.PerlinNoise(s * 3.1f, 7.3f);
                fg.Tint = Color.Lerp(Color.white, new Color(0.7f, 0.93f, 1f), glow);
            }
            float typing = 1f - env;
            fg.ArmL.localRotation = Quaternion.Euler(Mathf.Sin(s * 6.5f) * 3f * typing + 120f * env, 0f, -20f * env);
            fg.ArmR.localRotation = Quaternion.Euler(Mathf.Sin(s * 6.5f + 1.7f) * 3f * typing, 0f, 0f);
            fg.Head.localRotation = Quaternion.Euler(Mathf.Lerp(-6f, 4f, env), Mathf.Lerp(Mathf.Sin(s * 0.5f) * 22f, 0f, env), 0f);
        }

        // Dao: sorts parts from the crate to the counter, nodding over them. Their beat: they lean in with a hand up (the contract); a buy
        // brings their hand down on the register as the drawer slides out.
        void Counter(Worker k, float s, float env, float dt)
        {
            var fg = k.Fig; if (fg == null) return;
            if (fg.Card != null) { Breathe(fg, s, env, k.Phase); fg.Tint = Color.Lerp(Color.white, new Color(1f, 0.93f, 0.8f), 0.25f); }   // the desk lamp's warm light
            float ring = 0f;
            if (ringT >= 0f)
            {
                ringT += dt;
                ring = ringT < 0.08f ? ringT / 0.08f : ringT < 0.45f ? 1f : Mathf.Clamp01(1f - (ringT - 0.45f) / 0.3f);
                if (ringT >= RingTime) { ringT = -1f; ring = 0f; }
                if (Drawer != null) Drawer.localPosition = drawerAt + Vector3.back * (0.55f * ring);
            }
            if (fg.Card != null) fg.Hop += 0.14f * ring;   // a little bounce as they ring it up
            fg.ArmR.localRotation = Quaternion.Euler(Mathf.Lerp(Mathf.Sin(s * 0.8f) * 14f, 115f, env) + 30f * ring, 0f, Mathf.Sin(s * 0.4f) * 8f * (1f - env));
            fg.ArmL.localRotation = Quaternion.Euler(18f, 0f, 0f);
            fg.Head.localRotation = Quaternion.Euler(Mathf.Lerp(-10f + Mathf.Sin(s * 0.8f) * 6f, 5f, env), 0f, 0f);
            k.T.localRotation = Quaternion.Euler(-6f * env, k.Yaw, 0f);
        }

        // ---- canon standees (garage round 3: the named crew as their canon cut-outs, comic-diorama style)

        public const string StandeeFolder = "Ui/Garage/Crew/";
        /// True when the canon crew cut-outs are in the build (then the bay shows only the named crew).
        public static bool HasStandees => StandeeSprite("spooky-j") != null;
        /// The breath (scale y), the sway (roll, degrees) and the beat's hop (m) and lean (degrees) of a standee.
        public const float StandeeBreath = 0.012f, StandeeSway = 1.1f, StandeeHop = 0.45f, StandeeLean = 7f;
        /// Where the boots meet the floor in the cut-out (the floor shadow is under them), as a share of its height.
        public const float StandeeFootV = 0.035f;
        static readonly Dictionary<string, Sprite> standeeSprites = new Dictionary<string, Sprite>();

        /// The canon standee art for a file (cached), or null when it is missing (the caller builds the block figure).
        public static Sprite StandeeSprite(string file)
        {
            if (standeeSprites.TryGetValue(file, out var sp) && sp != null) return sp;
            var tex = Resources.Load<Texture2D>(StandeeFolder + file);
            if (tex == null) return null;
            tex.wrapMode = TextureWrapMode.Clamp;
            sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, StandeeFootV), tex.height, 0, SpriteMeshType.FullRect);
            sp.name = "standee " + file;
            standeeSprites[file] = sp;
            return sp;
        }

        /// A named crew member as their canon standee: the 3/4-front cut-out on an upright card, boots on the floor at `foot`, `height`
        /// metres tall (the bay's props are built for crew about 4.8 m tall beside the 8 m frame), turned to the lens every frame around Y
        /// only. Head and arms are empty pivots so the station code runs unchanged. Null when the art is missing.
        public static Figure Standee(Transform parent, string name, string file, Vector3 foot, float height)
        {
            var sp = StandeeSprite(file); if (sp == null) return null;
            var g = new GameObject(name).transform; g.SetParent(parent, false); g.localPosition = foot;
            var card = new GameObject("standee").transform; card.SetParent(g, false);
            var sr = card.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; sr.receiveShadows = false;
            var cut = StandeeMaterial(sp); if (cut != null) sr.sharedMaterial = cut;   // writes depth, so the ink outline draws the cut-out's edge, not the wall behind it
            card.localScale = Vector3.one * height;   // the sprite is one unit tall
            var f = new Figure { Root = g, Card = card, Art = sr, Height = height, Width = height * sp.rect.width / sp.rect.height };
            f.Head = Pivot(g, "head"); f.ArmL = Pivot(g, "arm"); f.ArmR = Pivot(g, "arm");
            return f;
        }

        static readonly Dictionary<Sprite, Material> standeeMats = new Dictionary<Sprite, Material>();
        // An alpha-tested unlit card per cut-out (its own ink is the shading). Null where the shader is absent: the sprite default draws it.
        static Material StandeeMaterial(Sprite sp)
        {
            if (standeeMats.TryGetValue(sp, out var m) && m != null) return m;
            var sh = Hardlight.Runtime.HlShaderRefs.Find("Unlit/Transparent Cutout");
            if (sh == null) return null;
            m = new Material(sh) { name = "garage standee " + sp.name, mainTexture = sp.texture };
            m.SetFloat("_Cutoff", 0.5f);
            standeeMats[sp] = m;
            return m;
        }

        static Transform Pivot(Transform g, string n) { var t = new GameObject(n).transform; t.SetParent(g, false); return t; }

        /// A point on the standee's art (u from its left, v from its foot, 0..1) in the parent's frame, for a camera looking along `look`
        /// (flattened): what GarageStage uses to put Spooky J's sparks at his torch.
        public static Vector3 OnStandee(Vector3 foot, float height, float width, float u, float v, Vector3 look)
        {
            look.y = 0f; if (look.sqrMagnitude < 1e-6f) look = Vector3.forward; look.Normalize();
            var right = Vector3.Cross(Vector3.up, look);   // the lens's right on the floor
            return foot + right * ((u - 0.5f) * width) + Vector3.up * ((v - StandeeFootV) * height);
        }

        // the standee's life this frame: a breath and a slight sway always, a hop and a lean toward the lens on its beat
        static void Breathe(Figure fg, float s, float env, float phase)
        {
            fg.Breath = 1f + StandeeBreath * Mathf.Sin(s * 1.7f + phase);
            fg.Roll = StandeeSway * Mathf.Sin(s * 0.55f + phase * 2f);
            fg.Hop = StandeeHop * env * env;
            fg.Lean = StandeeLean * env;
        }

        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null) return;
            foreach (var k in workers)
            {
                var fg = k.Fig; if (fg == null || fg.Card == null) continue;
                var to = cam.transform.position - fg.Card.position; to.y = 0f;
                var face = to.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(-to, Vector3.up) : fg.Card.rotation;
                fg.Card.rotation = face * Quaternion.Euler(-fg.Lean, 0f, fg.Roll);
                fg.Card.localPosition = Vector3.up * fg.Hop;
                fg.Card.localScale = new Vector3(fg.Height, fg.Height * fg.Breath, fg.Height);
                if (fg.Art != null) fg.Art.color = fg.Tint;
            }
        }

        // reduced effects: every figure back to its working pose, the drawer shut, the welder's sparks off
        void Rest()
        {
            foreach (var k in workers)
            {
                k.BeatT = -1f;
                if (k.T != null) { k.T.localPosition = k.Pos; k.T.localRotation = Quaternion.Euler(0, k.Yaw, 0); }
                if (k.Arc != null) k.Arc.intensity = 1.2f;
                if (k.Fig != null) { k.Fig.Hop = k.Fig.Lean = k.Fig.Roll = 0f; k.Fig.Breath = 1f; k.Fig.Tint = Color.white; }
                if (k.Fig != null) { k.Fig.ArmL.localRotation = k.Fig.ArmR.localRotation = Quaternion.identity; k.Fig.Head.localRotation = Quaternion.Euler(k.Kind == Work.Weld ? -14f : -6f, 0f, 0f); }
            }
            ringT = -1f; if (Drawer != null) Drawer.localPosition = drawerAt;
            weldOn = false; if (Ambient != null) Ambient.Weld(false);
        }

        public void SetDrawer(Transform d) { Drawer = d; drawerAt = d != null ? d.localPosition : Vector3.zero; }

        // ---- the named crew, built in the palette of their canon sheets (art/characters/<name>/canon/sheet-v1.jpg)

        const float LegH = 1.9f, TorsoH = 1.8f, Ty = LegH + TorsoH * 0.5f, ShoulderY = Ty + 0.72f, NeckY = Ty + TorsoH * 0.5f;

        // the common body: legs (upper and lower colours), boots, torso, two arms on shoulder pivots (hands at the given figure-local
        // points), and a head on a neck pivot. Faces local -Z.
        static Figure Body(Transform parent, string name, Vector3 foot, float yaw, float scale, Color skin, Color top, Color sleeve, Color upperLeg, Color lowerLeg, Color boot, Color hand, Vector3 handL, Vector3 handR)
        {
            var g = new GameObject(name).transform; g.SetParent(parent, false); g.localPosition = foot; g.localRotation = Quaternion.Euler(0, yaw, 0); g.localScale = Vector3.one * scale;
            var f = new Figure { Root = g };
            var up = Mat(upperLeg); var lo = Mat(lowerLeg); var bt = Mat(boot);
            foreach (int sx in new[] { -1, 1 })
            {
                Box(g, new Vector3(sx * 0.32f, 1.42f, 0), new Vector3(0.54f, 0.96f, 0.56f), up);
                Box(g, new Vector3(sx * 0.32f, 0.6f, 0), new Vector3(0.48f, 0.9f, 0.5f), lo);
                Box(g, new Vector3(sx * 0.32f, 0.18f, -0.12f), new Vector3(0.6f, 0.36f, 0.82f), bt);
            }
            Box(g, new Vector3(0, Ty, 0), new Vector3(1.3f, TorsoH, 0.85f), Mat(top));
            f.ArmL = Arm(g, new Vector3(-0.85f, ShoulderY, 0), handL, Mat(sleeve), Mat(hand));
            f.ArmR = Arm(g, new Vector3(0.85f, ShoulderY, 0), handR, Mat(sleeve), Mat(hand));
            f.Head = new GameObject("head").transform; f.Head.SetParent(g, false); f.Head.localPosition = new Vector3(0, NeckY, 0);
            Box(f.Head, new Vector3(0, 0.12f, 0), new Vector3(0.42f, 0.3f, 0.42f), Mat(skin));                 // neck
            Ball(f.Head, new Vector3(0, 0.62f, 0), new Vector3(0.9f, 0.98f, 0.92f), Mat(skin));
            return f;
        }

        // an arm on its shoulder pivot: upper arm, forearm, hand; the elbow bends toward the front
        static Transform Arm(Transform g, Vector3 shoulder, Vector3 hand, Material sleeve, Material handM)
        {
            var p = new GameObject("arm").transform; p.SetParent(g, false); p.localPosition = shoulder;
            var h = hand - shoulder; var elbow = new Vector3(h.x * 0.45f, h.y * 0.55f, h.z * 0.3f + 0.05f);
            Strut(p, Vector3.zero, elbow, 0.24f, sleeve);
            Strut(p, elbow, h, 0.2f, sleeve);
            Ball(p, h, Vector3.one * 0.36f, handM);
            return p;
        }

        static Vector3 OnArm(Figure f, bool right, float along, Vector3 handL, Vector3 handR)
        {
            var sh = new Vector3(right ? 0.85f : -0.85f, ShoulderY, 0); var h = (right ? handR : handL) - sh;
            return h * along;
        }

        /// Spooky J (ASSET-037): dark skin, a black afro shot with grey, a grey beard, goggles up on his forehead, a grey work shirt under a
        /// khaki apron with a brown tool belt and a pink rag, grey-olive trousers, tan boots. A welding torch in his right hand.
        public static Figure SpookyJ(Transform parent, Vector3 foot, float yaw)
        {
            Vector3 hl = new Vector3(-0.55f, Ty - 0.75f, -0.35f), hr = new Vector3(0.35f, Ty - 0.2f, -1.25f);
            var f = Body(parent, "Spooky J", foot, yaw, 1f, Hex("6a4632"), Hex("8c8a7e"), Hex("8c8a7e"), Hex("6c6a60"), Hex("6c6a60"), Hex("94683f"), Hex("6a4632"), hl, hr);
            var g = f.Root; var apron = Mat(Hex("a89d72"));
            Box(g, new Vector3(0, 2.35f, -0.46f), new Vector3(1.2f, 2.5f, 0.08f), apron, null, false);       // the apron, bib to knee
            Box(g, new Vector3(0, 2.0f, 0), new Vector3(1.38f, 0.22f, 0.92f), Mat(Hex("7a5236")));           // the tool belt
            Box(g, new Vector3(0.66f, 1.75f, 0.05f), new Vector3(0.12f, 0.75f, 0.32f), Mat(Brand.Pink), new Vector3(0, 0, 6), false);   // the pink rag
            Box(g, new Vector3(-0.35f, 1.85f, -0.5f), new Vector3(0.28f, 0.4f, 0.1f), Mat(Hex("d9a640")), null, false);                 // a meter on the belt
            var h = f.Head;
            Ball(h, new Vector3(0, 0.95f, 0.08f), new Vector3(1.5f, 1.25f, 1.45f), Mat(Hex("2b2724")));                                // the afro
            var grey = Mat(Hex("a8a49c"));
            Ball(h, new Vector3(-0.45f, 1.25f, -0.25f), Vector3.one * 0.3f, grey, false); Ball(h, new Vector3(0.38f, 1.4f, -0.1f), Vector3.one * 0.26f, grey, false);
            Ball(h, new Vector3(0.55f, 0.9f, -0.3f), Vector3.one * 0.22f, grey, false);
            Box(h, new Vector3(0, 0.3f, -0.36f), new Vector3(0.68f, 0.34f, 0.3f), Mat(Hex("8f8b84")));                                   // the grey beard
            Box(h, new Vector3(0, 0.95f, -0.02f), new Vector3(1.0f, 0.16f, 0.98f), Mat(Hex("3a3a3a")), null, false);                    // the goggle band
            foreach (int sx in new[] { -1, 1 }) Ball(h, new Vector3(sx * 0.2f, 0.98f, -0.48f), new Vector3(0.3f, 0.24f, 0.16f), Mat(Hex("b8c8cc")), false);
            // the torch: a grip and a nozzle in the right hand, pointing down at the bench
            var hand = OnArm(f, true, 1f, hl, hr);
            Strut(f.ArmR, hand + new Vector3(0, 0.25f, 0.1f), hand + new Vector3(-0.3f, -0.1f, -0.45f), 0.11f, Mat(Hex("c4c8dc")), false);
            return f;
        }

        /// Dz33 (ASSET-038): short, a blonde bob, a dark headset with a mic, a green hoodie, a cyan rig on her left wrist, fingerless
        /// gloves, dark cargo shorts over black leggings, teal sneakers, a laptop on her back with a pink sticker.
        public static Figure Dz33(Transform parent, Vector3 foot, float yaw)
        {
            Vector3 hl = new Vector3(-0.45f, Ty - 0.55f, -1.15f), hr = new Vector3(0.45f, Ty - 0.55f, -1.15f);
            var hoodie = Hex("5c7a46");
            var f = Body(parent, "Dz33", foot, yaw, 0.86f, Hex("f1caa8"), hoodie, hoodie, Hex("4b4b4a"), Hex("26262c"), Hex("6f948a"), Hex("2b2b2b"), hl, hr);
            var g = f.Root;
            Ball(g, new Vector3(0, NeckY + 0.05f, 0.3f), new Vector3(1.0f, 0.5f, 0.6f), Mat(hoodie));                                     // the hood, down
            Box(g, new Vector3(0, Ty - 0.25f, -0.44f), new Vector3(0.7f, 0.4f, 0.06f), Mat(Hex("4e6a3a")), null, false);                // the pouch
            Box(g, new Vector3(0, Ty + 0.1f, 0.55f), new Vector3(1.05f, 1.15f, 0.16f), Mat(Hex("8a8f98")));                              // the laptop on her back
            Box(g, new Vector3(0.2f, Ty + 0.2f, 0.64f), new Vector3(0.32f, 0.26f, 0.03f), Mat(Brand.Pink), null, false);                // its pink sticker
            var wrist = OnArm(f, false, 0.82f, hl, hr);
            Box(f.ArmL, wrist, new Vector3(0.36f, 0.3f, 0.42f), Mat(Hex("38e1ff"), 1.8f), null, false);                                  // the cyan wrist rig
            var h = f.Head; var hair = Mat(Hex("e6c878"));
            Ball(h, new Vector3(0, 0.78f, 0.1f), new Vector3(1.1f, 1.0f, 1.08f), hair);                                                // the bob
            Box(h, new Vector3(0, 0.98f, -0.38f), new Vector3(0.82f, 0.22f, 0.2f), hair, null, false);                                  // the fringe
            var set = Mat(Hex("2d2d33"));
            Box(h, new Vector3(0, 1.2f, 0.05f), new Vector3(1.12f, 0.12f, 0.22f), set, null, false);                                    // the headset band
            foreach (int sx in new[] { -1, 1 }) Cyl(h, new Vector3(sx * 0.56f, 0.62f, 0.02f), 0.22f, 0.16f, set, new Vector3(0, 0, 90), false);
            Strut(h, new Vector3(-0.56f, 0.55f, -0.1f), new Vector3(-0.2f, 0.4f, -0.5f), 0.04f, set, false);                         // the mic
            return f;
        }

        /// Dao Mandela (ASSET-036): brown skin, black cornrows under a headlamp, an olive work jacket with pink patches on both shoulders
        /// over a white tee, a tan satchel on a strap, khaki cargo trousers, tan boots.
        public static Figure Dao(Transform parent, Vector3 foot, float yaw)
        {
            Vector3 hl = new Vector3(-0.6f, Ty - 0.35f, -1.0f), hr = new Vector3(0.55f, Ty - 0.45f, -1.15f);
            var jacket = Hex("77784f");
            var f = Body(parent, "Dao Mandela", foot, yaw, 1f, Hex("9c6b4a"), jacket, jacket, Hex("8a8364"), Hex("8a8364"), Hex("a88b62"), Hex("9c6b4a"), hl, hr);
            var g = f.Root;
            Box(g, new Vector3(0, Ty + 0.15f, -0.44f), new Vector3(0.46f, 1.3f, 0.06f), Mat(Hex("ebe5d8")), null, false);               // the tee under the open jacket
            Strut(g, new Vector3(-0.55f, Ty + 0.8f, -0.46f), new Vector3(0.6f, Ty - 0.75f, -0.46f), 0.07f, Mat(Hex("8a7556")), false);   // the satchel strap
            Box(g, new Vector3(0.78f, Ty - 0.95f, -0.1f), new Vector3(0.36f, 0.75f, 0.95f), Mat(Hex("b9a67c")));                         // the satchel
            foreach (var a in new[] { f.ArmL, f.ArmR })
                Box(a, new Vector3(0, -0.28f, -0.02f), new Vector3(0.52f, 0.3f, 0.52f), Mat(Brand.Pink), null, false);                   // the pink shoulder patches
            var h = f.Head; var hair = Mat(Hex("1d1917"));
            Ball(h, new Vector3(0, 0.82f, 0.04f), new Vector3(0.96f, 0.7f, 0.98f), hair);                                               // the cornrows cap
            for (int i = -1; i <= 1; i++) Box(h, new Vector3(i * 0.22f, 1.0f, 0.04f), new Vector3(0.08f, 0.24f, 0.95f), hair, null, false);
            Box(h, new Vector3(0, 0.88f, -0.02f), new Vector3(0.98f, 0.12f, 0.98f), Mat(Hex("3a3a3a")), null, false);                    // the headlamp band
            Ball(h, new Vector3(0, 0.9f, -0.5f), new Vector3(0.24f, 0.2f, 0.14f), Mat(Hex("ffe6b8"), 1.6f), false);                     // the lamp
            PointLight(h, new Vector3(0, 0.9f, -1.0f), Hex("ffe6b8"), 3.5f, 1.2f);
            return f;
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Voxel2
{
    public enum Voxel2Mode { Viewer, Drive, Catalogue }

    public class FocusTarget
    {
        public string Name;
        public Transform Root;
        public Bounds Bounds;   // world
        public RobotActor Actor; // set for a Voxel Robots target
        public int RobotIndex = -1;
        public RobotBuilder Builder;   // parts placed on the viewer copy
    }

    // Builds the floor, plinths, characters and the mecha on Play. A toy: no rules live here.
    public class Voxel2App : MonoBehaviour
    {
        [SerializeField] PackCatalogue catalogue;
        [SerializeField] Material baseMaterial;     // URP Lit, plain
        [SerializeField] Camera cam;
        public Vector3 objEuler, fbxEuler = new Vector3(-90f, 0f, 0f);   // upright fix for the shipped axes
        public float objYaw, fbxYaw;                                      // which way the model faces
        public const float PlinthSpacing = 7f, PlinthHeight = 0.3f;

        public PackCatalogue Catalogue => catalogue;
        public MechRig Mech { get; private set; }
        public Voxel2Mode Mode { get; private set; } = Voxel2Mode.Viewer;
        public readonly List<FocusTarget> Targets = new List<FocusTarget>();
        public int FocusIndex { get; private set; }
        public ViewerCamera Viewer { get; private set; }
        public ChaseCamera Chase { get; private set; }
        public bool Built { get; private set; }
        public PartThumbnails Thumbs { get; private set; }
        public DriveScheme Scheme { get; private set; } = DriveScheme.ThirdPerson;   // default: camera-relative third person
        public bool CursorLocked { get; private set; }
        public bool ShowHelp { get; set; } = true;
        public string Note { get; private set; } = "";
        public string FbxNote { get; private set; } = "";

        readonly List<Material> owned = new List<Material>();
        bool skipMouse;
        readonly Dictionary<Texture, Material> mats = new Dictionary<Texture, Material>();
        Transform world;
        Material fbxMaterial;
        public bool EmissionOn { get; private set; }
        public MechRig Driven { get; private set; }
        public Transform CityRoot { get; private set; }
        public int CityPieceCount { get; private set; }
        public bool CityOn => CityRoot != null && CityRoot.gameObject.activeSelf;
        readonly Dictionary<Material, Material> urp = new Dictionary<Material, Material>();
        readonly Dictionary<int, MechRig> robotRigs = new Dictionary<int, MechRig>();

        // The packs ship Built-in Standard materials (pink in URP). Pack files stay untouched: views swap in
        // URP Lit copies that carry the same texture, colour and emission.
        public Material UrpFor(Material src)
        {
            if (src == null) return baseMaterial;
            if (src.shader != null && src.shader.name.StartsWith("Universal Render Pipeline")) return src;
            if (!urp.TryGetValue(src, out var m))
            {
                m = new Material(baseMaterial) { name = src.name + " (URP)" };
                m.mainTexture = src.mainTexture;
                m.color = src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white;
                if (src.HasProperty("_EmissionMap") && src.GetTexture("_EmissionMap") != null && src.IsKeywordEnabled("_EMISSION"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetTexture("_EmissionMap", src.GetTexture("_EmissionMap"));
                    m.SetColor("_EmissionColor", src.GetColor("_EmissionColor"));
                }
                urp[src] = m; owned.Add(m);
            }
            return m;
        }

        // URP materials on every renderer, pack lights removed (they would also crowd URP's per-object light limit).
        public void Restyle(GameObject root)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) ms[i] = UrpFor(ms[i]);
                r.sharedMaterials = ms;
            }
            foreach (var l in root.GetComponentsInChildren<Light>(true)) DestroyNow(l);
        }

        static void DestroyNow(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        // Stand an instance on the ground with its bounds centred on (x, z).
        public static void Ground(Transform t, float x, float z)
        {
            bool first = true; Bounds b = default;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            if (first) return;
            t.position += new Vector3(x - b.center.x, -b.min.y, z - b.center.z);
        }

        public void SetEmission(bool on)
        {
            EmissionOn = on;
            if (fbxMaterial != null) fbxMaterial.SetColor("_EmissionColor", on ? Color.white : Color.black);
        }

        void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        void OnDestroy()
        {
            foreach (var m in owned) if (m != null) DestroyImmediate(m);
            Thumbs?.Dispose();
            owned.Clear(); mats.Clear(); urp.Clear();
        }

        public void Configure(PackCatalogue c, Material m, Camera k) { catalogue = c; baseMaterial = m; cam = k; }

        void Start()
        {
            if (!Built) BuildWorld();
            if (GetComponent<Voxel2Ui>() == null) gameObject.AddComponent<Voxel2Ui>();
        }

        public Material MaterialFor(Texture2D tex)
        {
            if (tex == null) return baseMaterial;
            if (!mats.TryGetValue(tex, out var m))
            {
                m = new Material(baseMaterial) { name = tex.name, mainTexture = tex };
                mats[tex] = m; owned.Add(m);
            }
            return m;
        }

        Material Flat(Color c)
        {
            var m = new Material(baseMaterial) { name = "flat" };
            m.mainTexture = null; m.color = c;
            owned.Add(m);
            return m;
        }

        public void BuildWorld()
        {
            if (Built) return;
            Debug.Assert(catalogue != null && baseMaterial != null, "Voxel2App needs a catalogue and a base material", this);
            Built = true;
            Thumbs = new PartThumbnails(this);
            if (cam != null) cam.cullingMask &= ~(1 << PartThumbnails.ThumbLayer);   // thumbnails never reach the scene camera
            world = new GameObject("World").transform; world.SetParent(transform, false);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor"; floor.transform.SetParent(world, false);
            floor.transform.localScale = new Vector3(120f, 0.2f, 120f); floor.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            floor.GetComponent<Renderer>().sharedMaterial = Flat(new Color(0.32f, 0.33f, 0.36f));

            BuildMech();
            float z = 16f, x0 = -(catalogue.people.Length - 1) * 0.5f * PlinthSpacing;
            for (int i = 0; i < catalogue.people.Length; i++) BuildPlinth(catalogue.people[i], new Vector3(x0 + i * PlinthSpacing, 0f, z));

            BuildRobots();
            Driven = Mech;

            Viewer = cam != null ? cam.GetComponent<ViewerCamera>() : null;
            Chase = cam != null ? cam.GetComponent<ChaseCamera>() : null;
            if (Chase != null) { Chase.Target = Mech; Chase.enabled = false; }
            if (Viewer != null) Viewer.enabled = true;
            Mech.gameObject.SetActive(false);   // the Deluxe mech has no animations: hidden until D
            Focus(DefaultTarget());
        }

        public const float RobotRowZ = 0f, RobotSpacing = 4.5f;   // the robots stand along the road
        public static readonly Vector3 DeluxeHome = new Vector3(0f, 0f, 8f);

        void BuildRobots()
        {
            var robots = catalogue.robots;
            float x0 = -(robots.Length - 1) * 0.5f * RobotSpacing;
            for (int i = 0; i < robots.Length; i++)
            {
                var e = robots[i];
                if (e.prefab == null) continue;
                var at = new Vector3(x0 + i * RobotSpacing, 0f, RobotRowZ);
                var root = new GameObject("Robot " + e.name).transform; root.SetParent(world, false); root.position = at;
                var plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                plinth.name = "Plinth"; plinth.transform.SetParent(root, false);
                plinth.transform.localScale = new Vector3(3f, PlinthHeight * 0.5f, 3f);
                plinth.transform.localPosition = new Vector3(0f, PlinthHeight * 0.5f, 0f);
                plinth.GetComponent<Renderer>().sharedMaterial = Flat(new Color(0.18f, 0.18f, 0.2f));
                var inst = Instantiate(e.prefab, root, false);
                inst.name = e.name;
                Restyle(inst);
                Ground(inst.transform, at.x, at.z); inst.transform.position += Vector3.up * PlinthHeight;
                var actor = inst.AddComponent<RobotActor>(); actor.Init(e);
                float h = 2f;
                float top = 0f, bottom = float.MaxValue;
                foreach (var r in inst.GetComponentsInChildren<Renderer>()) { top = Mathf.Max(top, r.bounds.max.y); bottom = Mathf.Min(bottom, r.bounds.min.y); }
                var builder = inst.AddComponent<RobotBuilder>(); builder.Init(this, Mathf.Max(top - bottom, 0.5f));
                Targets.Add(new FocusTarget { Name = "Robot " + e.name, Root = root, RobotIndex = i, Actor = actor, Builder = builder,
                    Bounds = new Bounds(at + new Vector3(0f, PlinthHeight + h * 0.5f, 0f), new Vector3(3.4f, h + PlinthHeight, 3.4f)) });
            }
        }

        // A driveable copy of one robot, built on first use. Height comes from its renderers.
        MechRig RobotRig(int index)
        {
            if (robotRigs.TryGetValue(index, out var rig)) return rig;
            var e = catalogue.robots[index];
            var root = new GameObject("Drive " + e.name); root.transform.SetParent(world, false);
            rig = root.AddComponent<MechRig>();
            var vis = new GameObject("Visual").transform; vis.SetParent(root.transform, false);
            var inst = Instantiate(e.prefab, vis, false); inst.name = e.name;
            Restyle(inst);
            Ground(inst.transform, 0f, 0f);
            float top = 0f;
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);
            rig.Height = Mathf.Max(top, 0.5f);
            rig.SpeedScale = rig.Height / 6.5f * 2f;   // a 1.9 m robot walks about 4 m/s
            rig.Home = Targets.First(t => t.RobotIndex == index).Root.position;
            root.transform.position = rig.Home;
            rig.FbxVisual = vis;
            rig.Actor = inst.AddComponent<RobotActor>(); rig.Actor.Init(e);
            rig.Builder = inst.AddComponent<RobotBuilder>(); rig.Builder.Init(this, rig.Height);
            Transform spine = null;
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) if (t.name == "Spine") spine = t;
            if (spine != null && spine.parent != null) rig.SetFbxSpine(spine);
            robotRigs[index] = rig;
            root.SetActive(false);
            return rig;
        }

        public string DrivenName => Driven == null || Driven == Mech ? "Mecha01 (Deluxe)" : Driven.name.Replace("Drive ", "Robot ");

        public bool ToggleCity()
        {
            if (CityRoot == null) BuildCity();
            CityRoot.gameObject.SetActive(!CityRoot.gameObject.activeSelf);
            return CityOn;
        }

        void BuildCity()
        {
            var root = new GameObject("City").transform; root.SetParent(world, false);
            CityRoot = root;
            var cat = catalogue;
            foreach (var pl in CityPlan.Build())
            {
                GameObject[] list;
                switch (pl.Piece)
                {
                    case CityPiece.Road: list = cat.roads; break;
                    case CityPiece.Sidewalk: list = cat.sidewalks; break;
                    case CityPiece.Building: list = cat.buildings; break;
                    case CityPiece.Block: list = cat.blocks; break;
                    case CityPiece.Full: list = cat.fullBuildings; break;
                    case CityPiece.Billboard: list = cat.billboards; break;
                    default: list = cat.props; break;
                }
                if (list == null || list.Length == 0) continue;
                var prefab = list[pl.Variant % list.Length];
                if (prefab == null) continue;
                var inst = Instantiate(prefab, root, false);
                inst.transform.rotation = Quaternion.Euler(0f, pl.Yaw, 0f);
                Restyle(inst);
                Ground(inst.transform, pl.X, pl.Z);
                CityPieceCount++;
            }
            root.gameObject.SetActive(false);   // ToggleCity turns it on
        }

        void BuildPlinth(PackGroup pack, Vector3 at)
        {
            var root = new GameObject(pack.name).transform; root.SetParent(world, false); root.position = at;
            Bounds b = default; bool first = true;
            foreach (var part in pack.parts)
            {
                if (part.mesh == null) continue;
                if (first) { b = part.mesh.bounds; first = false; } else b.Encapsulate(part.mesh.bounds);
            }
            var centre = new Vector3(b.center.x, 0f, b.center.z);
            float radius = Mathf.Max(b.extents.x, b.extents.z) + 0.5f;
            var plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plinth.name = "Plinth"; plinth.transform.SetParent(root, false);
            plinth.transform.localScale = new Vector3(radius * 2f, PlinthHeight * 0.5f, radius * 2f);
            plinth.transform.localPosition = new Vector3(0f, PlinthHeight * 0.5f, 0f);
            plinth.GetComponent<Renderer>().sharedMaterial = Flat(new Color(0.18f, 0.18f, 0.2f));
            foreach (var part in pack.parts)
            {
                if (part.mesh == null) continue;
                AddPart(root, part, new Vector3(-centre.x, PlinthHeight, -centre.z));
            }
            var bounds = new Bounds(at + new Vector3(0f, PlinthHeight + b.size.y * 0.5f, 0f), new Vector3(radius * 2f, b.size.y + PlinthHeight, radius * 2f));
            Targets.Add(new FocusTarget { Name = pack.name, Root = root, Bounds = bounds });
        }

        Renderer AddPart(Transform parent, PackPart part, Vector3 localPos)
        {
            var go = new GameObject(part.name);
            go.transform.SetParent(parent, false); go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = part.mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = MaterialFor(part.texture);
            return r;
        }

        void BuildMech()
        {
            var root = new GameObject("Mecha01"); root.transform.SetParent(world, false);
            root.transform.position = DeluxeHome;
            Mech = root.AddComponent<MechRig>();
            Mech.Home = DeluxeHome;

            // Rigid OBJ build: Torso node over Legs node, parts keep their shipped positions.
            var objVis = new GameObject("MechaObj").transform; objVis.SetParent(root.transform, false);
            var inner = new GameObject("Assembly").transform; inner.SetParent(objVis, false);
            inner.localRotation = Quaternion.Euler(objEuler);
            var legs = new GameObject("Legs").transform; legs.SetParent(inner, false);
            var torso = new GameObject("Torso").transform; torso.SetParent(inner, false);
            Vector3 pivot = Vector3.zero;
            foreach (var p in catalogue.mechParts.parts)
                if (p.name == "Body" && p.mesh != null) pivot = new Vector3(p.mesh.bounds.center.x, 0f, p.mesh.bounds.center.z);
            torso.localPosition = Vector3.zero;
            Bounds ob = default; bool first = true;
            foreach (var p in catalogue.mechParts.parts)
            {
                if (p.mesh == null) continue;
                var r = AddPart(PackCatalogue.IsLegPart(p.name) ? legs : torso, p, -pivot);
                Mech.RegisterPart(p.name, r);
                var mb = p.mesh.bounds; mb.center -= pivot;
                if (first) { ob = mb; first = false; } else ob.Encapsulate(mb);
            }
            objVis.localRotation = Quaternion.Euler(0f, objYaw, 0f);
            Mech.ObjVisual = objVis; Mech.ObjTorso = torso; Mech.ObjLegs = legs; Mech.Height = ob.size.y;

            // Skinned FBX build.
            if (catalogue.mechFbx != null)
            {
                var fbxVis = new GameObject("MechaFbx").transform; fbxVis.SetParent(root.transform, false);
                fbxVis.localRotation = Quaternion.Euler(0f, fbxYaw, 0f);
                var inst = Instantiate(catalogue.mechFbx, fbxVis, false);
                inst.name = "Mecha01_Deluxe"; inst.transform.localRotation = Quaternion.Euler(fbxEuler);
                var smr = inst.GetComponentInChildren<SkinnedMeshRenderer>();
                var mat = fbxMaterial = new Material(baseMaterial) { name = "Mecha01_Deluxe" };
                owned.Add(mat);
                mat.mainTexture = catalogue.mechColor;
                if (catalogue.mechEmissive != null)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetTexture("_EmissionMap", catalogue.mechEmissive);
                    mat.SetColor("_EmissionColor", Color.black);   // off by default: the shipped map lights most of the body, see SOURCES.md
                }
                if (smr != null)
                {
                    smr.sharedMaterial = mat; smr.updateWhenOffscreen = true;
                    var mb = smr.sharedMesh.bounds; var m = fbxVis.worldToLocalMatrix * smr.transform.localToWorldMatrix;
                    var lo = new Vector3(1e9f, 1e9f, 1e9f); var hi = -lo;
                    for (int i = 0; i < 8; i++)
                    {
                        var c = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                        lo = Vector3.Min(lo, c); hi = Vector3.Max(hi, c);
                    }
                    inst.transform.localPosition = new Vector3(-(lo.x + hi.x) * 0.5f, -lo.y, -(lo.z + hi.z) * 0.5f);
                    FbxNote = $"FBX height {hi.y - lo.y:F2} m";
                }
                Transform spine = null;
                foreach (var t in inst.GetComponentsInChildren<Transform>(true)) if (t.name == "Spine") spine = t;
                Mech.FbxVisual = fbxVis; Mech.SetFbxSpine(spine);
            }
            Mech.SetBuild(MechRig.Build.Obj);
            var wb = new Bounds(new Vector3(0f, Mech.Height * 0.5f, 0f), new Vector3(Mech.Height * 0.6f, Mech.Height, Mech.Height * 0.6f));
            Targets.Add(new FocusTarget { Name = "Mecha01", Root = root.transform, Bounds = wb });
        }

        public void Focus(int index)
        {
            if (Targets.Count == 0) return;
            SetFocusIndex((index % Targets.Count + Targets.Count) % Targets.Count);
            var t = Targets[FocusIndex];
            var c = FocusIndex == 0 ? Mech.transform.position + new Vector3(0f, Mech.Height * 0.5f, 0f) : t.Bounds.center;
            if (Viewer != null) Viewer.Frame(c, Mathf.Max(t.Bounds.extents.magnitude * 1.2f, 1f));
        }

        public void SetMode(Voxel2Mode m)
        {
            if (Mode == m) return;
            if (Mode == Voxel2Mode.Catalogue) { if (m == Voxel2Mode.Viewer) SetCatalogue(false); return; }
            Mode = m;
            if (Viewer != null) Viewer.enabled = m == Voxel2Mode.Viewer;
            if (Chase != null) Chase.enabled = m == Voxel2Mode.Drive;
            ApplyCursor(m == Voxel2Mode.Drive);
            if (m == Voxel2Mode.Drive)
            {
                skipMouse = true;   // the lock itself can deliver a big first delta
                var t = Targets[FocusIndex];
                Note = "";
                if (t.RobotIndex < 0 && !(FocusIndex == 0 && DeluxeShown))
                {
                    // A character plinth (or a hidden Deluxe) cannot be driven: go to the nearest animated robot.
                    int near = NearestRobot(t.Bounds.center);
                    Note = "Characters have no rig: driving " + Targets[near].Name + ".";
                    SetFocusIndex(near); t = Targets[near];
                }
                if (t.RobotIndex >= 0)
                {
                    Driven = RobotRig(t.RobotIndex);
                    if (t.Builder != null && Driven.Builder != null) Driven.Builder.CopyFrom(t.Builder);   // placed parts come along
                    if (t.Actor != null) t.Actor.gameObject.SetActive(false);   // its driveable copy takes its place
                }
                else
                {
                    Driven = Mech;
                    Note = "Mecha01 Deluxe has no animation clips: movement, sprint and jump only.";
                }
                Mech.gameObject.SetActive(Driven == Mech);
                foreach (var kv in robotRigs) kv.Value.gameObject.SetActive(kv.Value == Driven);
                if (Chase != null) { Chase.Target = Driven; Chase.Orbit = Scheme == DriveScheme.ThirdPerson; Chase.SnapBehind(Driven.Heading); }
                CursorLocked = true;
            }
            else
            {
                Note = "";
                CursorLocked = false;
                Driven.Speed = 0f;
                // Reset while still active so the Animator takes Walk=false and WalkSpeed=1.
                foreach (var kv in robotRigs) { kv.Value.ResetPose(); if (kv.Value.Builder != null) kv.Value.Builder.Reset(); kv.Value.gameObject.SetActive(false); }
                foreach (var t in Targets) if (t.Actor != null) t.Actor.gameObject.SetActive(true);
                Mech.gameObject.SetActive(DeluxeShown);
                Mech.ResetPose();
                Driven = Mech;
                Focus(FocusIndex);
            }
        }

        public bool DeluxeShown { get; private set; }

        // Leaving a robot resets its build: placed parts are destroyed and swapped renderers come back.
        void SetFocusIndex(int next)
        {
            if (next != FocusIndex && FocusIndex >= 0 && FocusIndex < Targets.Count && Targets[FocusIndex].Builder != null)
                Targets[FocusIndex].Builder.Reset();
            FocusIndex = next;
        }

        public RobotBuilder FocusedBuilder { get { return Targets.Count > 0 ? Targets[FocusIndex].Builder : null; } }

        // The animated Mecha01 robot first, else the first robot, else the first target that is shown.
        public int DefaultTarget()
        {
            int first = -1;
            for (int i = 0; i < Targets.Count; i++)
            {
                if (Targets[i].RobotIndex < 0) continue;
                if (first < 0) first = i;
                if (Targets[i].Name == "Robot Mecha01") return i;
            }
            return first >= 0 ? first : 0;
        }

        // The Deluxe mech has no clips. Hidden by default; D shows it (part toggles and M only exist then).
        public void SetDeluxe(bool on)
        {
            if (on == DeluxeShown) return;
            DeluxeShown = on;
            if (Mode == Voxel2Mode.Viewer) Mech.gameObject.SetActive(on);
            if (on) Focus(0);
            else if (FocusIndex == 0) Focus(DefaultTarget());
        }

        // [ and ] skip the Deluxe while it is hidden.
        public void Step(int dir)
        {
            int n = Targets.Count, i = FocusIndex;
            for (int k = 0; k < n; k++)
            {
                i = ((i + dir) % n + n) % n;
                if (i != 0 || DeluxeShown) { Focus(i); return; }
            }
        }

        int NearestRobot(Vector3 from)
        {
            int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < Targets.Count; i++)
            {
                if (Targets[i].RobotIndex < 0) continue;
                float d = (Targets[i].Bounds.center - from).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        public void FocusNextRobot()
        {
            for (int k = 1; k <= Targets.Count; k++)
            {
                int i = (FocusIndex + k) % Targets.Count;
                if (Targets[i].RobotIndex >= 0) { Focus(i); return; }
            }
        }

        public void SwapBuild()
        {
            if (Mode != Voxel2Mode.Viewer || !DeluxeShown || Mech.FbxVisual == null) return;   // M is a viewer key
            Mech.SetBuild(Mech.Active == MechRig.Build.Obj ? MechRig.Build.Fbx : MechRig.Build.Obj);
        }


        // ---- Part catalogue (Dev Pack ExtraContent) ----------------------------------------------------------
        public static readonly Vector3 StageCenter = new Vector3(0f, 0f, 250f);
        public PartCategory CatCategory { get; set; } = PartCategory.Head;
        public ModuleEntry CatSelected { get; private set; }
        public PartSide CatSide { get; set; } = PartSide.Left;
        public string CatInfo { get; private set; } = "";
        Transform stage, stageModel;

        public IEnumerable<ModuleEntry> ModulesIn(PartCategory c)
        {
            foreach (var m in catalogue.modules) if (m.category == c) yield return m;
        }

        public void SelectModule(ModuleEntry m)
        {
            CatSelected = m;
            if (m != null) { CatCategory = m.category; if (Mode == Voxel2Mode.Catalogue) ShowOnStage(m); }
        }

        public void SetCatalogue(bool on)
        {
            if (on == (Mode == Voxel2Mode.Catalogue)) return;
            if (on)
            {
                if (Mode != Voxel2Mode.Viewer) return;
                Mode = Voxel2Mode.Catalogue;
                if (stage == null) BuildStage();
                var first = CatSelected ?? System.Linq.Enumerable.FirstOrDefault(ModulesIn(CatCategory));
                SelectModule(first);
                if (first == null) Viewer?.Frame(StageCenter + Vector3.up * 1.6f, 3.5f);
            }
            else
            {
                Mode = Voxel2Mode.Viewer;
                Thumbs.Dispose();   // the catalogue's thumbnails are freed; the Parts panel re-renders what it shows
                Focus(FocusIndex);   // the focused robot and its build are untouched
            }
        }

        void BuildStage()
        {
            stage = new GameObject("CatalogueStage").transform; stage.SetParent(world, false); stage.position = StageCenter;
            var plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plinth.name = "Plinth"; plinth.transform.SetParent(stage, false);
            plinth.transform.localScale = new Vector3(4.5f, 0.15f, 4.5f); plinth.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            plinth.GetComponent<Renderer>().sharedMaterial = Flat(new Color(0.18f, 0.18f, 0.2f));
        }

        void ShowOnStage(ModuleEntry m)
        {
            if (stage == null) BuildStage();
            if (stageModel != null) DestroyNow(stageModel.gameObject);
            var go = Instantiate(m.prefab, stage, false);
            go.name = m.name; stageModel = go.transform;
            Restyle(go);
            var raw = StageBounds(go);
            float s = 3f / Mathf.Max(raw.size.x, raw.size.y, raw.size.z, 1e-4f);
            go.transform.localScale = Vector3.one * s;
            var b = StageBounds(go);
            go.transform.position += StageCenter + new Vector3(0f, 1.6f, 0f) - b.center;   // centred above the plinth, turns about its centre
            var rawSize = raw.size;
            CatInfo = m.name + "  " + m.category + "  " + m.vertices + " vertices  bounds " + rawSize.x.ToString("F1") + " x " + rawSize.y.ToString("F1") + " x " + rawSize.z.ToString("F1") + " (module units)";
            Viewer?.Frame(StageCenter + Vector3.up * 1.6f, 3.5f);
        }

        static Bounds StageBounds(GameObject go)
        {
            bool first = true; Bounds b = default;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            return b;
        }

        // Place or swap the selected module on the focused robot (viewer mode only).
        public RobotBuilder.Live PlaceSelected(bool swap)
        {
            var b = FocusedBuilder;
            if (b == null || CatSelected == null || Mode != Voxel2Mode.Viewer) return null;
            return b.Place(CatSelected, CatSide, swap);
        }

        public bool CanBuildOnFocus { get { return FocusedBuilder != null && Mode == Voxel2Mode.Viewer; } }

        void ApplyCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void SetScheme(DriveScheme sc)
        {
            Scheme = sc;
            if (Chase != null) { Chase.Orbit = sc == DriveScheme.ThirdPerson && Mode == Voxel2Mode.Drive; if (Chase.Orbit) Chase.SnapBehind(Driven.Heading); }
        }

        // One frame of Drive. Pure mapping in DriveMapper; this applies it. mouse deltas are in pixels.
        public DriveIntent StepDrive(DriveInput input, float mouseDx, float mouseDy, float dt)
        {
            var actor = Driven.Actor;
            bool orbit = Scheme == DriveScheme.ThirdPerson;
            if (CursorLocked && !skipMouse && orbit && Chase != null) Chase.AddOrbit(mouseDx, mouseDy);
            input.CamYaw = orbit && Chase != null ? Chase.Yaw : Driven.AimYaw;
            var state = actor != null ? actor.State : ActionState.Free;
            var intent = DriveMapper.Map(input, Driven.Body.Grounded, state, actor != null ? actor.ClipOrder : new int[0]);
            CursorLocked = DriveMapper.NextCursorLocked(CursorLocked, intent);
            ApplyCursor(CursorLocked);
            if (actor != null)
            {
                if (intent.Reset) actor.ResetActor();
                if (intent.ClipIndex >= 0) actor.PlayOneShot(intent.ClipIndex, false);
                if (intent.Attack) actor.FireAttack();
                if (intent.Jump && actor.JumpClip >= 0) actor.PlayOneShot(actor.JumpClip, false);
            }
            if (orbit) Driven.DriveThirdPerson(intent, dt);
            else
            {
                float dx = CursorLocked && !skipMouse ? mouseDx * DriveTuning.MouseDegPerPixel : 0f;
                var mv = state == ActionState.Free ? new Vector2(input.MoveX, input.MoveY) : Vector2.zero;
                Driven.Drive(mv, dx, dt);
                Driven.StepVertical(intent.Jump, dt);
            }
            skipMouse = false;
            return intent;
        }

        static float Axis(bool pos, bool neg) { return (pos ? 1f : 0f) - (neg ? 1f : 0f); }

        void Update()
        {
            if (Built) Thumbs.Pump();
            if (Built && Mode == Voxel2Mode.Catalogue && stageModel != null) stageModel.RotateAround(StageCenter + Vector3.up * 1.6f, Vector3.up, 30f * Time.deltaTime);
            var kb = Keyboard.current;
            if (kb == null || !Built) return;
            if (kb.xKey.wasPressedThisFrame && Mode != Voxel2Mode.Drive) SetCatalogue(Mode != Voxel2Mode.Catalogue);
            if (kb.escapeKey.wasPressedThisFrame && Mode == Voxel2Mode.Catalogue) SetCatalogue(false);
            if (kb.tabKey.wasPressedThisFrame && Mode != Voxel2Mode.Catalogue) SetMode(Mode == Voxel2Mode.Viewer ? Voxel2Mode.Drive : Voxel2Mode.Viewer);
            if (Mode == Voxel2Mode.Viewer && kb.pKey.wasPressedThisFrame) PlaceSelected(false);
            if (Mode == Voxel2Mode.Viewer && kb.backspaceKey.wasPressedThisFrame && FocusedBuilder != null && FocusedBuilder.Parts.Count > 0)
                FocusedBuilder.Remove(FocusedBuilder.Parts[FocusedBuilder.Parts.Count - 1]);
            if (kb.hKey.wasPressedThisFrame) ShowHelp = !ShowHelp;
            if (Mode == Voxel2Mode.Catalogue) { }
            else if (Mode == Voxel2Mode.Viewer)
            {
                if (kb.mKey.wasPressedThisFrame) SwapBuild();
                if (kb.cKey.wasPressedThisFrame) ToggleCity();
                if (kb.rightBracketKey.wasPressedThisFrame) Step(1);
                if (kb.leftBracketKey.wasPressedThisFrame) Step(-1);
                if (kb.dKey.wasPressedThisFrame) SetDeluxe(!DeluxeShown);
                if (kb.rKey.wasPressedThisFrame) FocusNextRobot();
            }
            else
            {
                if (kb.tKey.wasPressedThisFrame) SetScheme(Scheme == DriveScheme.ThirdPerson ? DriveScheme.TwinStick : DriveScheme.ThirdPerson);
                var mouse = Mouse.current;
                var d = mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
                int key = 0;
                for (int i = 0; i < 9; i++)
                    if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) key = i + 1;
                var input = new DriveInput
                {
                    MoveX = Axis(kb.dKey.isPressed, kb.aKey.isPressed), MoveY = Axis(kb.wKey.isPressed, kb.sKey.isPressed),
                    Sprint = kb.leftShiftKey.isPressed, JumpPressed = kb.spaceKey.wasPressedThisFrame,
                    AttackPressed = kb.fKey.wasPressedThisFrame || (CursorLocked && mouse != null && mouse.leftButton.wasPressedThisFrame),
                    ResetPressed = kb.rKey.wasPressedThisFrame, EscPressed = kb.escapeKey.wasPressedThisFrame, ClipKey = key,
                };
                StepDrive(input, d.x, d.y, Time.deltaTime);
            }
        }
    }
}

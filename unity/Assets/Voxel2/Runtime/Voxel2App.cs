using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Voxel2
{
    public enum Voxel2Mode { Viewer, Drive }

    public class FocusTarget
    {
        public string Name;
        public Transform Root;
        public Bounds Bounds;   // world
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
        public string FbxNote { get; private set; } = "";

        readonly List<Material> owned = new List<Material>();
        bool skipMouse;
        readonly Dictionary<Texture, Material> mats = new Dictionary<Texture, Material>();
        Transform world;
        Material fbxMaterial;
        public bool EmissionOn { get; private set; }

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
            owned.Clear(); mats.Clear();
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
            world = new GameObject("World").transform; world.SetParent(transform, false);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor"; floor.transform.SetParent(world, false);
            floor.transform.localScale = new Vector3(120f, 0.2f, 120f); floor.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            floor.GetComponent<Renderer>().sharedMaterial = Flat(new Color(0.32f, 0.33f, 0.36f));

            BuildMech();
            float z = 16f, x0 = -(catalogue.people.Length - 1) * 0.5f * PlinthSpacing;
            for (int i = 0; i < catalogue.people.Length; i++) BuildPlinth(catalogue.people[i], new Vector3(x0 + i * PlinthSpacing, 0f, z));

            Viewer = cam != null ? cam.GetComponent<ViewerCamera>() : null;
            Chase = cam != null ? cam.GetComponent<ChaseCamera>() : null;
            if (Chase != null) { Chase.Target = Mech; Chase.enabled = false; }
            if (Viewer != null) Viewer.enabled = true;
            Focus(0);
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
            Mech = root.AddComponent<MechRig>();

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
            FocusIndex = (index % Targets.Count + Targets.Count) % Targets.Count;
            var t = Targets[FocusIndex];
            var c = FocusIndex == 0 ? Mech.transform.position + new Vector3(0f, Mech.Height * 0.5f, 0f) : t.Bounds.center;
            if (Viewer != null) Viewer.Frame(c, Mathf.Max(t.Bounds.extents.magnitude * 1.2f, 1f));
        }

        public void SetMode(Voxel2Mode m)
        {
            if (Mode == m) return;
            Mode = m;
            if (Viewer != null) Viewer.enabled = m == Voxel2Mode.Viewer;
            if (Chase != null) Chase.enabled = m == Voxel2Mode.Drive;
            Cursor.lockState = m == Voxel2Mode.Drive ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = m != Voxel2Mode.Drive;
            if (m == Voxel2Mode.Drive) skipMouse = true;   // the lock itself can deliver a big first delta
            else { Mech.Speed = 0f; Focus(FocusIndex); }
        }

        public void SwapBuild()
        {
            if (Mech.FbxVisual == null) return;
            Mech.SetBuild(Mech.Active == MechRig.Build.Obj ? MechRig.Build.Fbx : MechRig.Build.Obj);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !Built) return;
            if (kb.tabKey.wasPressedThisFrame) SetMode(Mode == Voxel2Mode.Viewer ? Voxel2Mode.Drive : Voxel2Mode.Viewer);
            if (kb.escapeKey.wasPressedThisFrame && Mode == Voxel2Mode.Drive) SetMode(Voxel2Mode.Viewer);
            if (kb.mKey.wasPressedThisFrame) SwapBuild();
            if (Mode == Voxel2Mode.Viewer)
            {
                if (kb.rightBracketKey.wasPressedThisFrame) Focus(FocusIndex + 1);
                if (kb.leftBracketKey.wasPressedThisFrame) Focus(FocusIndex - 1);
            }
            else
            {
                var mv = Vector2.zero;
                if (kb.wKey.isPressed) mv.y += 1f; if (kb.sKey.isPressed) mv.y -= 1f;
                if (kb.dKey.isPressed) mv.x += 1f; if (kb.aKey.isPressed) mv.x -= 1f;
                float dx = Mouse.current != null && !skipMouse ? Mouse.current.delta.ReadValue().x * 0.15f : 0f;
                skipMouse = false;
                Mech.Drive(mv, dx, Time.deltaTime);
            }
        }
    }
}

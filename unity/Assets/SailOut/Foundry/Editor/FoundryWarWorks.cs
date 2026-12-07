// SailOut Foundry v2, task F3 (plan section 3.10): dresses the war works so it reads at a glance as "the State is making war machines".
// The six-station line (the ProtoFactor machines themselves are placed from the layout's pieces, F2), as the plan lists it:
//   1 frame jigs: the biped frame stripped of its weapons, on a jig       4 paint and inspection: a quadruped under red light, a booth frame round it
//   2 armour crane: the overhead crane lowers an armour plate by cables    5 test bay: a finished quadruped under sodium, test-range markings
//   3 weapon fitting: cannon, missile-rack and gatling prefabs on racks    6 rollout: rows of finished machines out of the north doors onto the Warden's floor
// plus station bays, markers and signs, sparks, red and sodium light, and the State's
// signage from the Neon bundle (ad screens; the pack's teal ones are skipped). Reads FoundryBuilder's Placed list; everything it makes is a child of the war works root.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SailOut.Foundry
{
    public static partial class FoundryBuilder
    {
        const string PfQuad = "Protofactor/Sci Fi/Sci Fi Characters Mega Pack Vol 2/SciFi Robots Pack Vol 2/Quadraped Mech/Prefabs/";
        const string NeonAdsDir = "Assets/_DLNK/Neon props - Ads/[Prefabs]";
        // the hall's north doors (layout warWorks.hall.doors_north, nested arrays JsonUtility cannot read): x ranges on the north face
        static readonly Vector2[] HallDoors = { new Vector2(600, 640), new Vector2(700, 740), new Vector2(800, 840) };
        
        static GameObject FindPlaced(string roleStart) { foreach (var (p, go) in Placed) if (p.role != null && p.role.StartsWith(roleStart)) return go; return null; }

        static GameObject Prefab(string assetPath) => AssetDatabase.LoadAssetAtPath<GameObject>(assetPath.StartsWith("Assets/") ? assetPath : "Assets/" + assetPath);

        // an instance of a prefab standing on the ground at (x, y, z) turned yaw degrees, scaled (0 = natural), centred on its bounds; null when missing
        static GameObject Put(string assetPath, string name, Vector3 at, float yawDeg, float scale, Transform parent, Quaternion? turn = null)
        {
            var fbx = Prefab(assetPath); if (!fbx) return null;
            var holder = new GameObject(name); holder.transform.SetParent(parent); holder.transform.position = at;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, holder.transform);
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = turn ?? Quaternion.identity; inst.transform.localScale = (assetPath.Contains("/Finishes/") ? fbx.transform.localScale : Vector3.one) * (scale > 0f ? scale : 1f);   // the finish sets carry x100 on their root
            var rs = inst.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
            if (rs.Length > 0)
            {
                var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                inst.transform.position += new Vector3(at.x - bb.center.x, at.y - bb.min.y, at.z - bb.center.z);
            }
            holder.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            return holder;
        }

        static GameObject Box(string name, Vector3 centre, Vector3 size, string ink, Transform parent, bool collider = false, float yaw = 0f)
        {
            var go = new GameObject(name); go.transform.SetParent(parent); go.transform.SetPositionAndRotation(centre, Quaternion.Euler(0f, yaw, 0f));
            go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(centre, size, InkTextures.TryGetValue(ink, out var it) ? it.Tile : 6f);
            go.AddComponent<MeshRenderer>().sharedMaterial = BoxMat(ink);
            if (collider) go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        static void Sign(string text, Vector3 at, float yaw, Color col, float charSize, Transform parent)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); if (!font) return;
            var go = new GameObject("sign " + text); go.transform.SetParent(parent); go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var tm = go.AddComponent<TextMesh>(); tm.text = text; tm.font = font; tm.fontSize = 64; tm.characterSize = charSize; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = col;
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = SignMat(font, col); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<SoSignText>().Sh = Shader.Find("SailOut/SignText");   // the font's own shader ignores depth: the arsenal sign showed through every wall
        }
        static Material SignMat(Font font, Color col)
        {
            var m = new Material(font.material); m.color = col; return m;   // the font's own glyph shader
        }

        static void Sparks(string name, Vector3 at, Transform parent, Material mat, float rate)
        {
            var go = new GameObject(name); go.transform.SetParent(parent); go.transform.position = at; go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.prewarm = true; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 120;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f); m.startSpeed = new ParticleSystem.MinMaxCurve(4f, 11f); m.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.4f);
            m.gravityModifier = 1.4f; m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.4f, 1f), new Color(1f, 0.45f, 0.1f, 1f));
            var e = ps.emission; e.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.6f;
            var cl = ps.colorOverLifetime; cl.enabled = true; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            cl.color = g;
            var pr = go.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = mat; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; pr.receiveShadows = false;
            ps.Play();
        }

        // true when the ad prefab's screen picture is warm: its main texture's average colour has red well above green and blue
        static bool IsWarmAd(string path)
        {
            var go = Prefab(path); if (!go) return false;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials)
                {
                    if (!m || !m.shader.name.Contains("NeonScreen")) continue;   // the screen material, not the steel frame
                    Texture tex = null;
                    foreach (var prop in new[] { "_BaseMap", "_MainTex", "_EmissionMap", "_Tex", "_Texture" }) if (m.HasProperty(prop) && m.GetTexture(prop)) { tex = m.GetTexture(prop); break; }
                    if (!tex || tex.width < 64) continue;
                    var rt = RenderTexture.GetTemporary(4, 4, 0); Graphics.Blit(tex, rt);
                    var old = RenderTexture.active; RenderTexture.active = rt; var t2 = new Texture2D(4, 4, TextureFormat.RGBA32, false); t2.ReadPixels(new Rect(0, 0, 4, 4), 0, 0); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
                    Color avg = Color.black; foreach (var c in t2.GetPixels()) avg += c; avg /= 16f; Object.DestroyImmediate(t2);
                    return avg.r > avg.g * 1.5f && avg.r > avg.b * 1.25f && avg.r > 0.2f;
                }
            return false;
        }

        static string BuildWarWorks(LLayout lay, Transform parent)
        {
            var hall = R4(lay.warWorks.hall.rect); var stations = lay.warWorks.stations; var notes = new List<string>();
            var amber = Hex("ffa23a"); var redInk = Hex("ff3a2a");

            // (1) the shell (Mega_factory_assembly_02) is an open frame of towers and pipes, not a walled hall: no wall colliders, the doors in the layout are gaps in the line of sight only

            // (2) station floors: a 50 x 40 m painted bay per station with its number, and a sign hung 24 m up on the line
            var paint = new Material[] { BoxMat("Ochre"), BoxMat("AwnRed") };
            for (int i = 0; i < stations.Length; i++)
            {
                var s = stations[i];
                Box("bay floor " + (i + 1), new Vector3(s.x, 0.06f, s.z), new Vector3(s.w - 2f, 0.1f, 40f), i % 2 == 0 ? "Ochre" : "Slate", parent);
                Box("bay line " + (i + 1), new Vector3(s.x - s.w * 0.5f, 0.12f, s.z), new Vector3(0.6f, 0.1f, 40f), "Ochre", parent);
                var txt = s.station.ToUpperInvariant();
                Sign(txt, new Vector3(s.x, 24f, s.z - 22f), 0f, amber, 0.55f, parent);   // one sign, facing the south gantry and the lane (a TextMesh reads mirrored from behind)
            }
            // on the proving hall's faces: above the line hall's roof to the south, over the north gate (it floated 14 m over the line hall's roof at x 617)
            Sign("STATE ARSENAL NO. 1", new Vector3(860f, 58f, hall.yMax + 0.4f), 0f, redInk, 2.2f, parent);
            Sign("STATE ARSENAL NO. 1", new Vector3(750f, 50f, 621.2f), 180f, redInk, 2.2f, parent);
            notes.Add(stations.Length + " bays with signs");

            // (3) station 1: the Juggernaut frame on its jig (a gantry round it)
            var jig = FindPlaced("station 1");
            if (jig) { var p = jig.transform.position; Box("jig frame a", p + new Vector3(-8f, 3f, 0f), new Vector3(1f, 6f, 1f), "Rail", parent); Box("jig frame b", p + new Vector3(8f, 3f, 0f), new Vector3(1f, 6f, 1f), "Rail", parent); Box("jig beam", p + new Vector3(0f, 6.5f, 0f), new Vector3(17f, 1f, 1f), "Rail", parent); }
            notes.Add("jig gantry");

            // (4) station 2: an armour plate hanging from the overhead crane by four cables over the frame
            var craneStation = stations.First(s => s.station.StartsWith("2")); var cp = new Vector3(craneStation.x, 0f, craneStation.z);
            Box("armour plate", cp + new Vector3(0f, 12f, 0f), new Vector3(9f, 0.7f, 6f), "Rust", parent);
            foreach (var o in new[] { new Vector2(-4f, -2.5f), new Vector2(4f, -2.5f), new Vector2(-4f, 2.5f), new Vector2(4f, 2.5f) })
                Box("crane cable", cp + new Vector3(o.x * 0.5f, 15f, o.y * 0.5f), new Vector3(0.18f, 6f, 0.18f), "Rail", parent);
            Sparks("sparks crane", cp + new Vector3(0f, 8f, 3f), parent, ParticleMat("Spark", true), 25f);
            notes.Add("armour plate and cables, sparks");

            // (5) station 3: cannon, missile-rack and gatling prefabs on a rack beside the half-armed machine, sparks at the fitting
            var fitStation = stations.First(s => s.station.StartsWith("3")); var fp0 = new Vector3(fitStation.x, 0f, fitStation.z);
            float wscale = PfScale.TryGetValue("QuadrapedMech_Army", out var sc) ? sc : 3f;
            Box("weapon rack", fp0 + new Vector3(0f, 0.6f, -13f), new Vector3(30f, 1.2f, 3f), "Rail", parent, true);
            string[] gun = { "CannonRight_Army", "MissileRackLeft_Army", "GatlinGun_Army", "CannonLeft_Army", "MissileRackRight_Army", "GatlinGun_Army" };
            int weapons = 0;
            for (int i = 0; i < gun.Length; i++)
                if (Put(PfQuad + gun[i] + ".prefab", "rack " + gun[i], fp0 + new Vector3(-12.5f + i * 5f, 1.2f, -13f), 90f, wscale, parent)) weapons++;
            Sparks("sparks fitting", fp0 + new Vector3(4f, 6f, 0f), parent, ParticleMat("Spark", true), 18f);
            notes.Add(weapons + " weapon prefabs on the rack");

            // (6) station 4: a red-lit inspection booth frame round the paint bay; station 5: test-range pylons
            var paintStation = stations.First(s => s.station.StartsWith("4")); var pp = new Vector3(paintStation.x, 0f, paintStation.z);
            foreach (var sx in new[] { -10f, 10f }) foreach (var sz in new[] { -9f, 9f }) Box("booth post", pp + new Vector3(sx, 6f, sz), new Vector3(0.8f, 12f, 0.8f), "AwnRed", parent, false);
            Box("booth roof", pp + new Vector3(0f, 12.4f, 0f), new Vector3(21f, 0.8f, 19f), "AwnRed", parent);
            var testStation = stations.First(s => s.station.StartsWith("5")); var tp = new Vector3(testStation.x, 0f, testStation.z);
            for (int i = -2; i <= 2; i++) Box("test pylon", tp + new Vector3(i * 4f, 1.5f, -14f), new Vector3(1f, 3f, 1f), i % 2 == 0 ? "Ochre" : "Slate", parent, true);

            // (7) station 6: finished machines in rows out of the north doors, onto the Warden's floor (the floor's own ring is in the layout)
            int rolled = 0; string[] roll = { "hl_walker", "hl_walker", "hl_walker" };   // the State's walkers (the ProtoFactor quadrupeds read comical, kr0 2026-12-06)
            float rscale = PfScale.TryGetValue("StateWalker", out var rs2) ? rs2 : wscale;
            for (int d = 1; d < HallDoors.Length; d++)   // the two doors that open into the proving hall; each row stands in the door's east half so the west half is the way through
                for (int row = 0; row < 2; row++)
                {
                    float x = (HallDoors[d].x + HallDoors[d].y) * 0.5f + 11f; float z = hall.yMax + 22f + row * 22f;
                    var ro = Put("SailOut/Enemies/" + roll[(d + row) % roll.Length] + ".prefab", "rollout " + d + "." + row, new Vector3(x, 0f, z), 180f, rscale, parent);
                    if (ro) { StripToStatue(ro.transform.GetChild(0).gameObject); rolled++; }
                }
            notes.Add(rolled + " machines rolling out");

            // (8) State signage from the Neon bundle: three "Screen Wide" ad screens standing on the 16 m north gantry, facing the line. The pack's pictures are cyberpunk
            // adverts, so the picks are the first three whose picture is warm (red or orange dominant, no teal or blue), sampled from the screen's texture.
            int ads = 0;
            var adPaths = AssetDatabase.FindAssets("t:Prefab", new[] { NeonAdsDir + "/Screen Wide" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToList();
            var warm = adPaths.Where(IsWarmAd).Take(3).ToList();
            for (int i = 0; i < warm.Count; i++)
            {
                var ad = Put(warm[i], "neon ad " + (i + 1), new Vector3((HallDoors[i].x + HallDoors[i].y) * 0.5f, 26f, 408f), 90f, 0f, parent);   // wide side along x, hung 10 m over the 16 m north gantry's outer edge so the walkway stays clear
                if (!ad) continue;
                var rs = ad.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                float k = 20f / Mathf.Max(bb.size.x, bb.size.z, 0.01f); ad.transform.localScale = Vector3.one * k; StateFace(ad, i); ads++;
                foreach (var px in new[] { -9f, 9f }) Box("ad post", new Vector3(ad.transform.position.x + px, 21f, 408f), new Vector3(0.6f, 10f, 0.6f), "Rail", parent);
            }
            notes.Add(ads + " State screens (ASSET-107 faces in Neon frames)");
            return "war works: " + string.Join(", ", notes);
        }
    }
}

# Visual critic: SailOut "Undercity rebuild" (M1 slums + M2 avenue), 2026-11-30

Scope: `Levels/UndercityRebuild.unity` as built by `Editor/SoRebuild.cs`, Lit look, Play Mode free cam. Method: 96 street-level poses (24 locations x 4 yaws), plus targeted poses; every pose rendered twice, once as shipped and once with every opaque `_Cull=2` material swapped to a runtime-only `_Cull=0` copy. Pixels that differ are back faces that are being culled with no front face in front of them, which is exactly what a see-through wall is. Suspects were then confirmed with triangle-level raycasts over the merged meshes and with the demo scenes opened in edit mode (lock held, SailOut.unity reopened afterwards). Captures: `2026-11-30-undercity-rebuild/`.

## Answer to kr0's two complaints

Both have one dominant cause, and it is not the mirrored-merge bug that was just fixed.

1. **"Some buildings are still transparent"** and, for a large part, **"props floating in the air"** are the same bug: `SoRebuild.Merge` deletes every renderer that appears in LOD 1+ of a LODGroup, even when the same renderer is also in LOD 0. The demos' wall kit (`CityWalls*`, `CityTerrain_Window*`, `CityTerrain_Base_*`) is built that way: the wall panel is a LOD 0 *and* LOD 1 member. Scan of the demo scenes: NeonScene01 has 2,133 renderers shared between LOD 0 and LOD 1+ (202 of 1,059 LODGroups), Neon High City 618 (113 of 8,271). They are all dropped, but their colliders stay. The posters, graffiti, pipes and AC units that were mounted on those wall panels stay too, so they hang in the air in front of a hole. See captures 01: demo shows a brick wall with posters at z 20; built level shows the posters floating and the street visible through where the wall was. Probe: a ray from (-21, 2.5, 12) toward +z hits collider `CityTerrain_Window00b` at 8.1 m, but no render triangle exists until 26 m. Source piece: `CityWalls09`, `CityTerrain_Base_3x2.5` / `Window00b` at demo (-20..-22.5, 0.1, 20.25).
2. **Floating props in M2** have a second cause: the avenue lifts only part of Neon High City. `ENV_Platforms` (21,091 renderers: `PlatformIsland*`, `PlatformPeninsula*`, `PlatformStairs*`, `FloatingPlatform00_*`) and `ENV_BuildingDeco` (20,862: `BuildingFake*` far towers, `HighPlatformBuilding*`) are not in the subtree list, but `DECO_StreetDeco` and `DECO_Vegetation` props standing on them are. A downward raycast in the demo from under each floating prop lands on `ENV_Platforms/.../FloatingPlatform00_5*` every time (Crate00, ElectricStreetBox00, RecyclerBin00, SewerCover00, GardenPit_premade00b/01b/02b, UrbanCar00).

## Issues (highest severity first)

World positions are Play Mode world coordinates. M2 demo coordinates = world - (134, -1, -24).

| id | class | sev | world position | camera pose (x y z yaw pitch) | capture | object / source | likely cause | smallest fix |
|---|---|---|---|---|---|---|---|---|
| V1 | hole + float | blocker | everywhere wall kit is used; example wall at (-22.5, 0.1, 20.25) | -21 2.5 12 0 3 | 01-dropped-wall-built-w1 vs 01-dropped-wall-demo-w1 | `Low Town/.../CityWalls09/CityTerrain_Window00b`, `CityTerrain_Base_3x2.5`; also `CityWalls14 (1)` windows at (21..26, 16.35, -60..-50) | `Merge` puts LOD 0 renderers that are also in LOD 1+ into `skip`, then destroys them (2,133 + 618 renderers) | exclude `keep` (all LOD 0 renderers) from `skip` (patch below) |
| V2 | float | blocker | M2: Crate00 (165.7, 3.5, -42.8) gap 4.1 m; ElectricStreetBox00 (172.8, 4.0, -69.8) gap 2.0; RecyclerBin00 (2) (152.7, 3.5, -53.3) gap 4.1; SewerCover00 (1) (150.7, 1.1, -47.4) gap 2.1; GardenPit_premade00b (158.7, 3.3, -53.9), 01b (98.4, 3.6, -87.0), 02b (166.1, 1.3, -75.0); ElectricStreetBox00b pile with Crate00/Coolbox00/Pipe_Base08 at (142.8, 12.2, -71.8) gap 11-12 m; UrbanCar00 (154.5, 5.7, -114.5) over void; also two `AD_Structure00/Lighting_Deco001_lgt` pairs at (227.1, 7.6, 23.5/30.0) gap 8 and (70.1, 5.9, -11.6/-17.1) gap 6.6 | p1: 160 0 -34 147 -18; p2: 135 1 -50 160 -25 | 02-floating-props-p1, 03-floating-props-p2 | `DECO_StreetDeco`, `DECO_Vegetation`, `DECO_ADS Deco` children | their supports are in `ENV_Platforms` / `ENV_BuildingDeco`, not lifted. Strict count: 12 props 1-12 m above anything solid (cables excluded), 7 more with nothing below at all | drop props whose support was not lifted (patch below), or lift `ENV_Platforms` with a clip |
| V3 | hole | major | M2 north edge, row of facades at z = 83.5 (BrickDamaged00, Sunblind*, BuildingWindows05, Concrete03d), x 148..185 | 178 2.45 93 200 4 | 04-m2-north-facades-backfaces | `ENV_Streets/StreetPlatform*/_UperWall/CityTerrain_Window03*`, `CityTerrain_Base_3x5` | one-sided facade pieces: `CityTerrain_Base_3x5` is 2 triangles; `Window03b` has 44 open edges of 139. Seen from outside the avenue the culled backs show the street through them. Same at (84, 2, -27), (65, 2, 110) | give open meshes a back face (patch below) |
| V4 | hole | major | M1 east edge, High Town FarFake boxes around (50..70, 0..8, 25..50) | 54 2.45 29 110 4 | 05-m1-farfake-backfaces | `High Town/Environment Deco/FarFakeBuildings/BuildingDeco00 (1)/Plane001` and `Box004 (n)` | far skyline pieces made to be seen from one side; the player stands on the kit ground inside their footprint and looks at their backs / interiors (rays pass BACK faces of Concrete03d, BuildWindows00b, MetalBare00) | same back-face fix, or clip FarFakeBuildings out of the island's footprint |
| V5 | float | major | M1 skyline beyond the ring road: High Town towers hang over a pink void from x < -100, z < -65 and past the kit ground (ground ends 30 m beyond the ring) | 22 12 -42 180 0; 1 -74 3.5 -35 | 07-skyline-over-void | `Neon Demo/High Town/...` towers | the demo's ground and sea (`Ambience/Nature`, not lifted) are missing, the towers stand over nothing | extend the kit ground much further or add a ground/sea plane at y -1.2 out to 600 m |
| V6 | hole | minor | BuildingFake03 east/west flanks, e.g. around (156..188, 55, 2) | 188 55 2 270 0 | 06-buildingfake03-side-open | `ENV_StreetHigh/Building/BuildingFake03`, `BuildingFake01` | street-high fakes built for one viewing direction: sides open, interior surfaces seen through | back-face fix; only visible from high up |
| V7 | light | minor | big pure-black faces on High Town boxes and wall backs near (54, 2.5, 29), (118, 2.5, 9) | 54 2.45 29 20 4 | 05, and `2026-11-30/a1.jpg` | High Town FarFake boxes | stay black with Cull Off too, so they are front faces with no light; the baked lightmaps were lost (the demo's 2021 bake does not load) | not confirmed; try a stronger ambient or a floor to the ambient term on those materials |

Not found: z-fighting, pink or missing textures, sunk props (nothing more than 0.5 m under the floor), glass that fails to sort. Glass (`Cristal04`, 103 merged transparent slots) shows in the cull-diff but is legitimately see-through.

Material probe (all merged and live slots): every opaque material is URP Lit, `_Cull=2` (Back), `_Surface=0`, queue 2000 (alpha-clip 2450); 36 live and 1 merged transparent slots have `_Cull=0`. No wall material is transparent or double-sided, so a see-through wall is always a missing triangle or a culled back face, never a shader setting.

## Patterns (one fix clears many)

1. **LOD sharing** (V1): one fix in `Merge` restores about 2,700 deleted wall/window/base pieces and un-floats most of the wall-mounted posters, pipes and AC units in M1 and the avenue's fronts.
2. **Unlifted supports** (V2): one filter in `Section` removes every prop whose platform was left behind.
3. **One-sided pieces** (V3, V4, V6): every `_UperWall`, `CityTerrain_Window*`, `Plane*`, `BuildingFake*`, `FarFakeBuildings` piece has no back. One detection plus a baked back face covers them all.
4. **No world beyond the district** (V5): ground and sea.

## Patch suggestions for `SoRebuild.cs`

### 1. LOD loop in `Merge` (V1)

```csharp
var skip = new HashSet<Renderer>();
var keep = new HashSet<Renderer>();
var lgs = go.GetComponentsInChildren<LODGroup>(true);
foreach (var lg in lgs)
{
    var lods = lg.GetLODs();
    // the first LOD that has renderers is the visible one (RoadSign groups have an empty LOD 0)
    int first = System.Array.FindIndex(lods, l => l.renderers.Any(r => r));
    if (first < 0) continue;
    foreach (var r in lods[first].renderers) if (r) keep.Add(r);
    for (int i = 0; i < lods.Length; i++)
        if (i != first) foreach (var r in lods[i].renderers) if (r) skip.Add(r);
}
skip.ExceptWith(keep);   // a panel that is in LOD 0 and LOD 1+ is the same renderer: it must stay
```

Delete the no-op `r.enabled = r.enabled` line. Ordering needs care when a renderer is LOD 0 of one group and LOD 1 of a nested one; `ExceptWith` keeps it, which is the safe side. Re-run `M2()` (it calls `M1()`), then rerun the cull-diff at poses w1 and loc20_2.

### 2. Props without a floor (V2), in `Section` before the `Live`/merge step

After the `clipped` loop and before `Merge`, with the unlifted demo roots disabled so the ray cannot land on `ENV_Platforms`:

```csharp
var lifted = new HashSet<GameObject>(subtrees.Select(s => all.FirstOrDefault(x => x && x.name == s)).Where(x => x).Select(x => x.gameObject));
foreach (var r in sc.GetRootGameObjects()) if (!lifted.Contains(r) && r != go) r.SetActive(false);
Physics.SyncTransforms();
foreach (var holder in go.GetComponentsInChildren<Transform>(true).Where(t => t.name == "DECO_StreetDeco" || t.name == "DECO_Vegetation" || t.name == "DECO_ADS Deco"))
    foreach (Transform prop in holder.Cast<Transform>().ToArray())
    {
        var cs = prop.GetComponentsInChildren<Collider>(true); if (cs.Length == 0) continue;
        var b = cs[0].bounds; foreach (var c in cs) b.Encapsulate(c.bounds);
        if (b.size.magnitude > 8f) continue;                       // big ad structures hang on purpose
        var own = new HashSet<Collider>(cs);
        var hits = Physics.RaycastAll(new Vector3(b.center.x, b.min.y + 0.05f, b.center.z), Vector3.down, 1.2f);
        if (!hits.Any(h => !own.Contains(h.collider))) Object.DestroyImmediate(prop.gameObject);
    }
```

For `DECO_ADS Deco` the lights at (227, 7.6, 23.5) hang on `AD_Structure00`; if ad structures matter more than floaters, skip that holder. The lifted roots must still include `ENV_*` so lifted platforms count as support (the lifted ones are not in `lifted`-disabled set). Alternative with no filtering: add `"ENV_Platforms"` to the subtree list and extend `clipped` with it, but that is 21,000 renderers and needs the 80 m merge budget rechecked.

### 3. Back faces for one-sided meshes (V3, V4, V6), in `Merge`

```csharp
static bool OpenMesh(Mesh m, int sm)
{
    var t = m.GetTriangles(sm); var v = m.vertices; var w = new Dictionary<Vector3Int, int>();
    int W(int i) { var k = Vector3Int.RoundToInt(v[i] * 1000f); if (!w.TryGetValue(k, out var id)) w[k] = id = w.Count; return id; }
    var e = new Dictionary<(int, int), int>();
    for (int i = 0; i < t.Length; i += 3) for (int k = 0; k < 3; k++) { int a = W(t[i + k]), b = W(t[i + (k + 1) % 3]); var key = a < b ? (a, b) : (b, a); e[key] = e.TryGetValue(key, out var n) ? n + 1 : 1; }
    return e.Count > 0 && e.Values.Count(n => n == 1) > 0.1f * e.Count;
}
```

In the submesh loop, after adding the normal `CombineInstance`, if `!flip && OpenMesh(mf.sharedMesh, sm)` also add `new CombineInstance { mesh = FlippedBack(mf.sharedMesh, sm, backs), subMeshIndex = 0, transform = xf }`. `FlippedBack` is the existing `Flipped` with `m.normals = src.normals.Select(n => -n).ToArray()` and tangents negated in w. Cost: one extra copy only for open pieces (a few percent of triangles). `Cube`-like closed boxes (`Box004`) have open edges only where authored open, so pieces like `FarFakeBuildings/Plane001` (4 open of 347) will not trigger; for those cull them by footprint (V4 fix below).

### 4. FarFake and world edge (V4, V5), in `M1()`

- After `Section("NeonScene01", "High Town", ...)` consider clipping `FarFakeBuildings` children whose bounds intersect `ring` (the island and its road): those are the ones the player ends up inside. `Section` already has a `clip` Rect mechanism for direct children; call it with the inverse, or add an `exclude` Rect.
- `Ground(root.transform, ring, -1.05f, 30f)` ends 30 m past the road: raise `reach` to 300 (tiles are 10 m so this is 3,600 prefabs; use one scaled quad or a large plane with the `CityTerrain_Base_10x10` material, `isStatic`) and put a dark, fogged plane at y -1.2 out to 600 m so the High Town towers stand on something. The same for M2's `Fill`.

## Re-check list after the fix

Rerun poses w1, p1, p2, loc20_2, loc10_1 and the cull-diff over all 96 street poses; target: diff fraction under 1% at street level, `float3`-style support scan finds no prop with gap over 0.5 m.

## Caveats

- Probe scripts are in `/tmp/claude-1000/visual-critic/` (cull.cs, ray.cs, float2.cs, lod.cs, src.cs, under.cs). Cull-diff swaps materials at runtime only (copies); no asset was changed.
- Edit-mode demo captures use the demo's lighting without its lost lightmaps, so shading differs; geometry is the comparison.
- I swept in the Lit look only. Toon look not checked.

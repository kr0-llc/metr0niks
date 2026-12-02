using Metr0niks.Micro;
using UnityEngine;

namespace Metr0niks
{
    // Grime Micro breakup: when a cell dies it bursts into micro cubes (0.05 m). Positions come from
    // MicroGrid.DebrisPiece (a stateless hash of the cell, never the sim RNG) and a closed-form arc, so a piece is only
    // its birth time. A ring buffer holds at most Cap live pieces (oldest is replaced), drawn in instanced batches of
    // at most 1023 (the DrawMeshInstanced limit).
    public sealed class MicroDebris
    {
        public const int Cap = 600;
        public const int Batch = 1023;
        public const float Life = 1.8f;
        struct Piece { public Vector3 Origin; public MicroGrid.Chip Chip; public float Born; public Color Col; }

        readonly Piece[] ring = new Piece[Cap];
        int head, count;
        readonly Material mat; readonly Mesh cube;
        readonly Matrix4x4[] mats = new Matrix4x4[Cap];
        readonly Vector4[] cols = new Vector4[Cap];
        readonly Matrix4x4[] sliceM = new Matrix4x4[Batch];
        readonly Vector4[] sliceC = new Vector4[Batch];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        public int Live => count;
        public int Peak { get; private set; }

        public MicroDebris()
        {
            // the shader lives in a Resources folder so a player build keeps it (Shader.Find alone would let it be stripped)
            var sh = Shader.Find("Metr0niks/MicroDebris") ?? Resources.Load<Shader>("MicroDebris");
            mat = new Material(sh) { name = "micro debris", enableInstancing = true }; cube = MeshKit.Cube;
        }

        public void SetAmbient(Color c) => mat.SetColor("_Ambient", c);

        // cell = sim cell; n = how many of its 24 pieces to release
        public void Spawn(int cx, int cy, int cz, Color col, int n, float now)
        {
            var origin = new Vector3(cx, cz, -cy - 1);
            for (int k = 0; k < Mathf.Min(n, MicroGrid.DebrisPerCell); k++)
            {
                ring[head] = new Piece { Origin = origin, Chip = MicroGrid.DebrisPiece(cx, cy, cz, k), Born = now, Col = col };
                head = (head + 1) % Cap;
                if (count < Cap) count++;
            }
            if (count > Peak) Peak = count;
        }

        public void Clear() { count = 0; head = 0; }

        // Writes the matrices and colours of the pieces alive at `now`, drops the expired ones from the buffer, returns how many.
        public int Fill(float now)
        {
            int n = 0;
            for (int k = 0; k < count; k++)
            {
                var p = ring[(head - 1 - k + Cap * 2) % Cap];
                float t = now - p.Born;
                if (t < 0 || t > Life) continue;
                var pos = p.Origin + MicroGrid.ChipAt(p.Chip, t, -p.Origin.y);
                float s = MicroGrid.Voxel * Mathf.Clamp01((Life - t) * 4);   // shrink away in the last quarter second
                mats[n] = Matrix4x4.TRS(pos, Quaternion.identity, Vector3.one * s);
                var c = p.Col * p.Chip.Shade; cols[n] = new Vector4(c.r, c.g, c.b, 1);
                n++;
            }
            while (count > 0 && now - ring[(head - count + Cap) % Cap].Born > Life) count--;
            return n;
        }

        public Matrix4x4 MatrixAt(int i) => mats[i];
        public Color ColourAt(int i) => cols[i];

        public void Draw(float now)
        {
            int n = Fill(now);
            for (int at = 0; at < n; at += Batch)
            {
                int m = Mathf.Min(Batch, n - at);
                System.Array.Copy(mats, at, sliceM, 0, m); System.Array.Copy(cols, at, sliceC, 0, m);
                block.SetVectorArray("_Col", sliceC);
                Graphics.DrawMeshInstanced(cube, 0, mat, sliceM, m, block, UnityEngine.Rendering.ShadowCastingMode.Off, false);
            }
        }
    }
}

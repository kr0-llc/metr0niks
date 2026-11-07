using System.Collections.Generic;
using UnityEngine;

namespace Metr0niks.MetroLab.Levels
{
    // A labelled point of a level (Hardlight's insertion, uplink, pillars and extraction), drawn by LevelOverlays.
    public struct LevelMark
    {
        public string Label; public Vector3 At;
        public LevelMark(string label, Vector3 at) { Label = label; At = at; }
    }

    // One whole level Metro Lab can show (TDD section 6). Nothing is played in a level: no raid, no enemies, no driving.
    // The host owns the fly camera keys, the 6.5 m marker, the picker and the overlays; a level owns what it builds, its
    // camera and its RenderSettings. A level object outlives a swap, so settings and seed live on it (Build makes the
    // scene content again, Teardown reads back whatever the player changed).
    public interface IMetroLevel
    {
        string Name { get; }
        bool HasSeed { get; }
        int Seed { get; }
        bool OwnsPanelKey { get; }       // true: the level answers F2 itself (the city's controls)
        bool OwnsOverlays { get; }       // true: the level draws its own overlays (the city's MetroOverlays)
        bool Ready { get; }              // built and showing (the city plans on its first frame)
        Camera Cam { get; }              // the camera the fly camera drives
        Bounds Bounds { get; }           // the level's extent, valid when Ready
        IReadOnlyList<LevelMark> Marks { get; }
        string Info { get; }             // one status line
        void Build(Transform root);
        void Teardown();
        void Shot(int i);                // 0 to 4: keys 1 to 5
        void SetSeed(int seed);
        bool Ground(Ray ray, out Vector3 at);
        string Keys { get; }             // the names of shots 1 to 5, for the status line
        void Frame();                    // called by the host every frame while Ready: a level keeps its own state true (Hardlight's hold)
        void Panel();                    // IMGUI inside the F2 area, for a level that does not own its panel                    // IMGUI inside the F2 area, for a level that does not own its panel
    }
}

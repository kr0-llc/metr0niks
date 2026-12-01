using UnityEngine;

// Its own file: Unity serializes a MonoBehaviour in a scene only when the file name matches the class.
namespace SailOut
{
    // Scene holder: serialized prefabs and spots; installs the droids when the scene starts (or on demand).
    public class SoMaintDroidSet : MonoBehaviour
    {
        public GameObject Repair, Overdrive;
        public SoMech Mech;
        public float Scale = 2f;
        [System.Serializable] public struct Item { public Vector3 Pos; public SoMaintDroid.Kind Kind; public bool Broken; }
        public Item[] Items = new Item[0];
        public bool AutoInstall = true;
        void Start() { if (AutoInstall) Install(); }
        public void Install()
        {
            if (!Mech) Mech = FindFirstObjectByType<SoMech>();
            var list = new System.Collections.Generic.List<SoMaintDroid.Spot>();
            foreach (var i in Items) list.Add(new SoMaintDroid.Spot(i.Pos, i.Kind, i.Broken));
            SoMaintDroid.Install(list, Repair, Overdrive, Mech, Scale);
        }
    }
}

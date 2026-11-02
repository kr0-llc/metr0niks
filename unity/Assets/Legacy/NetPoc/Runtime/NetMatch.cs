using Unity.Netcode;
using UnityEngine;

namespace NetPoc
{
    /// The shared state both players see: the team score and each pylon's hp. Only the host writes it.
    public class NetMatch : NetworkBehaviour
    {
        public static NetMatch I { get; private set; }
        public readonly NetworkVariable<int> Score = new NetworkVariable<int>();
        public NetworkList<int> PylonHp;
        readonly float[] respawn = new float[NetPocRules.PylonCount];

        void Awake()
        {
            I = this;
            PylonHp = new NetworkList<int>();
        }

        public override void OnNetworkSpawn()
        {
            I = this;
            Debug.Log($"NETPOC match spawned server={IsServer}");
            if (!IsServer) return;
            Score.Value = 0;
            PylonHp.Clear();
            for (var i = 0; i < NetPocRules.PylonCount; i++) PylonHp.Add(NetPocRules.PylonHp);
        }

        public override void OnNetworkDespawn()
        {
            if (I == this) I = null;
        }

        public int Hp(int i) => IsSpawned && i < PylonHp.Count ? PylonHp[i] : NetPocRules.PylonHp;

        /// Host only: a shot landed on pylon i.
        public void ServerHit(int i, int damage)
        {
            if (!IsServer || i < 0 || i >= PylonHp.Count) return;
            var (hp, broke) = NetPocRules.Hit(PylonHp[i], damage);
            PylonHp[i] = hp;
            if (!broke) return;
            Score.Value++;
            respawn[i] = NetPocRules.PylonRespawn;
        }

        void Update()
        {
            if (!IsSpawned || !IsServer) return;
            for (var i = 0; i < PylonHp.Count; i++)
            {
                if (PylonHp[i] > 0) continue;
                respawn[i] = NetPocRules.TickRespawn(respawn[i], Time.deltaTime);
                if (respawn[i] <= 0f) PylonHp[i] = NetPocRules.PylonHp;
            }
        }
    }
}

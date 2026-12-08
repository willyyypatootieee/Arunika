using System.Collections.Generic;
using UnityEngine;

namespace HikingWorld
{
    /// <summary>Spatially indexed trunk collision for instanced trees; only nearby trunks enter physics.</summary>
    [DefaultExecutionOrder(-9000)]
    public sealed class ForestCollision : MonoBehaviour
    {
        public MountainPlayer player;
        public float radius = 38;
        struct Trunk
        {
            public Vector3 position;
            public float radius, height;
        }
        readonly Dictionary<Vector2Int, List<Trunk>> cells = new Dictionary<Vector2Int, List<Trunk>>();
        readonly List<CapsuleCollider> pool = new List<CapsuleCollider>();
        Vector3 lastPosition = Vector3.positiveInfinity;
        public int IndexedTrees { get; private set; }
        public int ActiveColliders { get; private set; }
        static Vector2Int Cell(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / 16), Mathf.FloorToInt(p.z / 16));
        void Start()
        {
            foreach (var region in FindObjectsByType<RegionalVegetation>(FindObjectsSortMode.None))
            {
                if (region.groundCover || region.batches == null || region.batches.Length == 0)
                    continue;
                var batch = region.batches[0];
                if (batch.mesh == null || batch.matrices == null)
                    continue;
                foreach (var m in batch.matrices)
                {
                    Vector3 p = m.GetColumn(3);
                    var key = Cell(p);
                    if (!cells.TryGetValue(key, out var list))
                        cells[key] = list = new List<Trunk>();
                    float scale = ((Vector3)m.GetColumn(0)).magnitude;
                    list.Add(new Trunk { position = p, radius = Mathf.Clamp(scale * .13f, .12f, .75f),
                                         height = Mathf.Clamp(batch.mesh.bounds.size.y *
                                                                  ((Vector3)m.GetColumn(1)).magnitude * .32f,
                                                              2.4f, 8) });
                    IndexedTrees++;
                }
            }
            Refresh();
        }
        void FixedUpdate()
        {
            if (player != null && (player.Position - lastPosition).sqrMagnitude > 4)
                Refresh();
        }
        public void Refresh()
        {
            if (player == null)
                return;
            lastPosition = player.Position;
            var key = Cell(lastPosition);
            int count = 0, range = Mathf.CeilToInt(radius / 16);
            for (int x = -range; x <= range; x++)
                for (int z = -range; z <= range; z++)
                {
                    if (!cells.TryGetValue(key + new Vector2Int(x, z), out var trees))
                        continue;
                    foreach (var tree in trees)
                    {
                        var delta = tree.position - lastPosition;
                        delta.y = 0;
                        if (delta.sqrMagnitude > radius * radius)
                            continue;
                        if (count == pool.Count)
                        {
                            var go = new GameObject("Nearby tree trunk");
                            go.transform.SetParent(transform, false);
                            go.layer = 8;
                            pool.Add(go.AddComponent<CapsuleCollider>());
                        }
                        var c = pool[count++];
                        c.transform.position = tree.position;
                        c.radius = tree.radius;
                        c.height = tree.height;
                        c.center = Vector3.up * tree.height * .5f;
                        c.enabled = true;
                    }
                }
            for (int i = count; i < pool.Count; i++)
                pool[i].enabled = false;
            ActiveColliders = count;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace ProjectMountain
{
    public sealed class MountainTerrain : MonoBehaviour
    {
        [SerializeField] private GameBalance balance;
        [SerializeField] private Material surfaceMaterial;
        [SerializeField] private Material groundMaterial;
        [SerializeField] private Camera view;

        private struct Chunk
        {
            public Mesh mesh;
            public MeshCollider collider;
            public MeshRenderer renderer;
            public List<GroundKind> kinds;
        }

        private readonly Dictionary<Vector3Int, Chunk> chunks = new();
        private readonly Dictionary<Collider, List<GroundKind>> triangleKinds = new();
        private SurfaceNets mesher;
        private Collider floorCollider;
        private readonly RaycastHit[] supportHits = new RaycastHit[32];
        public event System.Action<Vector3, float> Excavated;
        public MountainField Field { get; private set; }
        public GameBalance Balance => balance;
        public Camera View => view;

        private void Awake() => Initialize(balance, surfaceMaterial, groundMaterial, view);

        public void Initialize(GameBalance settings, Material surface, Material floor, Camera camera)
        {
            if (Field != null) return;
            balance = settings;
            surfaceMaterial = surface;
            groundMaterial = floor;
            view = camera;
            if (balance == null || surfaceMaterial == null || groundMaterial == null) return;
            Field = new MountainField(balance);
            mesher = new SurfaceNets(Field.ChunkCells * MountainField.SamplesPerCell);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.SetParent(transform, false);
            ground.transform.localPosition = Vector3.down * .5f;
            ground.transform.localScale = new Vector3(balance.groundWidth, 1, balance.groundWidth);
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMaterial;
            floorCollider = ground.GetComponent<Collider>();

            Vector3Int size = Field.ChunkCount;
            for (int z = 0; z < size.z; z++)
            for (int y = 0; y < size.y; y++)
            for (int x = 0; x < size.x; x++)
            {
                var chunk = new Vector3Int(x, y, z);
                Rebuild(chunk);
            }
        }

        public DigResult Dig(Vector3 point, float radius, ToolKind tool, double capacity, out GroundVolume removed)
        {
            var result = Field.Dig(point, radius, tool, capacity, out removed);
            if (result == DigResult.Removed)
            {
                RefreshDirty();
                Excavated?.Invoke(point, radius);
            }
            return result;
        }

        public bool Owns(Collider collider) => collider is MeshCollider && collider.transform.parent == transform;

        public bool TryGetKind(RaycastHit hit, out GroundKind kind)
        {
            kind = default;
            if (hit.collider == null || !triangleKinds.TryGetValue(hit.collider, out var kinds) ||
                hit.triangleIndex < 0 || hit.triangleIndex >= kinds.Count) return false;
            kind = kinds[hit.triangleIndex];
            return true;
        }

        public bool FindSupport(Vector3 from, out RaycastHit support)
        {
            int hits = Physics.RaycastNonAlloc(from, Vector3.down, supportHits, balance.height * 3,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            support = default;
            float closest = float.PositiveInfinity;
            for (int i = 0; i < hits; i++)
            {
                RaycastHit candidate = supportHits[i];
                if (candidate.distance >= closest || (candidate.collider != floorCollider && !Owns(candidate.collider))) continue;
                support = candidate;
                closest = candidate.distance;
            }
            return support.collider != null;
        }

        public void KeepDebugPatch(float fraction)
        {
            Field.KeepDebugPatch(fraction);
            RefreshDirty();
        }

        public int MeshCount => chunks.Count;
        public int Revision { get; private set; }

        public void RefreshDirty()
        {
            foreach (var chunk in Field.DirtyChunks) Rebuild(chunk);
            Field.DirtyChunks.Clear();
            Revision++;
        }

        private bool HasNearbyDensity(Vector3Int chunk)
        {
            for (int z = -1; z <= 1; z++)
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
                if (Field.ChunkVolume(chunk + new Vector3Int(x, y, z)) > 0) return true;
            return false;
        }

        private void Rebuild(Vector3Int key)
        {
            if (!HasNearbyDensity(key))
            {
                if (!chunks.TryGetValue(key, out Chunk empty)) return;
                empty.collider.sharedMesh = null;
                empty.renderer.enabled = false;
                empty.mesh.Clear();
                empty.kinds.Clear();
                return;
            }
            if (!chunks.TryGetValue(key, out Chunk chunk))
            {
                var mesh = new Mesh { name = $"Mountain {key}" };
                var kinds = new List<GroundKind>();
                mesher.Build(Field, key, mesh, kinds);
                if (mesh.vertexCount == 0)
                {
                    DisposeMesh(mesh);
                    return;
                }

                var obj = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
                obj.transform.SetParent(transform, false);
                obj.GetComponent<MeshFilter>().sharedMesh = mesh;
                chunk = new Chunk { mesh = mesh, collider = obj.GetComponent<MeshCollider>(), renderer = obj.GetComponent<MeshRenderer>(), kinds = kinds };
                chunk.renderer.sharedMaterial = surfaceMaterial;
                chunks.Add(key, chunk);
                triangleKinds.Add(chunk.collider, kinds);
            }
            else
            {
                chunk.collider.sharedMesh = null;
                mesher.Build(Field, key, chunk.mesh, chunk.kinds);
            }

            bool hasSurface = chunk.mesh.vertexCount > 0;
            chunk.renderer.enabled = hasSurface;
            chunk.collider.sharedMesh = hasSurface ? chunk.mesh : null;
        }

        private void OnDestroy()
        {
            foreach (var chunk in chunks.Values) DisposeMesh(chunk.mesh);
        }

        private static void DisposeMesh(Mesh mesh)
        {
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
    }
}

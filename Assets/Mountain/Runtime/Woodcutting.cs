using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjectMountain
{
    public sealed class Woodcutting : IDisposable
    {
        public sealed class Tree
        {
            public TreeKind Kind { get; internal set; }
            public Transform Transform { get; internal set; }
            public int ChopsLeft { get; internal set; }
            internal float fallElapsed, fallAngle;
            internal Vector3 fallAxis;
        }

        public sealed class Log
        {
            public TreeKind Kind { get; internal set; }
            public Collider Collider { get; internal set; }
            public Vector3 Position => Collider.transform.position;
            internal float fallSpeed;
        }

        private readonly Transform parent;
        private readonly MountainTerrain terrain;
        private readonly GameBalance balance;
        private readonly Material wood;
        private readonly Material[] crowns;
        private readonly Mesh cone;
        private readonly Dictionary<Collider, Tree> trees = new();
        private readonly Dictionary<Collider, Log> logs = new();
        private readonly List<Collider> finished = new();

        public IEnumerable<Tree> Trees => trees.Values;
        public IEnumerable<Log> Logs => logs.Values;
        public int StandingCount { get; private set; }
        public int TreeCount => trees.Count;
        public int LogCount => logs.Count;

        public Woodcutting(Transform owner, MountainTerrain terrain, Shader shader)
        {
            parent = new GameObject("Forest").transform;
            parent.SetParent(owner, false);
            this.terrain = terrain;
            balance = terrain.Balance;
            wood = new Material(shader) { name = "Wood", color = balance.woodTint };
            crowns = new Material[balance.trees.Length];
            for (int i = 0; i < crowns.Length; i++)
                crowns[i] = new Material(shader) { name = balance.trees[i].label, color = balance.trees[i].crownTint };
            cone = WorldMeshes.Cone(balance.pineConeSides);
            Populate();
            terrain.Excavated += CheckSupport;
        }

        private void Populate()
        {
            var random = new System.Random(balance.forestSeed);
            var positions = new List<Vector2>();
            float minimumSquared = balance.treeSpacing * balance.treeSpacing;
            Physics.SyncTransforms();
            for (int i = balance.trees.Length - 1; i >= 0; i--)
            {
                TreeKind kind = (TreeKind)i;
                int placed = 0;
                int requested = balance.trees[i].count;
                for (int attempt = 0; attempt < balance.treePlacementAttempts && placed < requested; attempt++)
                {
                    float x = ((float)random.NextDouble() * 2 - 1) * balance.radius;
                    float z = ((float)random.NextDouble() * 2 - 1) * balance.radius;
                    var p = new Vector2(x, z);
                    if (p.sqrMagnitude >= balance.radius * balance.radius ||
                        positions.Exists(occupied => (p - occupied).sqrMagnitude < minimumSquared)) continue;
                    float minHeight = kind == TreeKind.OldGrowth ? balance.height * balance.oldGrowthMinHeight : 0;
                    if (terrain.Field.SurfaceHeight(x, z) <= minHeight) continue;
                    if (!terrain.FindSupport(new Vector3(x, balance.height * 2, z), out var hit) ||
                        !terrain.Owns(hit.collider) || hit.point.y <= minHeight) continue;
                    SpawnTree(kind, hit.point, (float)random.NextDouble() * 360);
                    positions.Add(p);
                    placed++;
                }
                if (placed != requested)
                    Debug.LogWarning($"{kind}: placed {placed}/{requested} trees with the current GameBalance.");
            }
        }

        private void SpawnTree(TreeKind kind, Vector3 position, float yaw)
        {
            GameBalance.Tree definition = balance.trees[(int)kind];
            var obj = new GameObject(definition.label);
            obj.transform.SetParent(parent, false);
            obj.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            float trunkHeight = definition.height * balance.trunkHeightRatio;
            var trunk = WorldMeshes.Primitive("Trunk", PrimitiveType.Cylinder, obj.transform, wood, false);
            trunk.transform.localPosition = Vector3.up * ((trunkHeight - balance.trunkEmbedDepth) * .5f);
            trunk.transform.localScale = new Vector3(definition.trunkDiameter, (trunkHeight + balance.trunkEmbedDepth) * .5f, definition.trunkDiameter);
            var collider = obj.AddComponent<CapsuleCollider>();
            collider.height = trunkHeight;
            collider.center = Vector3.up * (trunkHeight * .5f);
            collider.radius = definition.trunkDiameter * .5f;

            GameObject crown;
            Material material = crowns[(int)kind];
            if (kind == TreeKind.Pine)
            {
                crown = new GameObject("Crown", typeof(MeshFilter), typeof(MeshRenderer));
                crown.transform.SetParent(obj.transform, false);
                crown.GetComponent<MeshFilter>().sharedMesh = cone;
                crown.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            else
                crown = WorldMeshes.Primitive("Crown", PrimitiveType.Sphere, obj.transform, material, false);
            float crownHeight = definition.height * balance.crownHeightRatio;
            float crownWidth = definition.height * balance.crownWidthRatio;
            crown.transform.localPosition = Vector3.up * (definition.height - crownHeight * .5f);
            crown.transform.localScale = new Vector3(crownWidth, crownHeight, crownWidth);
            trees.Add(collider, new Tree { Kind = kind, Transform = obj.transform, ChopsLeft = definition.chops, fallElapsed = -1, fallAxis = obj.transform.right });
            StandingCount++;
        }

        public bool TryGetTree(Collider hit, out Tree tree) => trees.TryGetValue(hit, out tree) && tree.fallElapsed < 0;
        public bool TryGetLog(Collider hit, out Log log) => logs.TryGetValue(hit, out log);

        public bool Chop(Collider hit)
        {
            if (!TryGetTree(hit, out var tree)) return false;
            tree.ChopsLeft--;
            if (tree.ChopsLeft == 0) BeginFall(hit, tree);
            return true;
        }

        public bool PickUp(Collider hit, MountainInventory inventory)
        {
            if (!logs.TryGetValue(hit, out var log) || !inventory.TryStoreLog(log.Kind)) return false;
            logs.Remove(hit);
            hit.enabled = false;
            Object.Destroy(hit.gameObject);
            return true;
        }

        private void BeginFall(Collider collider, Tree tree)
        {
            tree.fallElapsed = 0;
            collider.enabled = false;
            StandingCount--;
        }

        private void CheckSupport(Vector3 point, float radius)
        {
            float reach = radius + balance.stumpRadius + balance.stumpDepth;
            foreach (var pair in trees)
            {
                Tree tree = pair.Value;
                if (tree.fallElapsed >= 0 || (tree.Transform.position - point).sqrMagnitude > reach * reach) continue;
                if (!HasSupport(tree.Transform.position)) BeginFall(pair.Key, tree);
            }
        }

        private bool HasSupport(Vector3 root)
        {
            float radius = balance.stumpRadius;
            float step = MountainField.SampleSpacing * .5f;
            for (float z = -radius; z <= radius + .001f; z += step)
            for (float x = -radius; x <= radius + .001f; x += step)
            {
                if (x * x + z * z > radius * radius + .001f) continue;
                for (float depth = step * .5f; depth <= balance.stumpDepth; depth += step)
                {
                    Vector3 point = root + new Vector3(x, -depth, z);
                    if (point.y <= 0 || terrain.Field.IsSolid(point)) return true;
                }
            }
            return false;
        }

        public void Tick(float deltaTime)
        {
            foreach (Log log in logs.Values) Settle(log, deltaTime);
            finished.Clear();
            foreach (var pair in trees)
            {
                Tree tree = pair.Value;
                if (tree.fallElapsed < 0) continue;
                tree.fallElapsed += deltaTime;
                float fraction = Mathf.Clamp01(tree.fallElapsed / balance.treeFallSeconds);
                float targetAngle = 90 * fraction * fraction;
                tree.Transform.Rotate(tree.fallAxis, targetAngle - tree.fallAngle, Space.World);
                tree.fallAngle = targetAngle;
                if (fraction >= 1) finished.Add(pair.Key);
            }

            foreach (Collider collider in finished)
            {
                Tree tree = trees[collider];
                SpawnLogs(tree);
                trees.Remove(collider);
                Object.Destroy(tree.Transform.gameObject);
            }
        }

        private void SpawnLogs(Tree tree)
        {
            int count = balance.trees[(int)tree.Kind].logs;
            Vector3 line = Vector3.Cross(tree.fallAxis, Vector3.up);
            for (int index = 0; index < count; index++)
            {
                var obj = WorldMeshes.Primitive("Log", PrimitiveType.Cylinder, parent, wood);
                obj.transform.localScale = new Vector3(balance.logDiameter, balance.logLength * .5f, balance.logDiameter);
                float spread = (index - (count - 1) * .5f) * balance.logSpacing;
                obj.transform.position = tree.Transform.position + line * (balance.logLength * .5f + balance.stumpRadius)
                    + tree.fallAxis * spread + Vector3.up * balance.logDiameter;
                obj.transform.rotation = Quaternion.FromToRotation(Vector3.up, line);
                var log = new Log { Kind = tree.Kind, Collider = obj.GetComponent<Collider>() };
                logs.Add(log.Collider, log);
                if (terrain.FindSupport(obj.transform.position + Vector3.up * balance.height, out var hit))
                    obj.transform.position = new Vector3(obj.transform.position.x,
                        Mathf.Max(obj.transform.position.y, hit.point.y + balance.logDiameter * .5f), obj.transform.position.z);
                Settle(log, 0);
            }
        }

        private void Settle(Log log, float dt)
        {
            Vector3 p = log.Position;
            float radius = balance.logDiameter * .5f;
            if (!terrain.FindSupport(p + Vector3.up * balance.logDiameter, out var hit)) return;
            float rest = hit.point.y + radius;
            log.fallSpeed += balance.gravity * dt;
            float next = Mathf.Max(rest, p.y - log.fallSpeed * dt);
            if (next != p.y) log.Collider.transform.position = new Vector3(p.x, next, p.z);
            if (next == rest)
            {
                log.fallSpeed = 0;
                Vector3 tangent = Vector3.Cross(hit.normal, Vector3.up);
                if (tangent.sqrMagnitude > .01f)
                    log.Collider.transform.rotation = Quaternion.FromToRotation(Vector3.up, tangent.normalized);
            }
        }

        internal void RemoveAllTrees()
        {
            foreach (var pair in trees)
            {
                pair.Key.enabled = false;
                Object.Destroy(pair.Value.Transform.gameObject);
            }
            trees.Clear();
            StandingCount = 0;
        }

        public void Dispose()
        {
            if (terrain != null) terrain.Excavated -= CheckSupport;
            if (parent != null) Object.Destroy(parent.gameObject);
            Object.Destroy(wood);
            foreach (var crown in crowns) Object.Destroy(crown);
            Object.Destroy(cone);
        }
    }
}

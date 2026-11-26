using UnityEngine;

namespace ProjectMountain
{
    internal static class WorldMeshes
    {
        public static GameObject Primitive(string name, PrimitiveType shape, Transform parent, Material material, bool collider = true)
        {
            var obj = GameObject.CreatePrimitive(shape);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!collider)
            {
                var component = obj.GetComponent<Collider>();
                component.enabled = false;
                Object.Destroy(component);
            }
            return obj;
        }

        public static Mesh Cone(int sides)
        {
            var vertices = new Vector3[sides * 6];
            var triangles = new int[vertices.Length];
            for (int i = 0; i < sides; i++)
            {
                float a = i * 2 * Mathf.PI / sides;
                float b = (i + 1) * 2 * Mathf.PI / sides;
                Vector3 left = new(.5f * Mathf.Cos(a), -.5f, .5f * Mathf.Sin(a));
                Vector3 right = new(.5f * Mathf.Cos(b), -.5f, .5f * Mathf.Sin(b));
                int start = i * 6;
                vertices[start] = left;
                vertices[start + 1] = Vector3.up * .5f;
                vertices[start + 2] = right;
                vertices[start + 3] = left;
                vertices[start + 4] = right;
                vertices[start + 5] = Vector3.down * .5f;
            }

            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
            var mesh = new Mesh { name = "Pine cone", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}

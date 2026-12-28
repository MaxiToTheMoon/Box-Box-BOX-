using System.Collections.Generic;
using UnityEngine;

internal static class PandinoDebris
{
    private readonly struct Vertex
    {
        public readonly Vector3 Position;
        public readonly Vector3 Normal;
        public readonly Vector2 UV;

        public Vertex(Vector3 position, Vector3 normal, Vector2 uv)
        {
            Position = position;
            Normal = normal;
            UV = uv;
        }

        public static Vertex Lerp(Vertex a, Vertex b, float t) =>
            new(Vector3.Lerp(a.Position, b.Position, t),
                Vector3.Lerp(a.Normal, b.Normal, t).normalized, Vector2.Lerp(a.UV, b.UV, t));
    }

    public static List<Rigidbody> Build(Transform parent, GameObject visual, List<Mesh> ownedMeshes)
    {
        MeshFilter[] sources = visual.GetComponentsInChildren<MeshFilter>();
        var parts = new List<Rigidbody>();
        if (sources.Length == 0) return parts;
        foreach (MeshFilter source in sources)
            if (source.sharedMesh == null || !source.sharedMesh.isReadable)
                return parts;

        // Planes are in the aligned car's local space: separate the nose first,
        // then split both the nose and the main body into upper and lower pieces.
        const float noseStart = 0.16f;
        const float beltline = 0.16f;
        string[] names = { "Body Lower", "Body Upper", "Bonnet Lower", "Bonnet Upper",
            "Wheel Front Right", "Wheel Front Left", "Wheel Rear Right", "Wheel Rear Left" };
        var groups = new Transform[names.Length];
        var bounds = new Bounds[names.Length];
        for (int i = 0; i < groups.Length; i++)
        {
            groups[i] = new GameObject("Pandino " + names[i]).transform;
            groups[i].SetParent(parent, false);
        }

        var polygon = new List<Vertex>(5);
        var clipped = new List<Vertex>(5);
        foreach (MeshFilter source in sources)
        {
            if (!source.TryGetComponent(out MeshRenderer renderer)) continue;
            Mesh mesh = source.sharedMesh;
            Matrix4x4 toCar = parent.worldToLocalMatrix * source.transform.localToWorldMatrix;
            int wheel = WheelIndex(source.name);
            if (wheel >= 0)
            {
                Transform child = AddMesh(groups[wheel], mesh, renderer.sharedMaterials);
                child.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                child.localScale = source.transform.lossyScale;
                Include(ref bounds[wheel], groups[wheel].childCount == 1, mesh.bounds, toCar);
                continue;
            }

            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var uv = mesh.uv;
            Matrix4x4 normalMatrix = toCar.inverse.transpose;
            var carVertices = new Vertex[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
                carVertices[i] = new Vertex(toCar.MultiplyPoint3x4(vertices[i]),
                    normals.Length == vertices.Length ? normalMatrix.MultiplyVector(normals[i]).normalized : Vector3.up,
                    uv.Length == vertices.Length ? uv[i] : Vector2.zero);

            for (int piece = 0; piece < 4; piece++)
            {
                var positions = new List<Vector3>();
                var outNormals = new List<Vector3>();
                var outUV = new List<Vector2>();
                var triangles = new List<int>[mesh.subMeshCount];
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    triangles[sub] = new List<int>();
                    int[] indices = mesh.GetTriangles(sub);
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        polygon.Clear();
                        polygon.Add(carVertices[indices[i]]);
                        polygon.Add(carVertices[indices[i + 1]]);
                        polygon.Add(carVertices[indices[i + 2]]);
                        Clip(polygon, clipped, 2, noseStart, piece >= 2);
                        Clip(clipped, polygon, 1, beltline, (piece & 1) != 0);
                        for (int v = 1; v + 1 < polygon.Count; v++)
                        {
                            if (Vector3.Cross(polygon[v].Position - polygon[0].Position,
                                polygon[v + 1].Position - polygon[0].Position).sqrMagnitude < 1e-16f) continue;
                            AddVertex(polygon[0]);
                            AddVertex(polygon[v]);
                            AddVertex(polygon[v + 1]);
                        }
                    }

                    void AddVertex(Vertex vertex)
                    {
                        triangles[sub].Add(positions.Count);
                        positions.Add(vertex.Position);
                        outNormals.Add(vertex.Normal);
                        outUV.Add(vertex.UV);
                    }
                }

                if (positions.Count == 0) continue;
                var fragment = new Mesh { name = source.name + " " + names[piece] };
                if (positions.Count > ushort.MaxValue)
                    fragment.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                fragment.SetVertices(positions);
                fragment.SetNormals(outNormals);
                fragment.SetUVs(0, outUV);
                fragment.subMeshCount = triangles.Length;
                for (int i = 0; i < triangles.Length; i++) fragment.SetTriangles(triangles[i], i, false);
                fragment.RecalculateBounds();
                ownedMeshes.Add(fragment);
                AddMesh(groups[piece], fragment, renderer.sharedMaterials);
                Include(ref bounds[piece], groups[piece].childCount == 1, fragment.bounds, Matrix4x4.identity);
            }
        }

        for (int i = 0; i < groups.Length; i++)
        {
            Transform group = groups[i];
            if (group.childCount == 0)
            {
                Object.Destroy(group.gameObject);
                continue;
            }

            Vector3 center = bounds[i].center;
            foreach (Transform child in group) child.localPosition -= center;
            group.localPosition = center;
            group.gameObject.SetActive(false);
            var collider = group.gameObject.AddComponent<BoxCollider>();
            collider.size = bounds[i].size * 0.9f;
            collider.enabled = false;
            var body = group.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            parts.Add(body);
        }
        return parts;
    }

    private static int WheelIndex(string meshName)
    {
        const string prefix = "Oggetto_";
        if (meshName.StartsWith(prefix, System.StringComparison.Ordinal) &&
            int.TryParse(meshName.Substring(prefix.Length), out int number) && number >= 12 && number <= 27)
            return 4 + (number - 12) / 4;
        return -1;
    }

    private static Transform AddMesh(Transform parent, Mesh mesh, Material[] materials)
    {
        var child = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
        child.transform.SetParent(parent, false);
        child.GetComponent<MeshFilter>().sharedMesh = mesh;
        child.GetComponent<MeshRenderer>().sharedMaterials = materials;
        return child.transform;
    }

    private static void Include(ref Bounds combined, bool first, Bounds local, Matrix4x4 matrix)
    {
        for (int corner = 0; corner < 8; corner++)
        {
            Vector3 point = matrix.MultiplyPoint3x4(new Vector3(
                (corner & 1) == 0 ? local.min.x : local.max.x,
                (corner & 2) == 0 ? local.min.y : local.max.y,
                (corner & 4) == 0 ? local.min.z : local.max.z));
            if (first && corner == 0) combined = new Bounds(point, Vector3.zero);
            else combined.Encapsulate(point);
        }
    }

    private static void Clip(List<Vertex> input, List<Vertex> output, int axis, float plane, bool positive)
    {
        output.Clear();
        if (input.Count == 0) return;
        Vertex previous = input[input.Count - 1];
        float previousDistance = previous.Position[axis] - plane;
        foreach (Vertex current in input)
        {
            float distance = current.Position[axis] - plane;
            bool inside = positive ? distance >= 0f : distance <= 0f;
            bool previousInside = positive ? previousDistance >= 0f : previousDistance <= 0f;
            if (inside != previousInside)
                output.Add(Vertex.Lerp(previous, current, previousDistance / (previousDistance - distance)));
            if (inside) output.Add(current);
            previous = current;
            previousDistance = distance;
        }
    }
}

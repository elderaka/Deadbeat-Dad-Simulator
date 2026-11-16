using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class KampungMesh
{
    private readonly List<Vector3> vertices = new();
    private readonly List<Vector2> coordinates = new();
    private readonly Dictionary<Material, List<int>> triangles = new();

    internal void Face(Material paint, Vector3 a, Vector3 b, Vector3 c) => Add(paint, a, b, c, c, false);
    internal void Quad(Material paint, Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Add(paint, a, b, c, d, true);

    private void Add(Material paint, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool quad)
    {
        if (!triangles.TryGetValue(paint, out var indices))
        {
            indices = new List<int>();
            triangles.Add(paint, indices);
        }

        int first = vertices.Count;
        var normal = Vector3.Cross(b - a, c - a);
        AddVertex(a, normal);
        AddVertex(b, normal);
        AddVertex(c, normal);
        indices.Add(first);
        indices.Add(first + 1);
        indices.Add(first + 2);
        if (!quad) return;
        AddVertex(d, normal);
        indices.Add(first);
        indices.Add(first + 2);
        indices.Add(first + 3);
    }

    private void AddVertex(Vector3 point, Vector3 normal)
    {
        vertices.Add(point);
        if (Mathf.Abs(normal.y) >= Mathf.Max(Mathf.Abs(normal.x), Mathf.Abs(normal.z)))
            coordinates.Add(new Vector2(point.x, point.z) * .4f);
        else if (Mathf.Abs(normal.z) >= Mathf.Abs(normal.x))
            coordinates.Add(new Vector2(point.x, point.y) * .4f);
        else
            coordinates.Add(new Vector2(point.z, point.y) * .4f);
    }

    internal void Ground(Material paint, float x0, float z0, float x1, float z1, float height) =>
        Quad(paint, new Vector3(x0, height, z0), new Vector3(x0, height, z1),
            new Vector3(x1, height, z1), new Vector3(x1, height, z0));

    internal void Box(Material paint, Vector3 center, Vector3 size, Quaternion rotation = default)
    {
        if (rotation == default) rotation = Quaternion.identity;
        var h = size * .5f;
        Vector3 Corner(float x, float y, float z) => center + rotation * Vector3.Scale(h, new Vector3(x, y, z));
        var a = Corner(-1, -1, -1);
        var b = Corner(1, -1, -1);
        var c = Corner(1, -1, 1);
        var d = Corner(-1, -1, 1);
        var e = Corner(-1, 1, -1);
        var f = Corner(1, 1, -1);
        var g = Corner(1, 1, 1);
        var h0 = Corner(-1, 1, 1);
        Quad(paint, a, b, c, d);
        Quad(paint, e, h0, g, f);
        Quad(paint, a, e, f, b);
        Quad(paint, d, c, g, h0);
        Quad(paint, a, d, h0, e);
        Quad(paint, b, f, g, c);
    }

    internal void Beam(Material paint, Vector3 from, Vector3 to, float width, float depth)
    {
        var delta = to - from;
        Box(paint, (from + to) * .5f, new Vector3(width, delta.magnitude, depth),
            Quaternion.FromToRotation(Vector3.up, delta.normalized));
    }

    internal void Stem(Material paint, Vector3 from, Vector3 to, float lowerRadius, float upperRadius, int sides = 6)
    {
        var rotation = Quaternion.FromToRotation(Vector3.up, (to - from).normalized);
        for (int i = 0; i < sides; i++)
        {
            var left = Radial(i, sides);
            var right = Radial(i + 1, sides);
            Quad(paint, from + rotation * (left * lowerRadius), to + rotation * (left * upperRadius),
                to + rotation * (right * upperRadius), from + rotation * (right * lowerRadius));
        }
    }

    internal static Vector3 Radial(int side, int sides)
    {
        float angle = side * Mathf.PI * 2 / sides;
        return new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
    }

    internal void SaveUnder(Transform root, string directory, string name)
    {
        var mesh = new Mesh { name = name };
        if (vertices.Count > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, coordinates);
        mesh.subMeshCount = triangles.Count;
        var materials = new Material[triangles.Count];
        int index = 0;
        foreach (var pair in triangles)
        {
            materials[index] = pair.Key;
            mesh.SetTriangles(pair.Value, index++);
        }
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        MeshUtility.Optimize(mesh);

        string path = $"{directory}/{name}.asset";
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (saved == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            saved = mesh;
        }
        else
        {
            EditorUtility.CopySerialized(mesh, saved);
            Object.DestroyImmediate(mesh);
        }
        saved.UploadMeshData(false);
        EditorUtility.SetDirty(saved);
        AssetDatabase.SaveAssetIfDirty(saved);

        var section = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        section.transform.SetParent(root, false);
        section.GetComponent<MeshFilter>().sharedMesh = saved;
        section.GetComponent<MeshRenderer>().sharedMaterials = materials;
    }
}

using UnityEngine;

/// <summary>Builds a 1x1x1 four-sided pyramid, centred like Unity's cube.</summary>
public static class CapstoneMesh
{
    public static Mesh Create()
    {
        Vector3 top = new Vector3(0f, 0.5f, 0f);
        Vector3 a = new Vector3(-0.5f, -0.5f, -0.5f);
        Vector3 b = new Vector3(0.5f, -0.5f, -0.5f);
        Vector3 c = new Vector3(0.5f, -0.5f, 0.5f);
        Vector3 d = new Vector3(-0.5f, -0.5f, 0.5f);

        // Corners are repeated per face so every side gets a flat, sharp look.
        Vector3[] vertices =
        {
            a, top, b,
            b, top, c,
            c, top, d,
            d, top, a,
            a, b, c,
            a, c, d
        };

        int[] triangles = new int[vertices.Length];
        for (int i = 0; i < triangles.Length; i++) triangles[i] = i;

        Mesh mesh = new Mesh { name = "Capstone", vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}

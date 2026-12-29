using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the low-poly models from code, so there are no model files to import.
/// Props stand on y = 0. Each mesh is made once and then shared.
/// </summary>
public static class LowPoly
{
    private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

    public const float PalmHeight = 2.4f;
    public const float PalmLean = 0.5f;

    // ---------- Models ----------

    /// <summary>Top slab of an island: 1 wide and 1 tall, centred like a cube so the box collider fits.</summary>
    public static Mesh IslandTop()
    {
        return Get("IslandTop", b => b.Tube(18, -0.5f, 0.47f, 0.5f, 0.5f, 0.03f));
    }

    /// <summary>Hanging rock below an island, going down from y = 0 to y = -1.</summary>
    public static Mesh IslandRock()
    {
        return Get("IslandRock", b =>
        {
            b.Tube(11, -0.35f, 0.33f, 0f, 0.46f, 0.05f);
            b.Tube(9, -0.7f, 0.17f, -0.35f, 0.33f, 0.05f);
            b.Tube(7, -1f, 0.02f, -0.7f, 0.17f, 0.02f);
        });
    }

    public static Mesh PalmTrunk()
    {
        return Get("PalmTrunk", b =>
        {
            const int parts = 5;
            for (int i = 0; i < parts; i++)
            {
                float low = i / (float)parts;
                float high = (i + 1f) / parts;
                // Each part is wider at its top, which gives the ringed palm look.
                b.Tube(6, low * PalmHeight, 0.13f - 0.05f * low, high * PalmHeight, 0.17f - 0.06f * high, 0f,
                    PalmLean * low * low, PalmLean * high * high);
            }
        });
    }

    public static Mesh PalmLeaves()
    {
        return Get("PalmLeaves", b =>
        {
            const int leaves = 8;
            for (int i = 0; i < leaves; i++)
            {
                float angle = i * Mathf.PI * 2f / leaves;
                Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 side = new Vector3(-outward.z, 0f, outward.x) * 0.2f;
                float droop = i % 2 == 0 ? 0f : -0.18f;

                Vector3 root = Vector3.up * 0.05f;
                Vector3 middle = outward * 0.65f + Vector3.up * (0.22f + droop);
                Vector3 tip = outward * 1.2f + Vector3.up * (-0.28f + droop);
                Vector3 fold = Vector3.down * 0.1f;

                b.DoubleSided(root, middle + side + fold, middle);
                b.DoubleSided(root, middle, middle - side + fold);
                b.DoubleSided(middle, middle + side + fold, tip);
                b.DoubleSided(middle, tip, middle - side + fold);
            }
        });
    }

    /// <summary>Half ball with a radius and height of 1. Stretch it into dunes, bushes and clouds.</summary>
    public static Mesh Dome()
    {
        return Get("Dome", b =>
        {
            const int rings = 3;
            for (int i = 0; i < rings; i++)
            {
                float low = i * Mathf.PI / 2f / rings;
                float high = (i + 1) * Mathf.PI / 2f / rings;
                b.Tube(9, Mathf.Sin(low), Mathf.Cos(low), Mathf.Sin(high), Mathf.Max(Mathf.Cos(high), 0.001f), 0f);
            }
        });
    }

    public static Mesh Boulder()
    {
        return Get("Boulder", b =>
        {
            b.Tube(7, 0f, 0.85f, 0.45f, 1f, 0.12f);
            b.Tube(7, 0.45f, 1f, 1f, 0.5f, 0.12f);
        });
    }

    public static Mesh Obelisk()
    {
        return Get("Obelisk", b =>
        {
            b.Tube(4, 0f, 0.5f, 0.2f, 0.5f, 0f);
            b.Tube(4, 0.2f, 0.36f, 2.7f, 0.24f, 0f);
        });
    }

    public static Mesh Column()
    {
        return Get("Column", b =>
        {
            b.Tube(8, 0f, 0.38f, 0.15f, 0.38f, 0f);
            b.Tube(8, 0.15f, 0.24f, 1.5f, 0.2f, 0f);
            b.Tube(8, 1.5f, 0.2f, 1.75f, 0.38f, 0f);
        });
    }

    /// <summary>Four-sided point with a radius and height of 1: tents and obelisk tips.</summary>
    public static Mesh Point()
    {
        return Get("Point", b => b.Tube(4, 0f, 1f, 1f, 0.001f, 0f));
    }

    /// <summary>Flat disc with a radius of 1.</summary>
    public static Mesh Pool()
    {
        return Get("Pool", b => b.Tube(12, 0f, 1f, 0.05f, 1f, 0.08f));
    }

    public static Mesh Reeds()
    {
        return Get("Reeds", b =>
        {
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 2.4f;
                Vector3 foot = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.12f;
                Vector3 side = new Vector3(-foot.z, 0f, foot.x) * 0.5f;
                b.DoubleSided(foot - side, foot * 2.6f + Vector3.up * (0.6f + 0.1f * i), foot + side);
            }
        });
    }

    // ---------- Building ----------

    private static Mesh Get(string name, System.Action<Builder> build)
    {
        Mesh mesh;
        if (Cache.TryGetValue(name, out mesh) && mesh != null) return mesh;

        Builder builder = new Builder();
        build(builder);
        mesh = builder.Finish(name);
        Cache[name] = mesh;
        return mesh;
    }

    private class Builder
    {
        // Corners are never shared between faces. That keeps every face flat and sharp.
        private readonly List<Vector3> corners = new List<Vector3>();

        private void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            corners.Add(a);
            corners.Add(b);
            corners.Add(c);
        }

        public void DoubleSided(Vector3 a, Vector3 b, Vector3 c)
        {
            Triangle(a, b, c);
            Triangle(a, c, b);
        }

        /// <summary>Closed ring of faces between two heights. Cones, slabs and columns are all tubes.</summary>
        public void Tube(int sides, float lowY, float lowRadius, float highY, float highRadius, float roughness,
            float lowShift = 0f, float highShift = 0f)
        {
            Vector3 lowCenter = new Vector3(lowShift, lowY, 0f);
            Vector3 highCenter = new Vector3(highShift, highY, 0f);

            for (int i = 0; i < sides; i++)
            {
                Vector3 low0 = Corner(i, sides, lowCenter, lowRadius, roughness);
                Vector3 low1 = Corner(i + 1, sides, lowCenter, lowRadius, roughness);
                Vector3 high0 = Corner(i, sides, highCenter, highRadius, roughness);
                Vector3 high1 = Corner(i + 1, sides, highCenter, highRadius, roughness);

                Triangle(low0, high0, high1);
                Triangle(low0, high1, low1);
                Triangle(highCenter, high1, high0);
                Triangle(lowCenter, low0, low1);
            }
        }

        // The wobble depends only on the corner number, so neighbouring faces always meet.
        private static Vector3 Corner(int index, int sides, Vector3 center, float radius, float roughness)
        {
            index %= sides;
            float angle = (index + 0.5f) * Mathf.PI * 2f / sides;
            float wobble = radius + Mathf.Sin(index * 7.3f) * roughness * 0.5f;
            return center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * wobble;
        }

        public Mesh Finish(string name)
        {
            int[] triangles = new int[corners.Count];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;

            Mesh mesh = new Mesh { name = name, vertices = corners.ToArray(), triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    internal static class OctopusEffectMesh
    {
        private const int ArmSegments = 26;

        internal readonly struct ArmPalette
        {
            public readonly Color32 Outline, Shadow, Midtone, Highlight, Cup;

            public ArmPalette(Color32 outline, Color32 shadow, Color32 midtone, Color32 highlight, Color32 cup)
            {
                Outline = outline;
                Shadow = shadow;
                Midtone = midtone;
                Highlight = highlight;
                Cup = cup;
            }
        }

        internal static void Arm(VertexHelper mesh, Vector2 start, Vector2 bend, Vector2 curl, Vector2 tip,
            float baseRadius, float tipRadius, ArmPalette palette)
        {
            int first = mesh.currentVertCount;
            for (int i = 0; i <= ArmSegments; i++)
            {
                float t = i / (float)ArmSegments;
                Sample(start, bend, curl, tip, t, out Vector2 point, out Vector2 normal);
                float radius = Mathf.Lerp(baseRadius, tipRadius, t);
                Vertex(mesh, point - normal * radius, palette.Outline);
                Vertex(mesh, point - normal * (radius * .82f), palette.Shadow);
                Vertex(mesh, point + normal * (radius * .16f), palette.Midtone);
                Vertex(mesh, point + normal * (radius * .63f), palette.Highlight);
                Vertex(mesh, point + normal * radius, palette.Outline);
                if (i > 0) JoinRows(mesh, first + 5 * (i - 1), first + 5 * i, 5);
            }

            Disc(mesh, tip, tipRadius, palette.Outline);
            Disc(mesh, tip, tipRadius * .70f, palette.Midtone);
            for (int i = 0; i < 3; i++)
            {
                Sample(start, bend, curl, tip, .66f + i * .10f, out Vector2 point, out Vector2 normal);
                float radius = tipRadius * (1.08f - i * .17f);
                Vector2 center = point - normal * radius;
                Disc(mesh, center, radius, palette.Shadow);
                Disc(mesh, center + Vector2.up * radius * .14f, radius * .65f, palette.Cup);
            }
        }

        private static void Sample(Vector2 start, Vector2 a, Vector2 b, Vector2 tip, float t,
            out Vector2 point, out Vector2 normal)
        {
            float s = 1f - t;
            Vector2 tangent = s * s * (a - start) + 2f * s * t * (b - a) + t * t * (tip - b);
            point = s * s * s * start + 3f * s * s * t * a + 3f * s * t * t * b + t * t * t * tip;
            normal = new Vector2(-tangent.y, tangent.x).normalized;
        }

        internal static void Disc(VertexHelper mesh, Vector2 center, float radius, Color32 color)
        {
            const int sides = 12;
            int first = mesh.currentVertCount;
            Vertex(mesh, center, color);
            for (int i = 0; i < sides; i++)
            {
                float angle = i * (2f * Mathf.PI / sides);
                Vertex(mesh, center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, color);
            }
            for (int i = 0; i < sides; i++)
                mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % sides);
        }

        internal static void JoinRows(VertexHelper mesh, int left, int right, int count)
        {
            for (int i = 0; i < count - 1; i++)
            {
                mesh.AddTriangle(left + i, right + i, right + i + 1);
                mesh.AddTriangle(left + i, right + i + 1, left + i + 1);
            }
        }

        internal static void Vertex(VertexHelper mesh, Vector2 point, Color32 color) =>
            mesh.AddVert((Vector3)point, color, Vector2.zero);
    }
}


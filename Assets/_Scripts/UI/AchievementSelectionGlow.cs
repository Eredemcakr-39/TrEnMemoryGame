using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class AchievementSelectionGlow : MaskableGraphic
    {
        private const int ArcSegments = 16;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float radius = Mathf.Min(rect.width, rect.height) * .5f;
            if (radius <= 1f) return;

            float softEdge = Mathf.Min(12f, radius * .31f);
            float straight = rect.width * .5f - radius;
            var edge = color;
            edge.a = 0f;

            DrawCap(mesh, rect.center + Vector2.right * straight, radius, softEdge, -Mathf.PI * .5f, edge);
            DrawCap(mesh, rect.center - Vector2.right * straight, radius, softEdge, Mathf.PI * .5f, edge);

            int count = mesh.currentVertCount;
            for (int outer = 0; outer < count; outer += 2)
            {
                int next = (outer + 2) % count;
                mesh.AddTriangle(outer, outer + 1, next);
                mesh.AddTriangle(next, outer + 1, next + 1);
            }
        }

        private void DrawCap(VertexHelper mesh, Vector2 center, float radius, float softEdge, float start, Color edge)
        {
            for (int i = 0; i <= ArcSegments; i++)
            {
                float angle = start + Mathf.PI * i / ArcSegments;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(center + direction * radius, edge, Vector2.zero);
                mesh.AddVert(center + direction * (radius - softEdge), color, Vector2.zero);
            }
        }
    }
}


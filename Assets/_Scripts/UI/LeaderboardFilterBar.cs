using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class LeaderboardFilterBar : MaskableGraphic
    {
        private const int SegmentCount = 3;
        private const int CurveSteps = 40;

        private static readonly Gradient Edge = MakeGradient(
            Key(0f, 50, 127, 177), Key(.24f, 83, 193, 228), Key(.72f, 42, 140, 190), Key(1f, 67, 146, 190));
        private static readonly Gradient Rim = MakeGradient(
            Key(0f, 58, 151, 200), Key(.06f, 105, 222, 246), Key(.13f, 172, 247, 254),
            Key(.47f, 96, 209, 244), Key(.84f, 111, 218, 249), Key(1f, 201, 251, 255));
        private static readonly Gradient Track = MakeGradient(
            Key(0f, 101, 214, 248), Key(.12f, 72, 177, 235), Key(.29f, 38, 124, 187),
            Key(.52f, 38, 131, 194), Key(.86f, 94, 198, 242), Key(1f, 144, 225, 252));
        private static readonly Gradient Selected = MakeGradient(
            Key(0f, 117, 225, 245), Key(.2f, 61, 197, 228), Key(.4f, 42, 175, 211),
            Key(.62f, 65, 195, 222), Key(1f, 163, 245, 252));

        private float position;
        private Tween slide;

        internal void Select(int cardCount, bool animate)
        {
            float target = (CompetitiveScores.NormalizeCardCount(cardCount) - 12) / 4f;
            slide?.Kill();
            slide = null;

            if (!animate || !isActiveAndEnabled || Mathf.Approximately(position, target))
            {
                MoveSelection(target);
                return;
            }

            slide = DOTween.To(() => position, MoveSelection, target, .26f)
                .SetEase(Ease.OutCubic).SetUpdate(true).OnKill(() => slide = null);
        }

        protected override void OnDisable()
        {
            slide?.Kill();
            base.OnDisable();
        }

        private void MoveSelection(float value)
        {
            position = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect frame = GetPixelAdjustedRect();
            if (frame.width < 12f || frame.height < 12f) return;

            float height = frame.height;
            AddCapsule(mesh, frame, Edge);
            AddCapsule(mesh, Inset(frame, height * .033f), Rim);

            Rect track = Inset(frame, height * .091f);
            AddCapsule(mesh, track, Track);
            float width = track.width / SegmentCount;
            AddDivider(mesh, track, track.xMin + width, -1f);
            AddDivider(mesh, track, track.xMax - width, 1f);

            float start = track.xMin + position * width;
            float gap = height * .018f;
            var selected = new Rect(start + gap, track.yMin + gap, width - gap * 2f, track.height - gap * 2f);
            AddCapsule(mesh, selected, Selected);

            Vector2 leftGlint = new Vector2(frame.xMin + height * .38f, frame.yMax - height * .215f);
            Vector2 rightGlint = new Vector2(frame.xMax - height * .38f, frame.yMax - height * .215f);
            AddGlint(mesh, leftGlint, new Vector2(.16f, .067f) * height, 28f, 246);
            AddGlint(mesh, rightGlint, new Vector2(.15f, .057f) * height, -28f, 226);
            AddGlint(mesh, leftGlint + new Vector2(.24f, .065f) * height, new Vector2(.045f, .024f) * height, 16f, 206);
        }

        private static Rect Inset(Rect rect, float amount)
        {
            return Rect.MinMaxRect(rect.xMin + amount, rect.yMin + amount, rect.xMax - amount, rect.yMax - amount);
        }

        private static GradientColorKey Key(float time, byte r, byte g, byte b)
        {
            return new GradientColorKey(new Color32(r, g, b, 255), time);
        }

        private static Gradient MakeGradient(params GradientColorKey[] colors)
        {
            var gradient = new Gradient();
            gradient.SetKeys(colors, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }

        private static void AddCapsule(VertexHelper mesh, Rect rect, Gradient palette)
        {
            int start = mesh.currentVertCount;
            float radius = Mathf.Min(rect.height * .5f, rect.width * .5f);
            for (int i = 0; i <= CurveSteps; i++)
            {
                float angle = Mathf.PI * i / CurveSteps;
                float t = (1f - Mathf.Cos(angle)) * .5f;
                float y = Mathf.Lerp(rect.yMin, rect.yMax, t);
                float inset = radius * (1f - Mathf.Sin(angle));
                Color shade = palette.Evaluate(t);
                mesh.AddVert(new Vector3(rect.xMin + inset, y), shade, Vector2.zero);
                mesh.AddVert(new Vector3(rect.xMax - inset, y), shade, Vector2.zero);

                if (i == 0) continue;
                int left = start + (i - 1) * 2;
                mesh.AddTriangle(left, left + 2, left + 1);
                mesh.AddTriangle(left + 1, left + 2, left + 3);
            }
        }

        private static void AddDivider(VertexHelper mesh, Rect track, float center, float direction)
        {
            const int steps = 12;
            int start = mesh.currentVertCount;
            float halfWidth = track.height * .01f;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float centerWeight = Mathf.Sin(Mathf.PI * t);
                float x = center + direction * track.height * .17f * centerWeight;
                float y = track.yMin + track.height * Mathf.Lerp(.035f, .965f, t);
                var shade = new Color32(18, 105, 160, (byte)(45f + 104f * centerWeight));
                mesh.AddVert(new Vector3(x - halfWidth, y), shade, Vector2.zero);
                mesh.AddVert(new Vector3(x + halfWidth, y), shade, Vector2.zero);

                if (i == 0) continue;
                int left = start + (i - 1) * 2;
                mesh.AddTriangle(left, left + 2, left + 1);
                mesh.AddTriangle(left + 1, left + 2, left + 3);
            }
        }

        private static void AddGlint(VertexHelper mesh, Vector2 center, Vector2 radius, float degrees, byte opacity)
        {
            const int steps = 20;
            int start = mesh.currentVertCount;
            float angle = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            var white = new Color32(245, 255, 255, opacity);
            var clear = new Color32(245, 255, 255, 0);

            for (int i = 0; i <= steps; i++)
            {
                float phi = 2f * Mathf.PI * i / steps;
                float x = radius.x * Mathf.Cos(phi);
                float y = radius.y * Mathf.Sin(phi);
                var offset = new Vector2(x * cos - y * sin, x * sin + y * cos);
                mesh.AddVert(center + offset * .69f, white, Vector2.zero);
                mesh.AddVert(center + offset, clear, Vector2.zero);

                if (i == 0) continue;
                int inner = start + (i - 1) * 2;
                mesh.AddTriangle(start, inner + 2, inner);
                mesh.AddTriangle(inner, inner + 2, inner + 1);
                mesh.AddTriangle(inner + 1, inner + 2, inner + 3);
            }
        }
    }
}


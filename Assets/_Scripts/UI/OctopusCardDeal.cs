using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using static TrEnMemoryGame.UI.OctopusEffectMesh;

namespace TrEnMemoryGame.UI
{
    internal sealed class OctopusCardDeal : MaskableGraphic
    {
        private const float RiseTime = .48f;
        private const float CarryTime = .55f;
        private const float PickupTime = .048f;
        private const float ReleaseTime = .17f;
        private const float WaveInterval = .60f;
        private const float ArmStagger = .033f;
        private const float ExitTime = .34f;
        private static readonly ArmPalette Violet = new ArmPalette(new Color32(67, 21, 103, 255),
            new Color32(147, 59, 183, 255), new Color32(198, 102, 224, 255), new Color32(234, 155, 242, 255),
            new Color32(255, 188, 226, 244));
        private static Sprite dealerSprite;

        private struct Placement
        {
            public Card Card;
            public RectTransform Rect;
            public CanvasGroup Visibility;
            public Vector2 Target;
            public Vector3 Scale;
            public Quaternion Rotation;
            public float Height;
            public float StartsAt;
            public int Arm;
        }

        private Placement[] placements;
        private Vector2[] armTips;
        private Vector2[] restingTips;
        private RectTransform mascot;
        private CanvasGroup jokerVisibility;
        private float jokerAlpha;
        private bool jokerRaycasts;
        private Rect bounds;
        private float size;
        private float exitStartsAt;
        private float elapsed;
        private Vector2 bodyCenter;
        private float emerged;

        internal static OctopusCardDeal Insert(Sequence timeline, RectTransform board, IReadOnlyList<Card> cards,
            IReadOnlyList<Vector3> destinations, Transform jokerBar, float startsAt, bool repeat)
        {
            var stage = new GameObject("Octopus Card Dealer", typeof(RectTransform), typeof(CanvasRenderer), typeof(OctopusCardDeal));
            stage.layer = board.gameObject.layer;
            stage.transform.SetParent(board, false);
            var dealer = stage.GetComponent<OctopusCardDeal>();
            dealer.rectTransform.anchorMin = Vector2.zero;
            dealer.rectTransform.anchorMax = Vector2.one;
            dealer.rectTransform.pivot = board.pivot;
            dealer.rectTransform.offsetMin = dealer.rectTransform.offsetMax = Vector2.zero;
            dealer.raycastTarget = false;
            dealer.SetUp(board, cards, destinations, jokerBar);

            float duration = dealer.exitStartsAt + ExitTime;
            float pace = repeat ? .88f : 1f;
            timeline.InsertCallback(startsAt, () => GameFeedback.Play(GameFeedback.Sound.OctopusRise, volumeScale: .82f));
            timeline.Insert(startsAt, DOVirtual.Float(0f, duration, duration * pace, dealer.UpdateFrame).SetEase(Ease.Linear));
            timeline.InsertCallback(startsAt + RiseTime * pace, () => GameFeedback.Play(GameFeedback.Sound.CardDeal, volumeScale: .68f));
            int arms = dealer.armTips.Length;
            for (int batch = 0; batch < dealer.placements.Length; batch += arms)
            {
                int last = Mathf.Min(batch + arms, dealer.placements.Length) - 1;
                float settledAt = dealer.placements[last].StartsAt + CarryTime;
                timeline.InsertCallback(startsAt + settledAt * pace, () =>
                    GameFeedback.Play(GameFeedback.Sound.CardPlace, volumeScale: .71f));
            }
            return dealer;
        }

        internal static int ActiveArms(int cardCount) => cardCount >= 20 ? 8 : cardCount >= 16 ? 6 : cardCount >= 12 ? 4 : 2;

        private void SetUp(RectTransform board, IReadOnlyList<Card> cards, IReadOnlyList<Vector3> destinations,
            Transform jokerBar)
        {
            var canvas = (RectTransform)board.GetComponentInParent<Canvas>().rootCanvas.transform;
            var corners = new Vector3[4];
            canvas.GetWorldCorners(corners);
            Vector2 bottomLeft = rectTransform.InverseTransformPoint(corners[0]);
            Vector2 topRight = rectTransform.InverseTransformPoint(corners[2]);
            bounds = Rect.MinMaxRect(bottomLeft.x, bottomLeft.y, topRight.x, topRight.y);
            size = Mathf.Min(bounds.width * .345f, bounds.height * .205f);

            if (dealerSprite == null) dealerSprite = Resources.Load<Sprite>("OctopusDealer");
            var character = new GameObject("Sailor Octopus", typeof(RectTransform), typeof(Image));
            character.layer = gameObject.layer;
            character.transform.SetParent(transform, false);
            var portrait = character.GetComponent<Image>();
            portrait.sprite = dealerSprite;
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            portrait.enabled = dealerSprite != null;
            mascot = portrait.rectTransform;
            mascot.sizeDelta = Vector2.one * size;

            if (jokerBar != null && jokerBar.gameObject.activeInHierarchy)
            {
                if (!jokerBar.TryGetComponent(out jokerVisibility))
                    jokerVisibility = jokerBar.gameObject.AddComponent<CanvasGroup>();
                jokerAlpha = jokerVisibility.alpha;
                jokerRaycasts = jokerVisibility.blocksRaycasts;
            }

            int arms = ActiveArms(cards.Count);
            armTips = new Vector2[arms];
            restingTips = new Vector2[arms];
            placements = new Placement[cards.Count];
            for (int i = 0; i < cards.Count; i++)
            {
                Card card = cards[i];
                var rect = (RectTransform)card.transform;
                rect.SetParent(board, true);
                rect.SetAsLastSibling();
                card.TryGetComponent(out CanvasGroup visibility);
                placements[i] = new Placement
                {
                    Card = card,
                    Rect = rect,
                    Visibility = visibility,
                    Target = rectTransform.InverseTransformPoint(destinations[i]),
                    Scale = rect.localScale,
                    Rotation = rect.localRotation,
                    Height = rect.rect.height
                };
            }

            // Sort each batch from left to right so adjacent arms reach for adjacent slots.
            int wave = 0;
            for (int start = 0; start < placements.Length; start += arms, wave++)
            {
                int count = Mathf.Min(arms, placements.Length - start);
                Array.Sort(placements, start, count, Comparer<Placement>.Create(CompareDestinations));
                for (int i = 0; i < count; i++)
                {
                    int index = start + i;
                    placements[index].Arm = count == 1 ? arms / 2 : Mathf.RoundToInt(i * (arms - 1f) / (count - 1f));
                    placements[index].StartsAt = RiseTime + wave * WaveInterval + i * ArmStagger;
                }
            }

            exitStartsAt = placements[placements.Length - 1].StartsAt + CarryTime + .04f;
            UpdateFrame(0f);
        }

        private static int CompareDestinations(Placement a, Placement b)
        {
            int horizontal = a.Target.x.CompareTo(b.Target.x);
            return horizontal == 0 ? b.Target.y.CompareTo(a.Target.y) : horizontal;
        }

        private void UpdateFrame(float time)
        {
            elapsed = time;
            float rise = Mathf.Clamp01(time / RiseTime);
            float sink = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(exitStartsAt, exitStartsAt + ExitTime, time));
            emerged = (1f - Mathf.Pow(1f - rise, 3f)) * (1f - sink);
            if (jokerVisibility != null)
            {
                float fadeOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / .16f));
                jokerVisibility.alpha = jokerAlpha * Mathf.Clamp01(1f - fadeOut + sink);
                jokerVisibility.blocksRaycasts = jokerRaycasts && (time == 0f || sink >= 1f);
            }
            float bob = Mathf.Sin(time * 9f) * size * .015f * emerged;
            float centerY = Mathf.Lerp(bounds.yMin - size * .49f, bounds.yMin + size * .57f, emerged);
            bodyCenter = new Vector2(bounds.center.x, centerY + bob);
            mascot.localPosition = bodyCenter;
            mascot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 7f) * 4f * emerged);
            float squash = .045f * Mathf.Sin(Mathf.PI * rise) * (1f - sink);
            mascot.localScale = new Vector3(1f + squash, 1f - squash, 1f);

            for (int i = 0; i < armTips.Length; i++)
            {
                float lane = Lane(i);
                float sway = Mathf.Sin(time * 10f + i * 1.2f);
                restingTips[i] = bodyCenter + new Vector2(lane * size * .77f,
                    size * (-.26f + .075f * Mathf.Abs(lane) + sway * .055f));
                armTips[i] = restingTips[i];
            }

            foreach (Placement placement in placements)
                MoveCard(placement);

            SetVerticesDirty();
        }

        protected override void OnDestroy()
        {
            if (jokerVisibility != null)
            {
                jokerVisibility.alpha = jokerAlpha;
                jokerVisibility.blocksRaycasts = jokerRaycasts;
            }
            base.OnDestroy();
        }

        private float Lane(int arm) => Mathf.Lerp(-1f, 1f, arm / (armTips.Length - 1f));

        private void MoveCard(Placement placement)
        {
            if (placement.Card == null) return;
            float age = elapsed - placement.StartsAt;
            float lane = Lane(placement.Arm);
            Vector2 launch = bodyCenter + new Vector2(lane * size * .43f, -size * .14f);
            Vector2 rest = restingTips[placement.Arm];

            if (age < 0f)
            {
                placement.Rect.localPosition = launch;
                if (age > -PickupTime)
                    armTips[placement.Arm] = Vector2.Lerp(rest, launch - Vector2.up * placement.Height * .25f,
                        Mathf.InverseLerp(-PickupTime, 0f, age));
                return;
            }

            float t = Mathf.Clamp01(age / CarryTime);
            if (placement.Visibility != null) placement.Visibility.alpha = 1f;
            float progress = Mathf.SmoothStep(0f, 1f, t);
            float arch = Mathf.Sin(t * Mathf.PI);
            Vector2 position = Vector2.Lerp(launch, placement.Target, progress) +
                new Vector2(lane * arch * size * .26f, arch * size * .17f);
            if (t >= 1f) position = placement.Target;
            float landing = Mathf.Sin(Mathf.InverseLerp(.7f, 1f, t) * Mathf.PI);
            float scale = Mathf.Lerp(.57f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / .73f)));
            placement.Rect.localPosition = position;
            placement.Rect.localScale = Vector3.Scale(placement.Scale, new Vector3(scale * (1f + landing * .045f),
                scale * (1f - landing * .055f), 1f));
            placement.Rect.localRotation = placement.Rotation * Quaternion.Euler(0f, 0f, lane * arch * 17f);

            if (age < CarryTime + ReleaseTime)
            {
                Vector2 grip = position - Vector2.up * placement.Height * .4f * scale;
                float release = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CarryTime, CarryTime + ReleaseTime, age));
                armTips[placement.Arm] = Vector2.Lerp(grip, rest, release);
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (armTips == null || emerged <= .001f) return;

            DrawWave(mesh, .96f, 0f, new Color32(43, 165, 214, 117), new Color32(90, 226, 245, 145));
            DrawWave(mesh, .65f, 1.7f, new Color32(35, 129, 198, 100), new Color32(150, 246, 251, 168));
            for (int i = 0; i < armTips.Length; i++)
                DrawArm(mesh, i);
            DrawBubbles(mesh);
        }

        private void DrawWave(VertexHelper mesh, float height, float phase, Color32 water, Color32 edge)
        {
            const int steps = 36;
            int first = mesh.currentVertCount;
            water.a = (byte)(water.a * emerged);
            edge.a = (byte)(edge.a * emerged);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float x = Mathf.Lerp(bounds.xMin, bounds.xMax, t);
                float sweep = Mathf.Sin(t * 11f - elapsed * 9.5f + phase);
                float hill = Mathf.Sin(t * Mathf.PI);
                float y = bounds.yMin + size * emerged * height * (.15f + .095f * hill + .063f * sweep);
                Vertex(mesh, new Vector2(x, bounds.yMin - 3f), water);
                Vertex(mesh, new Vector2(x, y - size * .016f), water);
                Vertex(mesh, new Vector2(x, y), edge);
                if (i == 0) continue;
                int previous = first + 3 * (i - 1);
                JoinRows(mesh, previous, previous + 3, 3);
            }
        }

        private void DrawArm(VertexHelper mesh, int index)
        {
            float lane = Lane(index);
            float side = Mathf.Sign(lane);
            // Start inside the mascot silhouette and keep the root attached through its tilt.
            Vector2 start = rectTransform.InverseTransformPoint(
                mascot.TransformPoint(new Vector2(lane * .214f, -.237f) * size));
            Vector2 tip = armTips[index];
            Vector2 delta = tip - start;
            float reach = delta.magnitude;
            float curve = Mathf.Min(size * .48f, reach * .42f);
            float curl = Mathf.Sin(elapsed * 10f + index * .91f) * size * .038f;
            Vector2 control1 = start + new Vector2(side * (curve + curl), delta.y * .27f - size * .154f);
            Vector2 control2 = tip + new Vector2(side * curve * .40f, -delta.y * .22f - size * .07f);
            float visibleWidth = size * Mathf.Lerp(.8f, 1f, emerged);
            Arm(mesh, start, control1, control2, tip, visibleWidth * .071f, visibleWidth * .013f, Violet);
        }

        private void DrawBubbles(VertexHelper mesh)
        {
            for (int i = 0; i < 12; i++)
            {
                float progress = Mathf.Repeat(elapsed * .72f + i * .147f, 1f);
                float side = i % 2 == 0 ? -1f : 1f;
                float radius = size * (.010f + (i % 4) * .004f);
                float x = bodyCenter.x + side * size * (.56f + (i % 6) * .10f) + Mathf.Sin(progress * 7f + i) * size * .06f;
                float y = bounds.yMin + size * (.045f + progress * .74f);
                float opacity = emerged * Mathf.Sin(progress * Mathf.PI);
                var center = new Vector2(x, y);
                Disc(mesh, center, radius, new Color32(185, 252, 255, (byte)(opacity * 187f)));
                Disc(mesh, center, radius * .77f, new Color32(38, 170, 217, (byte)(opacity * 159f)));
                Disc(mesh, center + new Vector2(-radius * .33f, radius * .35f), radius * .23f,
                    new Color32(244, 255, 255, (byte)(opacity * 229f)));
            }
        }
    }
}

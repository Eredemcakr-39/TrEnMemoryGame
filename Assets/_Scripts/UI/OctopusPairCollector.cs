using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static TrEnMemoryGame.UI.OctopusEffectMesh;

namespace TrEnMemoryGame.UI
{
    internal sealed class OctopusPairCollector : MaskableGraphic
    {
        private const float AutomaticPreviewTime = .68f;
        private const float ReachTime = .19f;
        private const float CollectionTime = .58f;
        private const float BurstTime = .40f;
        private static readonly Color32 ScoreGold = new Color32(255, 225, 112, 255);
        private static readonly ArmPalette Mint = new ArmPalette(new Color32(7, 66, 79, 255),
            new Color32(22, 121, 127, 255), new Color32(66, 182, 167, 255), new Color32(155, 244, 217, 255),
            new Color32(226, 245, 184, 250));
        private static Sprite sprite;

        private sealed class Pair
        {
            public RectTransform Left, Right;
            public Vector2 LeftOrigin, RightOrigin;
            public int Points;
            public float PickupAt;
            public Action Begin, Arrive;
        }

        private readonly Queue<Pair> waiting = new Queue<Pair>();
        private readonly Vector2[] hands = new Vector2[2];
        private RectTransform portrait;
        private RectTransform scoreboard;
        private TMP_Text score;
        private TextMeshProUGUI gainLabel;
        private Vector3 scoreScale;
        private Pair collecting;
        private Tween travel, burst;
        private Vector2 body, deposit;
        private float size;
        private float age;
        private float sparkle = 1f;
        private float nextIdleUpdate;
        private bool tutorial;
        private float referenceHeight;

        internal static OctopusPairCollector Create(Transform grid, TMP_Text scoreLabel, bool competitive, bool demo)
        {
            var canvas = grid == null ? null : grid.GetComponentInParent<Canvas>();
            if (canvas == null) return null;

            if (sprite == null) sprite = Resources.Load<Sprite>("OctopusCollector");
            if (sprite == null) return null;

            var root = canvas.rootCanvas.transform;
            var obj = new GameObject("Octopus Pair Collector", typeof(RectTransform), typeof(CanvasRenderer), typeof(OctopusPairCollector));
            obj.layer = root.gameObject.layer;
            obj.transform.SetParent(root, false);
            if (scoreLabel != null && scoreLabel.transform.parent == root)
                obj.transform.SetSiblingIndex(scoreLabel.transform.GetSiblingIndex());

            var view = obj.GetComponent<OctopusPairCollector>();
            view.rectTransform.anchorMin = Vector2.zero;
            view.rectTransform.anchorMax = Vector2.one;
            view.rectTransform.offsetMin = view.rectTransform.offsetMax = Vector2.zero;
            view.raycastTarget = false;
            view.tutorial = demo;
            var scaler = canvas.rootCanvas.GetComponent<CanvasScaler>();
            view.referenceHeight = scaler != null ? scaler.referenceResolution.y : 1920f;
            view.score = competitive ? scoreLabel : null;
            if (view.score != null)
            {
                view.scoreScale = view.score.rectTransform.localScale;
                view.scoreboard = view.score.transform.parent.Find("skorboard") as RectTransform;
                view.CreateGainLabel();
            }

            var face = new GameObject("Mint Octopus", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            face.gameObject.layer = obj.layer;
            face.transform.SetParent(view.transform, false);
            face.preserveAspect = true;
            face.sprite = sprite;
            face.raycastTarget = false;
            view.portrait = face.rectTransform;
            view.LateUpdate();
            return view;
        }

        internal void Collect(Card first, Card second, int points, bool automatic, Action onBegin, Action onArrive)
        {
            RectTransform a = first.CopyMatchFace(rectTransform);
            RectTransform b = second.CopyMatchFace(rectTransform);
            if (a.localPosition.x > b.localPosition.x) (a, b) = (b, a);
            waiting.Enqueue(new Pair
            {
                Left = a, Right = b, LeftOrigin = a.localPosition, RightOrigin = b.localPosition,
                Points = points, PickupAt = Time.time + (automatic ? AutomaticPreviewTime : 0f),
                Begin = onBegin, Arrive = onArrive
            });
            if (collecting == null) TakeNext();
        }

        private void TakeNext()
        {
            if (!isActiveAndEnabled || collecting != null || waiting.Count == 0) return;
            collecting = waiting.Dequeue();
            age = 0f;
            // Pairs already queued by the Risk joker stay visible while the previous pair travels.
            float preview = Mathf.Max(0f, collecting.PickupAt - Time.time);
            var sequence = DOTween.Sequence().SetLink(gameObject);
            sequence.InsertCallback(preview, () => collecting.Begin?.Invoke());
            sequence.Insert(preview, DOVirtual.Float(0f, CollectionTime, CollectionTime, value => age = value).SetEase(Ease.Linear));
            sequence.InsertCallback(preview + ReachTime, () =>
                GameFeedback.Play(GameFeedback.Sound.OctopusPickup, volumeScale: .79f));
            travel = sequence.OnComplete(DepositPair);
        }

        private void DepositPair()
        {
            Pair pair = collecting;
            collecting = null;
            travel = null;
            RemoveCards(pair);
            StartBurst(pair.Points);
            GameFeedback.Play(GameFeedback.Sound.OctopusDeposit, volumeScale: pair.Points >= 350 ? .96f : .79f);
            pair.Arrive?.Invoke();
            TakeNext();
        }

        private void CreateGainLabel()
        {
            gainLabel = new GameObject("Collected Points", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            gainLabel.gameObject.layer = gameObject.layer;
            gainLabel.transform.SetParent(transform, false);
            gainLabel.font = score.font;
            gainLabel.fontSize = 38f;
            gainLabel.fontStyle = FontStyles.Bold;
            gainLabel.alignment = TextAlignmentOptions.Center;
            gainLabel.enableWordWrapping = false;
            gainLabel.raycastTarget = false;
            gainLabel.rectTransform.sizeDelta = new Vector2(220f, 57f);
            gainLabel.gameObject.SetActive(false);
        }

        private void StartBurst(int points)
        {
            burst?.Kill();
            sparkle = 0f;
            if (gainLabel != null && points > 0)
            {
                gainLabel.text = "+" + points;
                gainLabel.color = ScoreGold;
                gainLabel.rectTransform.localPosition = deposit + Vector2.up * 42f;
                gainLabel.gameObject.SetActive(true);
                score.rectTransform.localScale = scoreScale * 1.21f;
            }

            burst = DOVirtual.Float(0f, 1f, BurstTime, value =>
            {
                sparkle = value;
                if (gainLabel == null || points <= 0) return;
                gainLabel.rectTransform.localPosition = deposit + Vector2.up * Mathf.Lerp(42f, 116f, value);
                var labelColor = (Color)ScoreGold;
                labelColor.a = 1f - Mathf.SmoothStep(.0f, 1f, Mathf.InverseLerp(.51f, 1f, value));
                gainLabel.color = labelColor;
                score.rectTransform.localScale = scoreScale * Mathf.Lerp(1.21f, 1f, Mathf.SmoothStep(0f, 1f, value));
            }).SetEase(Ease.Linear).SetLink(gameObject).OnComplete(() =>
            {
                burst = null;
                ResetScoreEffect();
            });
        }

        private void ResetScoreEffect()
        {
            if (gainLabel != null) gainLabel.gameObject.SetActive(false);
            if (score != null) score.rectTransform.localScale = scoreScale;
            sparkle = 1f;
        }

        private void LateUpdate()
        {
            if (portrait == null) return;
            if (collecting == null && burst == null && Time.time < nextIdleUpdate) return;
            nextIdleUpdate = Time.time + 1f / 30f;

            Rect canvas = rectTransform.rect;
            size = Mathf.Min(canvas.width * (tutorial ? .146f : .211f), canvas.height * .127f);
            float floatOffset = GameFeedback.ReducedMotion ? 0f : Mathf.Sin(Time.time * 3.4f) * size * .022f;
            if (scoreboard != null)
            {
                Vector2 corner = ScoreboardPoint(1f, 1f);
                deposit = rectTransform.InverseTransformPoint(score.rectTransform.TransformPoint(score.rectTransform.rect.center));
                body = corner - new Vector2(size * .156f, size * .34f);
                body.y = Mathf.Min(body.y, canvas.yMax - size * .45f);
            }
            else
            {
                float height = Mathf.Min(canvas.height, referenceHeight);
                body = new Vector2(Mathf.Lerp(canvas.xMin, canvas.xMax, tutorial ? .87f : .50f),
                    canvas.center.y + height * (tutorial ? .319f : .421f));
                deposit = body - Vector2.up * size * .45f;
            }

            body.y += floatOffset;
            portrait.localPosition = body;
            portrait.sizeDelta = Vector2.one * size;
            portrait.localRotation = Quaternion.Euler(0f, 0f,
                GameFeedback.ReducedMotion ? 0f : Mathf.Sin(Time.time * 3.2f) * 2.5f);

            var leftRest = body + new Vector2(-.264f, -.386f) * size;
            var rightRest = body + new Vector2(.264f, -.386f) * size;
            hands[0] = leftRest;
            hands[1] = rightRest;
            if (collecting != null && age > 0f)
            {
                MoveCard(collecting.Left, collecting.LeftOrigin, leftRest, -1f, 0);
                MoveCard(collecting.Right, collecting.RightOrigin, rightRest, 1f, 1);
            }
            SetVerticesDirty();
        }

        private void MoveCard(RectTransform card, Vector2 origin, Vector2 rest, float side, int hand)
        {
            float reach = Mathf.SmoothStep(0f, 1f, age / ReachTime);
            float carry = Mathf.InverseLerp(ReachTime, CollectionTime, age);
            float progress = Mathf.SmoothStep(0f, 1f, carry);
            float bend = Mathf.Sin(Mathf.PI * carry);
            Vector2 settled = deposit + new Vector2(side * size * .105f, 0f);
            Vector2 path = Vector2.Lerp(origin, settled, progress) +
                new Vector2(side * size * .31f, size * .13f) * bend;
            float scale = Mathf.Lerp(1f, .24f, progress);
            card.localPosition = path;
            card.localScale = new Vector3(scale, scale, 1f);
            card.localRotation = Quaternion.Euler(0f, 0f, side * bend * 14f);
            hands[hand] = Vector2.Lerp(rest, path + Vector2.up * (card.rect.height * .40f * scale), reach);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (size <= 0f) return;

            if (scoreboard != null) HugScoreboard(mesh);
            if (collecting != null && age > 0f) DrawReachingArms(mesh);
            if (sparkle < 1f) DrawBurst(mesh);
        }

        private void DrawReachingArms(VertexHelper mesh)
        {
            for (int i = 0; i < hands.Length; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Vector2 start = body + new Vector2(side * .205f, -.238f) * size;
                Vector2 tip = hands[i];
                Vector2 delta = tip - start;
                float curl = Mathf.Min(size * .58f, delta.magnitude * .43f);
                var bend = start + new Vector2(side * curl, delta.y * .35f - size * .13f);
                var turn = tip + new Vector2(side * curl * .45f, -delta.y * .26f - size * .04f);
                Arm(mesh, start, bend, turn, tip, size * .095f, size * .021f, Mint);
            }
        }

        private Vector2 ScoreboardPoint(float x, float y)
        {
            Rect panel = scoreboard.rect;
            return rectTransform.InverseTransformPoint(scoreboard.TransformPoint(
                new Vector2(Mathf.LerpUnclamped(panel.xMin, panel.xMax, x), Mathf.LerpUnclamped(panel.yMin, panel.yMax, y))));
        }

        private void HugScoreboard(VertexHelper mesh)
        {
            Vector2 left = body + new Vector2(-.22f, -.224f) * size;
            Vector2 right = body + new Vector2(.205f, -.235f) * size;
            Arm(mesh, left, ScoreboardPoint(.81f, .64f), ScoreboardPoint(.73f, .48f),
                ScoreboardPoint(.67f, .64f), size * .088f, size * .032f, Mint);
            Arm(mesh, right, ScoreboardPoint(1.045f, .25f), ScoreboardPoint(.90f, -.08f),
                ScoreboardPoint(.75f, .233f), size * .104f, size * .031f, Mint);
        }

        private void DrawBurst(VertexHelper mesh)
        {
            const int count = 14;
            float spread = Mathf.Lerp(size * .12f, size * .60f, Mathf.Sin(sparkle * Mathf.PI * .5f));
            float alpha = 1f - sparkle;
            var light = new Color32(255, 232, 150, (byte)(230f * alpha));
            var water = new Color32(143, 250, 236, (byte)(213f * alpha));
            for (int i = 0; i < count; i++)
            {
                float angle = i * (2f * Mathf.PI / count);
                Vector2 radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * .62f);
                Vector2 center = deposit + radial * spread;
                float radius = size * (.021f + (i % 3) * .009f) * (1f - .55f * sparkle);
                Disc(mesh, center, radius, i % 3 == 0 ? light : water);
                Disc(mesh, center + new Vector2(-.25f, .28f) * radius, radius * .30f,
                    new Color32(255, 255, 245, (byte)(244f * alpha)));
            }
        }

        protected override void OnDisable()
        {
            travel?.Kill();
            burst?.Kill();
            travel = burst = null;
            if (collecting != null) RemoveCards(collecting);
            collecting = null;
            while (waiting.Count > 0) RemoveCards(waiting.Dequeue());
            ResetScoreEffect();
            base.OnDisable();
        }

        private void RemoveCards(Pair pair)
        {
            pair.Left.gameObject.SetActive(false);
            pair.Right.gameObject.SetActive(false);
            Destroy(pair.Left.gameObject);
            Destroy(pair.Right.gameObject);
        }
    }
}


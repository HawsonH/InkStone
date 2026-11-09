using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Carving
{
    public sealed class CarvingTraceGameplay : MonoBehaviour
    {
        sealed class StrokeState
        {
            public Vector3[] points;
            public Vector3[] samples;
            public bool[] visited;
            public readonly List<GuideChunk> guideChunks = new List<GuideChunk>();
            public bool completed;
            public float Length;
        }

        sealed class GuideChunk
        {
            public int sampleStart;
            public int sampleEnd;
            public LineRenderer guide;
            public LineRenderer toleranceGuide;
        }

        [SerializeField] Camera targetCamera;
        [SerializeField, Range(.02f, .06f)] float hitRadiusNormalized = 0.038f;
        [SerializeField, Range(.03f, .08f)] float startRadiusNormalized = 0.055f;
        [SerializeField] float completeCoverage = 0.9f;
        [SerializeField, Range(0.04f, 0.3f)] float guideSegmentLengthNormalized = 0.12f;
        [SerializeField, Range(0.1f, 1f)] float guideSegmentHideCoverage = 0.55f;
        [SerializeField] Color guideColor = new Color(1f, 0.82f, 0.22f, 0.95f);
        [SerializeField] CarvingChipEmitter chipEmitter;
        readonly List<StrokeState> _strokes = new List<StrokeState>();
        StoneInteractionSurface _surface;
        int _activeStroke = -1;
        Vector3 _lastPoint;
        bool _tracing;
        float _weightedDistanceQuality;
        float _tracedDistance;
        float _inToleranceDistance;
        Bounds _layoutBounds;

        public bool IsCompleted { get; private set; }
        public bool IsTracing => _tracing && !IsCompleted && isActiveAndEnabled;
        public float Coverage { get; private set; }
        public float Accuracy { get; private set; } = 100f;
        public event Action<float, float> ProgressChanged;
        public event Action<int> StrokeCompleted;
        public event Action<float> SegmentCompleted;
        public event Action EffectiveContact;
        public event Action ContactStopped;

        void Awake()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;
            if (chipEmitter == null)
                chipEmitter = GetComponent<CarvingChipEmitter>() ?? gameObject.AddComponent<CarvingChipEmitter>();
        }

        public void SetChipSource(Sprite sprite)
        {
            if (chipEmitter == null)
                chipEmitter = GetComponent<CarvingChipEmitter>() ?? gameObject.AddComponent<CarvingChipEmitter>();
            chipEmitter.SetSourceSprite(sprite);
        }

        public void SetStep(CarvingPathAsset path, StoneInteractionSurface surface)
        {
            _surface = surface;
            ClearPath();
            if (path == null || surface == null)
                return;
            _layoutBounds = surface.Bounds;
            var strokes = path.Strokes;
            for (var i = 0; i < strokes.Count; i++)
            {
                var source = strokes[i];
                if (source.points == null || source.points.Length < 2)
                    continue;
                var world = new Vector3[source.points.Length];
                for (var p = 0; p < source.points.Length; p++)
                    world[p] = surface.NormalizedToWorld(source.points[p], -0.05f);
                AddStroke(world, source.closed);
            }
            ResetMetrics();
        }

        // 旧入口保留：把世界坐标单线包装成一个步骤。
        public void SetPath(Vector3[] worldPoints)
        {
            ClearPath();
            if (worldPoints != null && worldPoints.Length >= 2)
                AddStroke(worldPoints, false);
            ResetMetrics();
        }

        public void ClearPath()
        {
            for (var i = 0; i < _strokes.Count; i++)
            {
                var chunks = _strokes[i].guideChunks;
                for (var chunkIndex = 0; chunkIndex < chunks.Count; chunkIndex++)
                {
                    if (chunks[chunkIndex].guide != null)
                        Destroy(chunks[chunkIndex].guide.gameObject);
                    if (chunks[chunkIndex].toleranceGuide != null)
                        Destroy(chunks[chunkIndex].toleranceGuide.gameObject);
                }
            }
            _strokes.Clear();
            ResetMetrics();
        }

        void Update()
        {
            RefreshLayout();
            if (Time.timeScale <= 0f)
            {
                EndTrace();
                return;
            }
            if (IsCompleted || _strokes.Count == 0)
                return;
            var pointer = Pointer.current;
            if (pointer == null || !TryGetWorldPoint(pointer, out var point))
            {
                EndTrace();
                return;
            }
            if (pointer.press.wasPressedThisFrame)
                BeginTrace(point);
            if (_tracing && pointer.press.isPressed)
                TraceSegment(point);
            if (_tracing && pointer.press.wasReleasedThisFrame)
                EndTrace();
        }

        void RefreshLayout()
        {
            if (_surface == null || _strokes.Count == 0) return;
            var bounds = _surface.Bounds;
            if (bounds == _layoutBounds || _layoutBounds.size.x <= .001f || _layoutBounds.size.y <= .001f) return;
            EndTrace();
            Vector3 Map(Vector3 point) => new Vector3(
                bounds.min.x + (point.x - _layoutBounds.min.x) / _layoutBounds.size.x * bounds.size.x,
                bounds.min.y + (point.y - _layoutBounds.min.y) / _layoutBounds.size.y * bounds.size.y,
                point.z);
            var ratio = bounds.size.x / _layoutBounds.size.x;
            foreach (var stroke in _strokes)
            {
                for (var index = 0; index < stroke.points.Length; index++) stroke.points[index] = Map(stroke.points[index]);
                for (var index = 0; index < stroke.samples.Length; index++) stroke.samples[index] = Map(stroke.samples[index]);
                stroke.Length *= ratio;
                foreach (var chunk in stroke.guideChunks)
                foreach (var guide in new[] { chunk.guide, chunk.toleranceGuide })
                {
                    if (guide == null) continue;
                    var points = new Vector3[guide.positionCount];
                    guide.GetPositions(points);
                    for (var index = 0; index < points.Length; index++) points[index] = Map(points[index]);
                    guide.SetPositions(points);
                    guide.widthMultiplier *= ratio;
                }
            }
            _lastPoint = Map(_lastPoint);
            _weightedDistanceQuality *= ratio;
            _tracedDistance *= ratio;
            _inToleranceDistance *= ratio;
            _layoutBounds = bounds;
        }

        void BeginTrace(Vector3 point)
        {
            _activeStroke = FindNearestStroke(point, StartRadiusWorld());
            _tracing = _activeStroke >= 0;
            _lastPoint = point;
        }

        void TraceSegment(Vector3 point)
        {
            if (_activeStroke < 0 || _activeStroke >= _strokes.Count)
                return;
            var radius = HitRadiusWorld();
            var distance = Vector2.Distance(_lastPoint, point);
            var steps = Mathf.Max(1, Mathf.CeilToInt(distance / Mathf.Max(radius * 0.5f, 0.01f)));
            for (var i = 1; i <= steps; i++)
            {
                var start = Vector3.Lerp(_lastPoint, point, (i - 1) / (float)steps);
                var end = Vector3.Lerp(_lastPoint, point, i / (float)steps);
                if (SamplePointerSegment(_activeStroke, start, end))
                    break;
            }
            _lastPoint = point;
            RefreshMetrics();
        }

        void EndTrace()
        {
            _tracing = false;
            _activeStroke = -1;
            ContactStopped?.Invoke();
        }

        void OnDisable() => EndTrace();

        bool SamplePointerSegment(int strokeIndex, Vector3 start, Vector3 end)
        {
            var state = _strokes[strokeIndex];
            if (state.completed)
                return true;

            var radius = HitRadiusWorld();
            var nearest = DistancePointToPolyline(end, state.points);
            var newlyVisited = 0;
            var chipPositionSum = Vector3.zero;
            for (var i = 0; i < state.samples.Length; i++)
            {
                if (state.visited[i] || DistancePointToSegment(state.samples[i], start, end) > radius)
                    continue;
                state.visited[i] = true;
                newlyVisited++;
                chipPositionSum += state.samples[i];
            }

            if (newlyVisited > 0)
            {
                EffectiveContact?.Invoke();
                RefreshGuideChunks(state);
                chipEmitter?.EmitSuccessfulCarve(
                    chipPositionSum / newlyVisited,
                    ((Vector2)(end - start)).normalized,
                    newlyVisited);
            }
            else ContactStopped?.Invoke();
            RecordTraceQuality(nearest, radius, start, end);
            if (CoverageFor(state) < completeCoverage)
                return false;
            state.completed = true;
            SetGuideChunksVisible(state, false);
            StrokeCompleted?.Invoke(strokeIndex);
            _tracing = false;
            _activeStroke = -1;
            if (AllStrokesCompleted())
            {
                IsCompleted = true;
                RefreshMetrics();
                SegmentCompleted?.Invoke(Accuracy);
            }
            return true;
        }

        int FindNearestStroke(Vector3 point, float radius)
        {
            var selected = -1;
            var best = radius;
            for (var i = 0; i < _strokes.Count; i++)
            {
                var state = _strokes[i];
                if (state.completed)
                    continue;
                var distance = DistancePointToPolyline(point, state.points);
                if (distance > best)
                    continue;
                best = distance;
                selected = i;
            }
            return selected;
        }

        void AddStroke(Vector3[] points, bool closed)
        {
            var expanded = ExpandClosed(points, closed);
            var samples = BuildSamples(expanded, SampleSpacingWorld());
            if (samples.Length < 2)
                return;
            var state = new StrokeState
            {
                points = expanded,
                samples = samples,
                visited = new bool[samples.Length],
                Length = PathLength(expanded)
            };
            CreateGuideChunks(_strokes.Count, state);
            _strokes.Add(state);
        }

        void CreateGuideChunks(int strokeIndex, StrokeState state)
        {
            var surfaceSize = _surface != null
                ? Mathf.Min(_surface.Bounds.size.x, _surface.Bounds.size.y)
                : 2.2f;
            var segmentLength = Mathf.Max(SampleSpacingWorld() * 2f, surfaceSize * guideSegmentLengthNormalized);
            var samplesPerChunk = Mathf.Max(2, Mathf.CeilToInt(segmentLength / SampleSpacingWorld()));
            var chunkIndex = 0;
            for (var start = 0; start < state.samples.Length - 1; start += samplesPerChunk)
            {
                var end = Mathf.Min(state.samples.Length - 1, start + samplesPerChunk);
                var chunkPoints = new Vector3[end - start + 1];
                Array.Copy(state.samples, start, chunkPoints, 0, chunkPoints.Length);
                state.guideChunks.Add(new GuideChunk
                {
                    sampleStart = start,
                    sampleEnd = end,
                    guide = CreateGuide(
                        strokeIndex * 100 + chunkIndex,
                        chunkPoints,
                        Mathf.Clamp(surfaceSize * .008f, .025f, .055f),
                        guideColor,
                        21),
                    toleranceGuide = CreateGuide(
                        strokeIndex * 100 + chunkIndex,
                        chunkPoints,
                        HitRadiusWorld() * 2f,
                        new Color(guideColor.r, guideColor.g, guideColor.b, 0.2f),
                        20,
                        "Tolerance")
                });
                chunkIndex++;
            }
        }

        void RefreshGuideChunks(StrokeState state)
        {
            for (var i = 0; i < state.guideChunks.Count; i++)
            {
                var chunk = state.guideChunks[i];
                var visited = 0;
                var count = Mathf.Max(1, chunk.sampleEnd - chunk.sampleStart + 1);
                for (var sample = chunk.sampleStart; sample <= chunk.sampleEnd; sample++)
                {
                    if (state.visited[sample])
                        visited++;
                }
                var visible = visited / (float)count < guideSegmentHideCoverage;
                if (chunk.guide != null)
                    chunk.guide.enabled = visible;
                if (chunk.toleranceGuide != null)
                    chunk.toleranceGuide.enabled = visible;
            }
        }

        static void SetGuideChunksVisible(StrokeState state, bool visible)
        {
            for (var i = 0; i < state.guideChunks.Count; i++)
            {
                if (state.guideChunks[i].guide != null)
                    state.guideChunks[i].guide.enabled = visible;
                if (state.guideChunks[i].toleranceGuide != null)
                    state.guideChunks[i].toleranceGuide.enabled = visible;
            }
        }

        LineRenderer CreateGuide(int index, Vector3[] points, float width, Color color, int sortingOrder, string suffix = "Guide")
        {
            var go = new GameObject(suffix + "Stroke_" + index, typeof(LineRenderer));
            go.transform.SetParent(transform, false);
            var guide = go.GetComponent<LineRenderer>();
            guide.useWorldSpace = true;
            guide.positionCount = points.Length;
            guide.startWidth = width;
            guide.endWidth = width;
            guide.startColor = color;
            guide.endColor = color;
            guide.sortingOrder = sortingOrder;
            guide.numCapVertices = 8;
            guide.numCornerVertices = 8;
            guide.alignment = LineAlignment.View;
            guide.textureMode = LineTextureMode.Stretch;
            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
                guide.material = new Material(shader);
            guide.SetPositions(points);
            return guide;
        }

        void RefreshMetrics()
        {
            var weightedCoverage = 0f;
            var totalLength = 0f;
            for (var i = 0; i < _strokes.Count; i++)
            {
                var state = _strokes[i];
                var length = Mathf.Max(state.Length, 0.001f);
                totalLength += length;
                weightedCoverage += CoverageFor(state) * length;
            }
            Coverage = totalLength <= 0f ? 0f : weightedCoverage / totalLength;
            Accuracy = CarvingTraceScore.Calculate(_weightedDistanceQuality, _tracedDistance, _inToleranceDistance);
            ProgressChanged?.Invoke(Coverage, Accuracy);
        }

        void ResetMetrics()
        {
            IsCompleted = false;
            _tracing = false;
            _activeStroke = -1;
            _weightedDistanceQuality = 0f;
            _tracedDistance = 0f;
            _inToleranceDistance = 0f;
            Coverage = 0f;
            Accuracy = 100f;
            ProgressChanged?.Invoke(Coverage, Accuracy);
        }

        bool AllStrokesCompleted()
        {
            for (var i = 0; i < _strokes.Count; i++)
            {
                if (!_strokes[i].completed)
                    return false;
            }
            return true;
        }

        static float CoverageFor(StrokeState state)
        {
            var hit = 0;
            for (var i = 0; i < state.visited.Length; i++)
            {
                if (state.visited[i])
                    hit++;
            }
            return state.visited.Length == 0 ? 0f : hit / (float)state.visited.Length;
        }

        void RecordTraceQuality(float nearestDistance, float radius, Vector3 start, Vector3 end)
        {
            var travelledDistance = Vector2.Distance(start, end);
            if (travelledDistance <= 0.0001f)
                return;

            _tracedDistance += travelledDistance;
            var proximity = 1f - Mathf.Clamp01(nearestDistance / Mathf.Max(radius * 2f, 0.001f));
            _weightedDistanceQuality += proximity * travelledDistance;
            if (nearestDistance <= radius)
                _inToleranceDistance += travelledDistance;
        }

        static Vector3[] BuildSamples(Vector3[] points, float spacing)
        {
            var output = new List<Vector3>();
            for (var i = 1; i < points.Length; i++)
            {
                var start = points[i - 1];
                var end = points[i];
                var steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(start, end) / Mathf.Max(spacing, 0.005f)));
                for (var step = 0; step < steps; step++)
                    output.Add(Vector3.Lerp(start, end, step / (float)steps));
            }
            output.Add(points[points.Length - 1]);
            return output.ToArray();
        }

        static Vector3[] ExpandClosed(Vector3[] points, bool closed)
        {
            if (!closed || points.Length < 3 || points[0] == points[points.Length - 1])
                return points;
            var expanded = new Vector3[points.Length + 1];
            Array.Copy(points, expanded, points.Length);
            expanded[expanded.Length - 1] = points[0];
            return expanded;
        }

        static float PathLength(Vector3[] points)
        {
            var length = 0f;
            for (var i = 1; i < points.Length; i++)
                length += Vector3.Distance(points[i - 1], points[i]);
            return length;
        }

        static float DistancePointToPolyline(Vector3 point, Vector3[] polyline)
        {
            if (polyline == null || polyline.Length == 0)
                return float.MaxValue;
            if (polyline.Length == 1)
                return Vector2.Distance(point, polyline[0]);

            var nearest = float.MaxValue;
            for (var i = 1; i < polyline.Length; i++)
                nearest = Mathf.Min(nearest, DistancePointToSegment(point, polyline[i - 1], polyline[i]));
            return nearest;
        }

        static float DistancePointToSegment(Vector3 point, Vector3 start, Vector3 end)
        {
            var segment = (Vector2)(end - start);
            var lengthSq = segment.sqrMagnitude;
            if (lengthSq <= 0.000001f)
                return Vector2.Distance(point, start);
            var t = Mathf.Clamp01(Vector2.Dot((Vector2)(point - start), segment) / lengthSq);
            return Vector2.Distance(point, start + (Vector3)(segment * t));
        }

        float HitRadiusWorld()
        {
            var size = _surface != null ? Mathf.Min(_surface.Bounds.size.x, _surface.Bounds.size.y) : 2.2f;
            return Mathf.Clamp(size * hitRadiusNormalized, 0.04f, size * .045f);
        }

        float StartRadiusWorld()
        {
            var size = _surface != null ? Mathf.Min(_surface.Bounds.size.x, _surface.Bounds.size.y) : 2.2f;
            return Mathf.Max(HitRadiusWorld(), size * startRadiusNormalized);
        }

        float SampleSpacingWorld() => Mathf.Max(0.01f, HitRadiusWorld() * 0.5f);

        bool TryGetWorldPoint(Pointer pointer, out Vector3 worldPoint)
        {
            worldPoint = default;
            var camera = targetCamera != null ? targetCamera : Camera.main;
            if (camera == null)
                return false;
            var screen = pointer.position.ReadValue();
            worldPoint = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -camera.transform.position.z));
            worldPoint.z = -0.05f;
            return true;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
    /// <summary>
    /// 2D URP 原生光点环绕效果。
    /// </summary>
    public sealed class QualitySparkleRing : MonoBehaviour
    {
        [SerializeField] int sparkleCount = 16;
        [SerializeField] float sparkleWorldSize = 0.28f;
        [SerializeField] float driftSpeed = 0.55f;
        [SerializeField] float pulseSpeed = 2.4f;
        [SerializeField] int sortingOrder = 4;

        readonly List<SpriteRenderer> _sparkles = new();
        readonly List<float> _angles = new();
        readonly List<float> _radii = new();
        readonly List<float> _phases = new();
        float _baseRadius = 0.5f;
        Color _color = Color.white;
        bool _playing;
        static Sprite _sharedDot;

        public void Play(Color color, float ringRadius, int order = 4)
        {
            _color = color;
            _baseRadius = Mathf.Max(0.1f, ringRadius);
            sortingOrder = order;
            _playing = true;
            ResetSparkles();
            EnsureSparkles();
            ApplyFrame(0f);
            gameObject.SetActive(true);
        }

        public void Play(Color color, float ringRadius, int count, int order = 4)
        {
            sparkleCount = Mathf.Max(1, count);
            Play(color, ringRadius, order);
        }

        public void Stop()
        {
            _playing = false;
            for (var i = 0; i < _sparkles.Count; i++)
                _sparkles[i].enabled = false;

            gameObject.SetActive(false);
        }

        void Update()
        {
            if (!_playing)
                return;

            ApplyFrame(Time.time);
        }

        void ApplyFrame(float time)
        {
            for (var i = 0; i < _sparkles.Count; i++)
            {
                var angle = _angles[i] + time * driftSpeed * Mathf.Sign(Mathf.Sin(_phases[i]));
                var radius = _radii[i] + Mathf.Sin(time * pulseSpeed + _phases[i]) * _baseRadius * 0.06f;
                var sparkle = _sparkles[i];
                sparkle.transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;

                var alpha = 0.45f + 0.5f * (0.5f + 0.5f * Mathf.Sin(time * pulseSpeed * 1.3f + _phases[i]));
                sparkle.color = new Color(_color.r, _color.g, _color.b, alpha * _color.a);
                sparkle.sortingOrder = sortingOrder;
                sparkle.enabled = true;
            }
        }

        void EnsureSparkles()
        {
            var dot = GetDotSprite();
            var spriteScale = sparkleWorldSize / Mathf.Max(dot.bounds.size.x, 0.001f);

            while (_sparkles.Count < sparkleCount)
            {
                var child = new GameObject($"Sparkle_{_sparkles.Count}");
                child.transform.SetParent(transform, false);
                var renderer = child.AddComponent<SpriteRenderer>();
                renderer.sprite = dot;
                renderer.sortingOrder = sortingOrder;
                _sparkles.Add(renderer);
                _angles.Add(Random.Range(0f, Mathf.PI * 2f));
                _radii.Add(_baseRadius * Random.Range(0.85f, 1.15f));
                _phases.Add(Random.Range(0f, Mathf.PI * 2f));
            }

            for (var i = 0; i < sparkleCount; i++)
            {
                _sparkles[i].transform.localScale = Vector3.one * spriteScale;
                _sparkles[i].sortingOrder = sortingOrder;
                _radii[i] = _baseRadius * Random.Range(0.85f, 1.15f);
            }
        }

        void ResetSparkles()
        {
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }

            _sparkles.Clear();
            _angles.Clear();
            _radii.Clear();
            _phases.Clear();
        }

        static Sprite GetDotSprite()
        {
            if (_sharedDot != null)
                return _sharedDot;

            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            var center = (size - 1) * 0.5f;
            var maxRadius = size * 0.45f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    var alpha = Mathf.Clamp01(1f - dist / maxRadius);
                    alpha *= alpha;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            _sharedDot = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _sharedDot;
        }
    }
}

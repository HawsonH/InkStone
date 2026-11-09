using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
    /// <summary>
    /// 用 LineRenderer 绘制圆环边框（占位素材）。
    /// </summary>
    [ExecuteAlways]
    public sealed class HandmakeWireRing : MonoBehaviour
    {
        [SerializeField] int segments = 64;
        [SerializeField] float lineWidth = 0.05f;
        [SerializeField] int sortingOrder = 20;

        LineRenderer _line;
        float _radius;
        Color _color;

        public float Radius => _radius;

        public void Configure(float radius, Color color, float width, int order)
        {
            _radius = radius;
            _color = color;
            lineWidth = width;
            sortingOrder = order;
            EnsureLine();
            ApplyVisual();
            Rebuild();
        }

        public void SetRadius(float radius)
        {
            _radius = radius;
            Rebuild();
        }

        public void SetColor(Color color)
        {
            _color = color;
            if (_line != null)
            {
                _line.startColor = color;
                _line.endColor = color;
            }
        }

        void EnsureLine()
        {
            if (_line != null)
                return;

            _line = gameObject.GetComponent<LineRenderer>();
            if (_line == null)
                _line = gameObject.AddComponent<LineRenderer>();

            _line.useWorldSpace = false;
            _line.loop = true;
            if (_line.sharedMaterial == null)
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader != null)
                    _line.material = new Material(shader);
            }
        }

        void ApplyVisual()
        {
            if (_line == null)
                return;

            _line.startWidth = lineWidth;
            _line.endWidth = lineWidth;
            _line.startColor = _color;
            _line.endColor = _color;
            _line.sortingOrder = sortingOrder;
        }

        void Rebuild()
        {
            EnsureLine();
            ApplyVisual();
            if (_line == null || segments < 3)
                return;

            _line.positionCount = segments;
            for (var i = 0; i < segments; i++)
            {
                var angle = (float)i / segments * Mathf.PI * 2f;
                _line.SetPosition(i, new Vector3(Mathf.Cos(angle) * _radius, Mathf.Sin(angle) * _radius, 0f));
            }
        }

        void OnEnable()
        {
            EnsureLine();
            Rebuild();
        }
    }
}

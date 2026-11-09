using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
    /// <summary>
    /// 用 LineRenderer 绘制矩形边框（计分条、按钮等占位）。
    /// </summary>
    [ExecuteAlways]
    public sealed class HandmakeWireRect : MonoBehaviour
    {
        [SerializeField] float lineWidth = 0.04f;
        [SerializeField] int sortingOrder = 18;

        LineRenderer _line;
        float _width;
        float _height;
        Color _color;

        public void Configure(float width, float height, Color color, float widthScale, int order)
        {
            _width = width;
            _height = height;
            _color = color;
            lineWidth = widthScale;
            sortingOrder = order;
            EnsureLine();
            ApplyVisual();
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
            if (_line == null)
                return;

            var halfW = _width * 0.5f;
            var halfH = _height * 0.5f;
            _line.positionCount = 5;
            _line.SetPosition(0, new Vector3(-halfW, -halfH, 0f));
            _line.SetPosition(1, new Vector3(-halfW, halfH, 0f));
            _line.SetPosition(2, new Vector3(halfW, halfH, 0f));
            _line.SetPosition(3, new Vector3(halfW, -halfH, 0f));
            _line.SetPosition(4, new Vector3(-halfW, -halfH, 0f));
        }

        void OnEnable()
        {
            EnsureLine();
            Rebuild();
        }
    }
}

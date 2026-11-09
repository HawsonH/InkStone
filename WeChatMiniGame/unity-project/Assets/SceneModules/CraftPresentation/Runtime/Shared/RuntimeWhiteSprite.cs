using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
    /// <summary>
    /// 运行时 1x1 白图，用于纯色填充占位。
    /// </summary>
    public static class RuntimeWhiteSprite
    {
        static Sprite _sprite;

        public static Sprite Get()
        {
            if (_sprite != null)
                return _sprite;

            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            _sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
            return _sprite;
        }
    }
}

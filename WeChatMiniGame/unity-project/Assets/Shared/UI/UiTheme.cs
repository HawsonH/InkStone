using System;
using UnityEngine;

namespace InkStone.Shared.UI
{
    [CreateAssetMenu(menuName = "InkStone/UI/Theme")]
    public sealed class UiTheme : ScriptableObject
    {
        [SerializeField] private Font bodyFont;
        [SerializeField] private Sprite paper;
        [SerializeField] private Color ink = new(.10f, .14f, .15f, 1f);
        [SerializeField] private Color mutedInk = new(.30f, .36f, .38f, 1f);
        [SerializeField] private Color accent = new(.65f, .22f, .20f, 1f);
        [SerializeField] private Color selection = new(.32f, .48f, .47f, 1f);
        public Font Font => bodyFont;
        public Sprite Paper => paper;
        public Color Ink => ink;
        public Color MutedInk => mutedInk;
        public Color Accent => accent;
        public Color Selection => selection;
        public const float MaximumContentWidth = 1080f;
        public const float PagePadding = 48f;
        public const float MinimumTouchSize = 144f;
        private static UiTheme cached;
        private static Sprite solidSprite;
        public static Sprite SolidSprite => solidSprite != null ? solidSprite : solidSprite = Sprite.Create(
            Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), new Vector2(.5f, .5f), 100f);
        public static UiTheme Current => cached != null ? cached : cached = Resources.Load<UiTheme>("UI/UiTheme");
        public static Font SharedFont => Current != null && Current.Font != null ? Current.Font
            : throw new InvalidOperationException("Shared UI theme is missing SourceHanSansSC-Regular.");
    }

    public enum UiTextRole { Title, Emphasis, Body, Caption }
    public enum UiSurfaceRole { Paper, Primary, Secondary, Selection, Track, Fill }
}

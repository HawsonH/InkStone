using System;
using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
    [Serializable]
    public struct DuanStoneEntry
    {
        public string id;
        public DuanStoneKind kind;
        public DuanStoneForm form;
        public string displayName;
        [TextArea(1, 2)] public string description;
        [Tooltip("鉴别完成后显示的原石图。")]
        public Sprite sprite;
        [Tooltip("鉴别前的暗壳轮廓图；为空时复用原石图的轮廓。")]
        public Sprite coatedSprite;
        [Tooltip("设计与雕刻内容应落入的归一化安全区域。")]
        public Rect designSafeArea;
        public string[] preferredTemplateIds;
        [Min(0f)] public float weight;

        public Sprite RevealedSprite => sprite;
        public Sprite CoatedSprite => coatedSprite != null ? coatedSprite : sprite;
    }
}

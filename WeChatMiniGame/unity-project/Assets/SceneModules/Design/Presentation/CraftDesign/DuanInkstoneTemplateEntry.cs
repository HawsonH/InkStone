using System;
using UnityEngine;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Design
{
    [Serializable]
    public struct DuanInkstoneTemplateEntry
    {
        [Tooltip("内容目录中的稳定设计 ID；为空时只为兼容旧模板使用 templateId 推断。")]
        public string designId;
        public string templateId;
        public string displayName;
        public Sprite thumbnail;
        public Sprite overlayPattern;
    }
}

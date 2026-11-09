using System;
using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
    public enum HandmakeWorkbenchStage
    {
        Carving,
        Polishing,
        Waxing
    }

    [Serializable]
    public struct DuanCraftCarvingStep
    {
        [Tooltip("此步骤开始时展示的砚面图。每张步骤图必须与下方走线文件成对配置。")]
        public Sprite stepSprite;
        [Tooltip("一个步骤可以包含多条、任意顺序完成的走线。")]
        public CarvingPathAsset path;
    }

    [Serializable]
    public struct DuanCraftProcessDefinition
    {
        public DuanStoneKind stoneKind;
        public DuanStoneForm stoneForm;
        public string templateId;
        public DuanCraftCarvingStep[] carvingSteps;
        public Sprite[] carvingFrames;
        public Sprite[] polishingFrames;
        public Sprite[] waxingFrames;
        [Tooltip("结算展示专用；为空时使用上蜡最后一帧。")]
        public Sprite finishedSprite;

        public Sprite[] FramesFor(HandmakeWorkbenchStage stage)
        {
            switch (stage)
            {
                case HandmakeWorkbenchStage.Carving: return carvingFrames;
                case HandmakeWorkbenchStage.Polishing: return polishingFrames;
                default: return waxingFrames;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
    [CreateAssetMenu(fileName = "DuanCraftProcessTable", menuName = "InkStone/Craft/Duan Craft Process Table")]
    public sealed class DuanCraftProcessTable : ScriptableObject
    {
        [SerializeField] DuanCraftProcessDefinition[] definitions = Array.Empty<DuanCraftProcessDefinition>();
        readonly HashSet<string> _reportedMissingFrames = new HashSet<string>();

        public IReadOnlyList<DuanCraftProcessDefinition> Definitions => definitions;

        public void ReplaceDefinitions(DuanCraftProcessDefinition[] value) => definitions = value ?? Array.Empty<DuanCraftProcessDefinition>();

        public bool TryGet(DuanStoneKind kind, string templateId, out DuanCraftProcessDefinition definition)
            => TryGet(kind, DuanStoneForm.FlatRound, templateId, out definition);

        public bool TryGet(DuanStoneKind kind, DuanStoneForm form, string templateId, out DuanCraftProcessDefinition definition)
        {
            foreach (var candidate in definitions)
            {
                if (candidate.stoneKind == kind && candidate.stoneForm == form && candidate.templateId == templateId)
                {
                    definition = candidate;
                    return true;
                }
            }
            foreach (var candidate in definitions)
            {
                if (candidate.stoneKind == kind && candidate.stoneForm == form && string.IsNullOrEmpty(candidate.templateId))
                {
                    definition = candidate;
                    return true;
                }
            }
            definition = default;
            // v1 process assets were authored for the flat form. Non-flat forms retain the
            // same operation paths until their dedicated process sprites are imported.
            if (form != DuanStoneForm.FlatRound) return TryGet(kind, DuanStoneForm.FlatRound, templateId, out definition);
            return false;
        }

        public bool TryGetCarvingStep(DuanCraftProcessDefinition definition, int stepIndex, out DuanCraftCarvingStep step, out string error)
        {
            step = default;
            if (definition.carvingSteps == null || stepIndex < 0 || stepIndex >= definition.carvingSteps.Length)
            {
                error = "步骤索引不存在：" + definition.templateId + " / step " + stepIndex;
                return false;
            }
            step = definition.carvingSteps[stepIndex];
            if (step.path == null || !step.path.HasUsableStrokes())
            {
                error = "走线文件缺失或为空：" + definition.templateId + " / step " + stepIndex;
                return false;
            }
            error = null;
            return true;
        }

        public Sprite ResolveFrame(DuanCraftProcessDefinition definition, HandmakeWorkbenchStage stage, float progress, Sprite fallback)
        {
            var frames = definition.FramesFor(stage);
            if (frames == null || frames.Length == 0)
                return ReportAndReturn(definition, stage, fallback);
            var index = Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(progress) * (frames.Length - 1) + 0.0001f), 0, frames.Length - 1);
            for (var i = index; i >= 0; i--)
                if (frames[i] != null) return frames[i];
            for (var i = index + 1; i < frames.Length; i++)
                if (frames[i] != null) return frames[i];
            return ReportAndReturn(definition, stage, fallback);
        }

        public Sprite ResolveFinalSprite(DuanStoneKind kind, string templateId, Sprite fallback)
        {
            return ResolveFinalSprite(kind, DuanStoneForm.FlatRound, templateId, fallback);
        }

        public Sprite ResolveFinalSprite(DuanStoneKind kind, DuanStoneForm form, string templateId, Sprite fallback)
        {
            if (!TryGet(kind, form, templateId, out var definition)) return fallback;
            return definition.finishedSprite != null ? definition.finishedSprite : ResolveFrame(definition, HandmakeWorkbenchStage.Waxing, 1f, fallback);
        }

        Sprite ReportAndReturn(DuanCraftProcessDefinition definition, HandmakeWorkbenchStage stage, Sprite fallback)
        {
            var key = definition.stoneKind + "/" + definition.templateId + "/" + stage;
            if (_reportedMissingFrames.Add(key)) Debug.LogWarning("DuanCraftProcessTable: missing frames for " + key + "; using fallback sprite.", this);
            return fallback;
        }
    }
}

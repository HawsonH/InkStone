using System;
using System.Collections.Generic;
using UnityEngine;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Design
{
    [CreateAssetMenu(fileName = "DuanInkstoneTemplateTable", menuName = "InkStone/Design/Duan Inkstone Template Table")]
    public sealed class DuanInkstoneTemplateTable : ScriptableObject
    {
        [SerializeField] DuanInkstoneTemplateEntry[] templates;

        public int Count => templates != null ? templates.Length : 0;
        public IReadOnlyList<DuanInkstoneTemplateEntry> Templates => templates ?? Array.Empty<DuanInkstoneTemplateEntry>();

        /// <summary>供编辑器工具和测试配置整体替换模板列表。</summary>
        public void SetTemplates(IReadOnlyList<DuanInkstoneTemplateEntry> entries)
        {
            if (entries == null || entries.Count == 0)
            {
                templates = Array.Empty<DuanInkstoneTemplateEntry>();
                return;
            }

            templates = new DuanInkstoneTemplateEntry[entries.Count];
            for (var i = 0; i < entries.Count; i++)
                templates[i] = entries[i];
        }

        public bool TryGet(int index, out DuanInkstoneTemplateEntry entry)
        {
            entry = default;
            if (templates == null || index < 0 || index >= templates.Length)
                return false;

            entry = templates[index];
            return !string.IsNullOrEmpty(entry.templateId);
        }

        public int IndexOf(string templateId)
        {
            if (templates == null || string.IsNullOrEmpty(templateId))
                return -1;

            for (var i = 0; i < templates.Length; i++)
            {
                if (templates[i].templateId == templateId)
                    return i;
            }

            return -1;
        }
    }
}

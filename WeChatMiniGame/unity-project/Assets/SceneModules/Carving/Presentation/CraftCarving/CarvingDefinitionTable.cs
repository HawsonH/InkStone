using System;
using UnityEngine;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Carving
{
    [Serializable]
    public struct CarvingDefinitionStep
    {
        public Vector2[] waypoints;
        public Sprite carvedSprite;
    }

    [Serializable]
    public struct CarvingTemplateDefinition
    {
        public string templateId;
        public CarvingDefinitionStep[] steps;
        public Sprite completedSprite;
    }

    [CreateAssetMenu(fileName = "CarvingDefinitionTable", menuName = "InkStone/Carving/Definition Table")]
    public sealed class CarvingDefinitionTable : ScriptableObject
    {
        [SerializeField] CarvingTemplateDefinition[] templates;

        public bool TryGet(string templateId, out CarvingTemplateDefinition progress)
        {
            progress = default;
            if (templates == null)
                return false;

            if (!string.IsNullOrEmpty(templateId))
            {
                for (var i = 0; i < templates.Length; i++)
                {
                    if (templates[i].templateId != templateId)
                        continue;

                    progress = templates[i];
                    return progress.steps != null && progress.steps.Length > 0;
                }
            }

            if (templates.Length == 0)
                return false;

            progress = templates[0];
            return progress.steps != null && progress.steps.Length > 0;
        }
    }
}

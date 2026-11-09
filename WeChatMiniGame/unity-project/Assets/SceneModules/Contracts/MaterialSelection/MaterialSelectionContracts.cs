using System;
using System.Collections.Generic;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;

namespace InkStone.SceneModules.MaterialSelection.Contracts
{
    public static class MaterialSelectionSceneId
    {
        public static readonly SceneId Value = new SceneId("module.material-selection");
    }

    public sealed class MaterialSelectionItemSnapshot
    {
        public MaterialSelectionItemSnapshot(string stoneId, string rawStoneContentId, string displayName, string gradeDisplayName, int baseScore)
        {
            StoneId = ContractGuards.RequireText(stoneId, nameof(stoneId));
            RawStoneContentId = ContractGuards.RequireText(rawStoneContentId, nameof(rawStoneContentId));
            DisplayName = ContractGuards.RequireText(displayName, nameof(displayName));
            GradeDisplayName = ContractGuards.RequireText(gradeDisplayName, nameof(gradeDisplayName));
            ContractGuards.EnsureNonNegative(baseScore, nameof(baseScore));
            BaseScore = baseScore;
        }

        public string StoneId { get; }
        public string RawStoneContentId { get; }
        public string DisplayName { get; }
        public string GradeDisplayName { get; }
        public int BaseScore { get; }
    }

    public sealed class MaterialSelectionRequest : SceneRequest
    {
        public MaterialSelectionRequest(IEnumerable<MaterialSelectionItemSnapshot> items, string focusStoneId = null)
        {
            Items = ContractGuards.CopyNotNull(items, nameof(items));
            FocusStoneId = string.IsNullOrWhiteSpace(focusStoneId) ? null : focusStoneId.Trim();
        }

        public IReadOnlyList<MaterialSelectionItemSnapshot> Items { get; }
        public string FocusStoneId { get; }
    }

    public enum MaterialSelectionOutcome { Selected, Cancelled, OpenInProgressWarehouse }

    public sealed class MaterialSelectionResult : SceneResult
    {
        private MaterialSelectionResult(MaterialSelectionOutcome outcome, string stoneId)
        {
            Outcome = outcome;
            StoneId = stoneId;
        }
        public MaterialSelectionOutcome Outcome { get; }
        public string StoneId { get; }
        public static MaterialSelectionResult Selected(string stoneId) =>
            new MaterialSelectionResult(MaterialSelectionOutcome.Selected, ContractGuards.RequireText(stoneId, nameof(stoneId)));
        public static MaterialSelectionResult Cancelled() => new MaterialSelectionResult(MaterialSelectionOutcome.Cancelled, null);
        public static MaterialSelectionResult OpenInProgressWarehouse() => new MaterialSelectionResult(MaterialSelectionOutcome.OpenInProgressWarehouse, null);
    }
}

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace InkStone.SceneModules.Settlement.Contracts
{

/// <summary>
/// Immutable finished-product data produced by settlement. This type does not persist itself.
/// </summary>
public sealed class FinishedInkstone
{
    private readonly ReadOnlyCollection<SettlementProcessScoreSnapshot> _processScores;

    public FinishedInkstone(
        string id,
        string displayName,
        string routeId,
        string routeDisplayName,
        int stoneBaseScore,
        IEnumerable<SettlementProcessScoreSnapshot> processScores,
        int totalScore)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("A finished inkstone id cannot be empty.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("A finished inkstone display name cannot be empty.", nameof(displayName));
        }

        if (string.IsNullOrWhiteSpace(routeId))
        {
            throw new ArgumentException("A route id cannot be empty.", nameof(routeId));
        }

        if (string.IsNullOrWhiteSpace(routeDisplayName))
        {
            throw new ArgumentException("A route display name cannot be empty.", nameof(routeDisplayName));
        }

        if (stoneBaseScore < 0 || stoneBaseScore > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(stoneBaseScore), stoneBaseScore, "A stone base score must be between 0 and 100.");
        }

        if (processScores == null)
        {
            throw new ArgumentNullException(nameof(processScores));
        }

        var copiedScores = new List<SettlementProcessScoreSnapshot>(processScores);
        if (copiedScores.Contains(null))
        {
            throw new ArgumentException("Process scores cannot contain null entries.", nameof(processScores));
        }

        var expectedTotal = stoneBaseScore;
        checked
        {
            foreach (var processScore in copiedScores)
            {
                expectedTotal += processScore.Score;
            }
        }

        if (totalScore != expectedTotal)
        {
            throw new ArgumentException("Total score must equal the stone base score plus all process scores.", nameof(totalScore));
        }

        Id = id.Trim();
        DisplayName = displayName.Trim();
        RouteId = routeId.Trim();
        RouteDisplayName = routeDisplayName.Trim();
        StoneBaseScore = stoneBaseScore;
        _processScores = copiedScores.AsReadOnly();
        TotalScore = totalScore;
    }

    public string Id { get; }

    public string DisplayName { get; }

    public string RouteId { get; }

    public string RouteDisplayName { get; }

    public int StoneBaseScore { get; }

    public IReadOnlyList<SettlementProcessScoreSnapshot> ProcessScores => _processScores;

    public int TotalScore { get; }
}
}
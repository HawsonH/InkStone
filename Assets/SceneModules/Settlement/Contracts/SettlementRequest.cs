using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Settlement.Contracts
{

public sealed class SettlementRequest : SceneRequest
{
    private readonly ReadOnlyCollection<SettlementProcessScoreSnapshot> _processScores;

    public SettlementRequest(
        string routeId,
        string routeDisplayName,
        int stoneBaseScore,
        IEnumerable<SettlementProcessScoreSnapshot> processScores)
    {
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

        RouteId = routeId.Trim();
        RouteDisplayName = routeDisplayName.Trim();
        StoneBaseScore = stoneBaseScore;
        _processScores = copiedScores.AsReadOnly();
    }

    public string RouteId { get; }

    public string RouteDisplayName { get; }

    public int StoneBaseScore { get; }

    public IReadOnlyList<SettlementProcessScoreSnapshot> ProcessScores => _processScores;
}
}
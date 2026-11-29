using System;
using System.Collections.Generic;
using UnityEngine;

namespace InkStone.GameContent.Art
{

/// <summary>One site's scene-facing visual package. Runtime resolves it by stable LocationId only.</summary>
[CreateAssetMenu(fileName = "LocationAssets", menuName = "InkStone/Game Content/Location Assets")]
public sealed class LocationAssets : ScriptableObject
{
    [SerializeField] private string _locationId = string.Empty;
    [SerializeField] private Sprite _background;
    [SerializeField] private Sprite _stone;

    public string LocationId => _locationId;
    public Sprite Background => _background;
    public Sprite Stone => _stone;

    public void Configure(string locationId, Sprite background, Sprite stone)
    {
        if (string.IsNullOrWhiteSpace(locationId))
        {
            throw new ArgumentException("地点 ID 不能为空。", nameof(locationId));
        }

        _locationId = locationId.Trim();
        _background = background;
        _stone = stone;
    }

    public IReadOnlyList<string> ValidateFor(string locationId)
    {
        var errors = new List<string>();
        if (!string.Equals(_locationId, locationId, StringComparison.Ordinal))
        {
            errors.Add($"地点资产包 ID 不匹配：期望 '{locationId}'，实际 '{_locationId}'。");
        }

        if (_background == null) errors.Add($"地点 '{locationId}' 缺少矿场背景图。");
        if (_stone == null) errors.Add($"地点 '{locationId}' 缺少可敲击矿石图。");
        return errors;
    }
}
}

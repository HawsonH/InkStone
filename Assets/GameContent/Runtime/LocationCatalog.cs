using System;
using System.Collections.Generic;
using UnityEngine;

namespace InkStone.GameContent.Art
{

[Serializable]
public sealed class LocationCatalogEntry
{
    [SerializeField] private string _locationId = string.Empty;
    [SerializeField] private string _displayName = string.Empty;
    [SerializeField, TextArea] private string _description = string.Empty;
    [SerializeField] private string _materialId = string.Empty;
    [SerializeField] private string _materialDisplayName = string.Empty;
    [SerializeField, Min(1)] private int _staminaCost = 1;
    [SerializeField] private bool _isUnlocked = true;
    [SerializeField, TextArea] private string _lockReason = string.Empty;
    [SerializeField] private Sprite _mapPin;
    [SerializeField] private Vector2 _normalizedMapPosition = new Vector2(.5f, .5f);
    [SerializeField] private LocationAssets _assets;
    [SerializeField] private QuarryDropTable _dropTable;

    public LocationCatalogEntry(
        string locationId,
        string displayName,
        string description,
        string materialId,
        string materialDisplayName,
        int staminaCost,
        bool isUnlocked,
        string lockReason,
        Sprite mapPin,
        Vector2 normalizedMapPosition,
        LocationAssets assets,
        QuarryDropTable dropTable = null)
    {
        _locationId = RequireText(locationId, nameof(locationId));
        _displayName = RequireText(displayName, nameof(displayName));
        _description = description?.Trim() ?? string.Empty;
        _materialId = RequireText(materialId, nameof(materialId));
        _materialDisplayName = RequireText(materialDisplayName, nameof(materialDisplayName));
        _staminaCost = Mathf.Max(1, staminaCost);
        _isUnlocked = isUnlocked;
        _lockReason = lockReason?.Trim() ?? string.Empty;
        _mapPin = mapPin;
        _normalizedMapPosition = normalizedMapPosition;
        _assets = assets;
        _dropTable = dropTable;
    }

    public string LocationId => _locationId;
    public string DisplayName => _displayName;
    public string Description => _description;
    public string MaterialId => _materialId;
    public string MaterialDisplayName => _materialDisplayName;
    public int StaminaCost => _staminaCost;
    public bool IsUnlocked => _isUnlocked;
    public string LockReason => _lockReason;
    public Sprite MapPin => _mapPin;
    public Vector2 NormalizedMapPosition => _normalizedMapPosition;
    public LocationAssets Assets => _assets;
    public QuarryDropTable DropTable => _dropTable;

    public void ConfigureMapMarker(Sprite mapPin, Vector2 normalizedMapPosition)
    {
        _mapPin = mapPin;
        _normalizedMapPosition = normalizedMapPosition;
    }

    internal IEnumerable<string> Validate()
    {
        if (string.IsNullOrWhiteSpace(_locationId)) yield return "地点条目缺少稳定 ID。";
        if (string.IsNullOrWhiteSpace(_displayName)) yield return $"地点 '{_locationId}' 缺少显示名。";
        if (string.IsNullOrWhiteSpace(_materialId)) yield return $"地点 '{_locationId}' 缺少材质 ID。";
        if (string.IsNullOrWhiteSpace(_materialDisplayName)) yield return $"地点 '{_locationId}' 缺少材质显示名。";
        if (_staminaCost <= 0) yield return $"地点 '{_locationId}' 的体力消耗必须大于零。";
        if (_mapPin == null) yield return $"地点 '{_locationId}' 缺少地图图标。";
        if (_normalizedMapPosition.x < 0f || _normalizedMapPosition.x > 1f ||
            _normalizedMapPosition.y < 0f || _normalizedMapPosition.y > 1f)
        {
            yield return $"地点 '{_locationId}' 的地图归一化坐标必须在 0 到 1 之间。";
        }

        if (_assets == null)
        {
            yield return $"地点 '{_locationId}' 缺少地点资产包。";
            yield break;
        }

        foreach (var error in _assets.ValidateFor(_locationId)) yield return error;
        if (_dropTable == null)
        {
            yield return $"地点 '{_locationId}' 缺少掉落表。";
            yield break;
        }
        foreach (var error in _dropTable.ValidateTable(_locationId)) yield return error;
    }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("内容文本不能为空。", parameterName);
        }

        return value.Trim();
    }
}

/// <summary>
/// The sole editable location definition source. It owns map presentation and converts to pure
/// GameFlow data only at Unity composition time.
/// </summary>
[CreateAssetMenu(fileName = "LocationCatalog", menuName = "InkStone/Game Content/Location Catalog")]
public sealed class LocationCatalog : ScriptableObject
{
    [SerializeField] private string _mapId = "map.zhaoqing";
    [SerializeField] private Sprite _mapOverview;
    [SerializeField] private Rect _mapContentNormalizedRect = new Rect(.17f, .565f, .78f, .325f);
    [SerializeField] private List<LocationCatalogEntry> _locations = new List<LocationCatalogEntry>();

    [NonSerialized] private Dictionary<string, LocationCatalogEntry> _byId;

    public string MapId => _mapId;
    public Sprite MapOverview => _mapOverview;
    /// <summary>
    /// The usable paper area inside the overview artwork. Location positions use a top-left origin
    /// within this rect so existing authored map coordinates remain stable.
    /// </summary>
    public Rect MapContentNormalizedRect => _mapContentNormalizedRect;
    public IReadOnlyList<LocationCatalogEntry> Locations => _locations;

    public void Configure(
        string mapId,
        Sprite mapOverview,
        IEnumerable<LocationCatalogEntry> locations,
        Rect? mapContentNormalizedRect = null)
    {
        if (string.IsNullOrWhiteSpace(mapId)) throw new ArgumentException("地图 ID 不能为空。", nameof(mapId));
        if (locations == null) throw new ArgumentNullException(nameof(locations));

        _mapId = mapId.Trim();
        _mapOverview = mapOverview;
        _mapContentNormalizedRect = mapContentNormalizedRect ?? new Rect(.17f, .565f, .78f, .325f);
        _locations = new List<LocationCatalogEntry>(locations);
        _byId = null;
    }

    public void ConfigureMapPresentation(Sprite mapOverview, Rect mapContentNormalizedRect)
    {
        _mapOverview = mapOverview;
        _mapContentNormalizedRect = mapContentNormalizedRect;
    }

    public bool TryGetLocation(string locationId, out LocationCatalogEntry entry)
    {
        EnsureIndex();
        return _byId.TryGetValue(locationId?.Trim() ?? string.Empty, out entry);
    }

    public IReadOnlyList<string> ValidateCatalog()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(_mapId)) errors.Add("地点汇总表缺少总地图 ID。");
        if (_mapOverview == null) errors.Add($"总地图 '{_mapId}' 缺少 Overview 图。" );
        if (_mapContentNormalizedRect.width <= 0f || _mapContentNormalizedRect.height <= 0f ||
            _mapContentNormalizedRect.xMin < 0f || _mapContentNormalizedRect.yMin < 0f ||
            _mapContentNormalizedRect.xMax > 1f || _mapContentNormalizedRect.yMax > 1f)
        {
            errors.Add($"总地图 '{_mapId}' 的内容区域必须在 0 到 1 之间。");
        }
        if (_locations == null || _locations.Count == 0) errors.Add("地点汇总表至少需要一个地点。");

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in _locations ?? new List<LocationCatalogEntry>())
        {
            if (entry == null)
            {
                errors.Add("地点汇总表包含空条目。");
                continue;
            }

            if (!ids.Add(entry.LocationId ?? string.Empty))
            {
                errors.Add($"地点 ID 重复：'{entry.LocationId}'。");
            }

            errors.AddRange(entry.Validate());
        }

        return errors;
    }

    private void OnEnable() => _byId = null;

    private void OnValidate() => _byId = null;

    private void EnsureIndex()
    {
        if (_byId != null) return;
        _byId = new Dictionary<string, LocationCatalogEntry>(StringComparer.Ordinal);
        foreach (var entry in _locations ?? new List<LocationCatalogEntry>())
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.LocationId)) continue;
            _byId.TryAdd(entry.LocationId.Trim(), entry);
        }
    }
}
}

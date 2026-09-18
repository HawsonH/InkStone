using System;
using System.Collections.Generic;
using UnityEngine;

namespace InkStone.GameContent.Art
{

public interface IArtSpriteCatalog
{
    bool TryGetExact(ArtAssetKey key, out Sprite sprite);

    bool TryResolve(ArtAssetKey key, out Sprite sprite);

    Sprite GetRequired(ArtAssetKey key);
}

[Serializable]
public sealed class ArtSpriteEntry
{
    [SerializeField] private string _key = string.Empty;
    [SerializeField] private ArtFallbackKind _fallbackKind;
    [SerializeField] private Sprite _sprite;

    public ArtSpriteEntry(ArtAssetKey key, Sprite sprite)
    {
        _key = key.Value;
        _fallbackKind = key.FallbackKind;
        _sprite = sprite;
    }

    public string Key => _key;
    public ArtFallbackKind FallbackKind => _fallbackKind;
    public Sprite Sprite => _sprite;
}

[Serializable]
public sealed class ArtSpriteFallback
{
    [SerializeField] private ArtFallbackKind _kind;
    [SerializeField] private Sprite _sprite;

    public ArtSpriteFallback(ArtFallbackKind kind, Sprite sprite)
    {
        _kind = kind;
        _sprite = sprite;
    }

    public ArtFallbackKind Kind => _kind;
    public Sprite Sprite => _sprite;
}

public enum ArtCatalogIssueSeverity
{
    Warning,
    Error
}

public readonly struct ArtCatalogIssue
{
    public ArtCatalogIssue(ArtCatalogIssueSeverity severity, string message)
    {
        Severity = severity;
        Message = message ?? throw new ArgumentNullException(nameof(message));
    }

    public ArtCatalogIssueSeverity Severity { get; }
    public string Message { get; }
}

/// <summary>
/// 将稳定内容键映射到 Unity Sprite 强引用。目录路径只在 Editor 构建阶段使用，运行时不拼路径。
/// </summary>
[CreateAssetMenu(fileName = "ArtSpriteCatalog", menuName = "InkStone/Game Content/Art Sprite Catalog")]
public sealed class ArtSpriteCatalog : ScriptableObject, IArtSpriteCatalog
{
    [SerializeField] private List<ArtSpriteEntry> _entries = new List<ArtSpriteEntry>();
    [SerializeField] private List<ArtSpriteFallback> _fallbacks = new List<ArtSpriteFallback>();

    [NonSerialized] private Dictionary<string, Sprite> _spritesByKey;
    [NonSerialized] private Dictionary<ArtFallbackKind, Sprite> _fallbacksByKind;
    [NonSerialized] private List<ArtCatalogIssue> _issues;
    [NonSerialized] private bool _indexDirty = true;

    public IReadOnlyList<ArtSpriteEntry> Entries => _entries;
    public IReadOnlyList<ArtSpriteFallback> Fallbacks => _fallbacks;

    public bool TryGetExact(ArtAssetKey key, out Sprite sprite)
    {
        EnsureIndex();
        if (string.IsNullOrWhiteSpace(key.Value))
        {
            sprite = null;
            return false;
        }

        return _spritesByKey.TryGetValue(key.Value, out sprite);
    }

    public bool TryResolve(ArtAssetKey key, out Sprite sprite)
    {
        if (TryGetExact(key, out sprite))
        {
            return true;
        }

        if (_fallbacksByKind.TryGetValue(key.FallbackKind, out sprite))
        {
            return true;
        }

        return key.FallbackKind != ArtFallbackKind.Global &&
               _fallbacksByKind.TryGetValue(ArtFallbackKind.Global, out sprite);
    }

    public Sprite GetRequired(ArtAssetKey key)
    {
        if (TryResolve(key, out var sprite))
        {
            return sprite;
        }

        throw new KeyNotFoundException(
            $"美术资源 '{key.Value}' 未映射，且未配置 {key.FallbackKind} 或 Global 保底图。");
    }

    public IReadOnlyList<ArtCatalogIssue> ValidateCatalog()
    {
        EnsureIndex();
        return _issues.AsReadOnly();
    }

    /// <summary>供 Editor 构建器和测试原子替换映射内容。</summary>
    public void ReplaceContent(
        IEnumerable<ArtSpriteEntry> entries,
        IEnumerable<ArtSpriteFallback> fallbacks)
    {
        if (entries == null) throw new ArgumentNullException(nameof(entries));
        if (fallbacks == null) throw new ArgumentNullException(nameof(fallbacks));
        _entries = new List<ArtSpriteEntry>(entries);
        _fallbacks = new List<ArtSpriteFallback>(fallbacks);
        _indexDirty = true;
        EnsureIndex();
    }

    private void OnEnable() => _indexDirty = true;

    private void OnValidate() => _indexDirty = true;

    private void EnsureIndex()
    {
        if (!_indexDirty && _spritesByKey != null && _fallbacksByKind != null)
        {
            return;
        }

        _spritesByKey = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        _fallbacksByKind = new Dictionary<ArtFallbackKind, Sprite>();
        _issues = new List<ArtCatalogIssue>();

        if (_entries == null)
        {
            _entries = new List<ArtSpriteEntry>();
        }

        for (var index = 0; index < _entries.Count; index++)
        {
            var entry = _entries[index];
            if (entry == null)
            {
                Error($"映射列表第 {index + 1} 项为空。");
                continue;
            }

            if (string.IsNullOrWhiteSpace(entry.Key))
            {
                Error($"映射列表第 {index + 1} 项没有稳定键。");
                continue;
            }

            if (entry.Sprite == null)
            {
                Error($"美术键 '{entry.Key}' 没有 Sprite 引用。");
                continue;
            }

            var normalizedKey = entry.Key.Trim().ToLowerInvariant();
            if (!_spritesByKey.TryAdd(normalizedKey, entry.Sprite))
            {
                Error($"美术键重复：{normalizedKey}");
            }
        }

        if (_fallbacks == null)
        {
            _fallbacks = new List<ArtSpriteFallback>();
        }

        for (var index = 0; index < _fallbacks.Count; index++)
        {
            var fallback = _fallbacks[index];
            if (fallback == null)
            {
                Error($"保底图列表第 {index + 1} 项为空。");
                continue;
            }

            if (fallback.Sprite == null)
            {
                Error($"{fallback.Kind} 保底图没有 Sprite 引用。");
                continue;
            }

            if (!_fallbacksByKind.TryAdd(fallback.Kind, fallback.Sprite))
            {
                Error($"保底图类型重复：{fallback.Kind}");
            }
        }

        if (!_fallbacksByKind.ContainsKey(ArtFallbackKind.Global))
        {
            _issues.Add(new ArtCatalogIssue(
                ArtCatalogIssueSeverity.Warning,
                "尚未配置 Global 保底图；精确映射和类型保底均缺失时查询会失败。"));
        }

        _indexDirty = false;
    }

    private void Error(string message) =>
        _issues.Add(new ArtCatalogIssue(ArtCatalogIssueSeverity.Error, message));
}
}
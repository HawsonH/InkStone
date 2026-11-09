using System;

namespace InkStone.GameContent.Art
{

public enum ArtFallbackKind
{
    Global = 0,
    RawStone = 1,
    Draft = 2,
    InProgress = 3,
    Finished = 4,
    Grade = 5,
    Location = 6,
    Flow = 7,
    Ui = 8
}

public enum DraftSpriteRole
{
    Main,
    Thumbnail,
    Guide,
    Mask
}

public enum ProcessVisualStage
{
    Carving,
    Polishing,
    Waxing
}

public enum FinishedSpriteRole
{
    Main,
    Thumbnail,
    Mask
}

public enum GradeSpriteRole
{
    Badge,
    Frame,
    Glow
}

public enum LocationSpriteRole
{
    MapPin,
    Card,
    QuarryBackground,
    QuarryStone
}

public enum MapSpriteRole
{
    Overview
}

/// <summary>
/// Unity 美术资源的稳定查询键。业务和 UI 只持有此键，不拼接 Assets 路径，也不保存 Unity GUID。
/// </summary>
public readonly struct ArtAssetKey : IEquatable<ArtAssetKey>
{
    private ArtAssetKey(string value, ArtFallbackKind fallbackKind)
    {
        Value = RequireKey(value);
        FallbackKind = fallbackKind;
    }

    public string Value { get; }

    public ArtFallbackKind FallbackKind { get; }

    public static ArtAssetKey RawStone(string rawStoneContentId) =>
        new ArtAssetKey($"stone/raw/{Segment(rawStoneContentId, nameof(rawStoneContentId))}/main", ArtFallbackKind.RawStone);

    public static ArtAssetKey Draft(
        string rawStoneContentId,
        string designId,
        DraftSpriteRole role) =>
        new ArtAssetKey(
            $"stone/inkstone/{Segment(rawStoneContentId, nameof(rawStoneContentId))}/" +
            $"{Segment(designId, nameof(designId))}/draft/{Token(role)}",
            ArtFallbackKind.Draft);

    public static ArtAssetKey ProcessFrame(
        string rawStoneContentId,
        string designId,
        ProcessVisualStage stage,
        int oneBasedSequence)
    {
        if (oneBasedSequence <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(oneBasedSequence),
                oneBasedSequence,
                "加工过程图序号必须从 1 开始。");
        }

        return new ArtAssetKey(
            $"stone/inkstone/{Segment(rawStoneContentId, nameof(rawStoneContentId))}/" +
            $"{Segment(designId, nameof(designId))}/process/{Token(stage)}/{oneBasedSequence:D3}",
            ArtFallbackKind.InProgress);
    }

    public static ArtAssetKey Finished(
        string rawStoneContentId,
        string designId,
        FinishedSpriteRole role) =>
        new ArtAssetKey(
            $"stone/inkstone/{Segment(rawStoneContentId, nameof(rawStoneContentId))}/" +
            $"{Segment(designId, nameof(designId))}/finished/{Token(role)}",
            ArtFallbackKind.Finished);

    public static ArtAssetKey Grade(string gradeId, GradeSpriteRole role) =>
        new ArtAssetKey(
            $"stone/grade/{Segment(gradeId, nameof(gradeId))}/{Token(role)}",
            ArtFallbackKind.Grade);

    public static ArtAssetKey Location(
        string locationId,
        LocationSpriteRole role,
        string variant = "main") =>
        new ArtAssetKey(
            $"location/{Segment(locationId, nameof(locationId))}/{Token(role)}/" +
            Segment(variant, nameof(variant)),
            ArtFallbackKind.Location);

    public static ArtAssetKey Map(string mapId, MapSpriteRole role) =>
        new ArtAssetKey(
            $"map/{Segment(mapId, nameof(mapId))}/{Token(role)}",
            ArtFallbackKind.Location);

    public static ArtAssetKey Flow(string flowId, string variant) =>
        new ArtAssetKey(
            $"flow/{Segment(flowId, nameof(flowId))}/{RelativeKey(variant, nameof(variant))}",
            ArtFallbackKind.Flow);

    public static ArtAssetKey Ui(string assetId) =>
        new ArtAssetKey($"ui/{RelativeKey(assetId, nameof(assetId))}", ArtFallbackKind.Ui);

    /// <summary>供配置导入器和诊断工具读取已规范化的完整键。</summary>
    public static ArtAssetKey FromCanonical(string value, ArtFallbackKind fallbackKind) =>
        new ArtAssetKey(RelativeKey(value, nameof(value)), fallbackKind);

    public bool Equals(ArtAssetKey other) =>
        string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override bool Equals(object obj) => obj is ArtAssetKey other && Equals(other);

    public override int GetHashCode() => Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);

    public override string ToString() => Value ?? string.Empty;

    public static bool operator ==(ArtAssetKey left, ArtAssetKey right) => left.Equals(right);

    public static bool operator !=(ArtAssetKey left, ArtAssetKey right) => !left.Equals(right);

    private static string Token(DraftSpriteRole role) => role switch
    {
        DraftSpriteRole.Main => "main",
        DraftSpriteRole.Thumbnail => "thumbnail",
        DraftSpriteRole.Guide => "guide",
        DraftSpriteRole.Mask => "mask",
        _ => throw Unknown(role)
    };

    private static string Token(ProcessVisualStage stage) => stage switch
    {
        ProcessVisualStage.Carving => "carving",
        ProcessVisualStage.Polishing => "polishing",
        ProcessVisualStage.Waxing => "waxing",
        _ => throw Unknown(stage)
    };

    private static string Token(FinishedSpriteRole role) => role switch
    {
        FinishedSpriteRole.Main => "main",
        FinishedSpriteRole.Thumbnail => "thumbnail",
        FinishedSpriteRole.Mask => "mask",
        _ => throw Unknown(role)
    };

    private static string Token(GradeSpriteRole role) => role switch
    {
        GradeSpriteRole.Badge => "badge",
        GradeSpriteRole.Frame => "frame",
        GradeSpriteRole.Glow => "glow",
        _ => throw Unknown(role)
    };

    private static string Token(LocationSpriteRole role) => role switch
    {
        LocationSpriteRole.MapPin => "map-pin",
        LocationSpriteRole.Card => "card",
        LocationSpriteRole.QuarryBackground => "quarry-background",
        LocationSpriteRole.QuarryStone => "quarry-stone",
        _ => throw Unknown(role)
    };

    private static string Token(MapSpriteRole role) => role switch
    {
        MapSpriteRole.Overview => "overview",
        _ => throw Unknown(role)
    };

    private static string Segment(string value, string parameterName)
    {
        var normalized = RequireKey(value, parameterName).Trim().ToLowerInvariant();
        if (normalized.IndexOf('/') >= 0 || normalized.IndexOf('\\') >= 0)
        {
            throw new ArgumentException("美术键的单个 ID 片段不能包含路径分隔符。", parameterName);
        }

        return normalized;
    }

    private static string RelativeKey(string value, string parameterName)
    {
        var normalized = RequireKey(value, parameterName)
            .Trim()
            .Replace('\\', '/')
            .Trim('/')
            .ToLowerInvariant();
        var segments = normalized.Split('/');
        if (normalized.Length == 0 ||
            normalized.Contains("//") ||
            Array.Exists(segments, segment => segment == "." || segment == ".."))
        {
            throw new ArgumentException("美术相对键格式无效。", parameterName);
        }

        return normalized;
    }

    private static string RequireKey(string value, string parameterName = "value")
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("美术资源键不能为空。", parameterName);
        }

        return value.Trim();
    }

    private static ArgumentOutOfRangeException Unknown<T>(T value) =>
        new ArgumentOutOfRangeException(nameof(value), value, "未知的美术资源角色。");
}
}

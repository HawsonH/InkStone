using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace InkStone.GameContent.Art.Editor
{

/// <summary>把约定目录中的 Sprite 转换为显式 Catalog 引用；运行时不依赖目录结构。</summary>
public static class ArtSpriteCatalogBuilder
{
    public const string ArtRoot = "Assets/GameContent/Art";
    public const string CatalogPath = "Assets/GameContent/Config/ArtSpriteCatalog.asset";
    public const string LocationCatalogPath = ArtRoot + "/Locations/LocationCatalog.asset";

    private const string ShapesRoot = ArtRoot + "/Stones/Shapes";
    private const string GradesRoot = ArtRoot + "/Stones/Grades";
    private const string LocationsRoot = ArtRoot + "/Locations";
    private const string FlowRoot = ArtRoot + "/Flow";
    private const string UiRoot = ArtRoot + "/UI";
    private const string FallbacksRoot = ArtRoot + "/Fallbacks";

    [MenuItem("Tools/InkStone/Game Content/Rebuild Art Sprite Catalog")]
    public static void RebuildCatalog()
    {
        var catalog = LoadOrCreateCatalog();
        var result = ScanProject();
        if (result.Errors.Count > 0)
        {
            throw new InvalidOperationException(
                "美术目录校验失败：\n- " + string.Join("\n- ", result.Errors));
        }

        Undo.RecordObject(catalog, "Rebuild Art Sprite Catalog");
        catalog.ReplaceContent(result.Entries, result.Fallbacks);
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();

        Debug.Log(
            $"已重建美术映射：{result.Entries.Count} 个 Sprite，" +
            $"{result.Fallbacks.Count} 个保底图。",
            catalog);
    }

    public static ArtCatalogBuildResult ScanProject()
    {
        var result = new ArtCatalogBuildResult();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var fallbackKinds = new HashSet<ArtFallbackKind>();

        foreach (var spriteAsset in FindSprites())
        {
            // Location art is intentionally projected from the explicit location table rather
            // than inferred from a second directory-based binding convention.
            if (IsBelow(spriteAsset.AssetPath, LocationsRoot)) continue;

            try
            {
                if (TryCreateFallback(spriteAsset, out var fallback))
                {
                    if (!fallbackKinds.Add(fallback.Kind))
                    {
                        result.Errors.Add($"保底图类型重复：{fallback.Kind}（{spriteAsset.Path}）");
                    }
                    else
                    {
                        result.Fallbacks.Add(fallback);
                    }

                    continue;
                }

                if (!TryCreateKey(spriteAsset, out var key))
                {
                    result.Errors.Add($"Sprite 不符合已知目录结构：{spriteAsset.Path}");
                    continue;
                }

                if (!keys.Add(key.Value))
                {
                    result.Errors.Add($"生成了重复美术键 '{key.Value}'：{spriteAsset.Path}");
                    continue;
                }

                result.Entries.Add(new ArtSpriteEntry(key, spriteAsset.Sprite));
            }
            catch (Exception exception) when (exception is ArgumentException || exception is FormatException)
            {
                result.Errors.Add($"{spriteAsset.Path}：{exception.Message}");
            }
        }

        AddLocationEntries(result, keys);
        ValidateRawStonePairs(result);
        ValidateProcessFrameSequences(result);
        result.Entries.Sort((left, right) => string.CompareOrdinal(left.Key, right.Key));
        result.Fallbacks.Sort((left, right) => left.Kind.CompareTo(right.Kind));
        return result;
    }

    private static void AddLocationEntries(ArtCatalogBuildResult result, ISet<string> keys)
    {
        var locationCatalog = AssetDatabase.LoadAssetAtPath<LocationCatalog>(LocationCatalogPath);
        if (locationCatalog == null)
        {
            result.Errors.Add($"缺少地点汇总表：{LocationCatalogPath}");
            return;
        }

        foreach (var error in locationCatalog.ValidateCatalog())
        {
            result.Errors.Add($"LocationCatalog：{error}");
        }

        AddEntry(ArtAssetKey.Map(locationCatalog.MapId, MapSpriteRole.Overview), locationCatalog.MapOverview);
        foreach (var location in locationCatalog.Locations)
        {
            if (location == null) continue;
            AddEntry(ArtAssetKey.Location(location.LocationId, LocationSpriteRole.MapPin), location.MapPin);
            if (location.Assets == null) continue;
            AddEntry(ArtAssetKey.Location(location.LocationId, LocationSpriteRole.QuarryBackground), location.Assets.Background);
            AddEntry(ArtAssetKey.Location(location.LocationId, LocationSpriteRole.QuarryStone), location.Assets.Stone);
        }

        return;

        void AddEntry(ArtAssetKey key, Sprite sprite)
        {
            if (sprite == null)
            {
                result.Errors.Add($"地点美术键 '{key.Value}' 没有 Sprite 引用。");
                return;
            }

            if (!keys.Add(key.Value))
            {
                result.Errors.Add($"生成了重复美术键 '{key.Value}'（LocationCatalog）。");
                return;
            }

            result.Entries.Add(new ArtSpriteEntry(key, sprite));
        }
    }

    private static void ValidateProcessFrameSequences(ArtCatalogBuildResult result)
    {
        var processGroups = result.Entries
            .Where(entry => entry.Key.Contains("/process/", StringComparison.Ordinal))
            .GroupBy(entry => entry.Key.Substring(0, entry.Key.LastIndexOf('/')),
                StringComparer.Ordinal);

        foreach (var group in processGroups)
        {
            var sequences = group
                .Select(entry => int.Parse(entry.Key.Substring(entry.Key.LastIndexOf('/') + 1),
                    CultureInfo.InvariantCulture))
                .OrderBy(sequence => sequence)
                .ToArray();
            for (var index = 0; index < sequences.Length; index++)
            {
                var expected = index + 1;
                if (sequences[index] == expected) continue;
                result.Errors.Add($"工序图序号不连续：{group.Key} 缺少 {expected:D3}。");
                break;
            }
        }
    }

    private static ArtSpriteCatalog LoadOrCreateCatalog()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<ArtSpriteCatalog>(CatalogPath);
        if (catalog != null)
        {
            return catalog;
        }

        EnsureFolder("Assets/GameContent", "Config");
        catalog = ScriptableObject.CreateInstance<ArtSpriteCatalog>();
        AssetDatabase.CreateAsset(catalog, CatalogPath);
        return catalog;
    }

    private static IEnumerable<SpriteAsset> FindSprites()
    {
        var paths = AssetDatabase.FindAssets("t:Sprite", new[] { ArtRoot })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(path => path, StringComparer.Ordinal);
        foreach (var path in paths)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .OrderBy(sprite => sprite.name, StringComparer.Ordinal)
                .ToArray();
            for (var index = 0; index < sprites.Length; index++)
            {
                var normalizedPath = path.Replace('\\', '/');
                var logicalPath = normalizedPath;
                if (sprites.Length > 1)
                {
                    logicalPath = normalizedPath.Substring(
                        0,
                        normalizedPath.Length - Path.GetExtension(normalizedPath).Length);
                    logicalPath += "/" + Canonical(sprites[index].name);
                }

                yield return new SpriteAsset(logicalPath, normalizedPath, sprites[index]);
            }
        }
    }

    private static bool TryCreateKey(SpriteAsset asset, out ArtAssetKey key)
    {
        if (IsBelow(asset.AssetPath, ShapesRoot)) return TryCreateStoneKey(asset, out key);
        if (IsBelow(asset.AssetPath, GradesRoot)) return TryCreateGradeKey(asset, out key);
        if (IsBelow(asset.AssetPath, FlowRoot)) return TryCreateFlowKey(asset, out key);
        if (IsBelow(asset.AssetPath, UiRoot)) return TryCreateUiKey(asset, out key);
        key = default;
        return false;
    }

    private static bool TryCreateStoneKey(SpriteAsset asset, out ArtAssetKey key)
    {
        var parts = RelativeParts(asset.Path, ShapesRoot);
        // <shape>/Materials/<material>/Raw/...
        if (parts.Length < 5 || !EqualsToken(parts[1], "Materials") || !EqualsToken(parts[3], "Raw"))
        {
            key = default;
            return false;
        }

        if (parts.Length == 5)
        {
            key = ArtAssetKey.RawStone(FileStem(parts[4]));
            return true;
        }

        // <raw>/Inkstones/<design>/<Draft|Process|Finished>/...
        if (parts.Length < 9 || !EqualsToken(parts[5], "Inkstones"))
        {
            key = default;
            return false;
        }

        var rawStoneId = Canonical(parts[4]);
        var designId = Canonical(parts[6]);
        if (EqualsToken(parts[7], "Draft") && parts.Length == 9)
        {
            key = ArtAssetKey.Draft(rawStoneId, designId, ParseDraftRole(FileStem(parts[8])));
            return true;
        }

        if (EqualsToken(parts[7], "Finished") && parts.Length == 9)
        {
            key = ArtAssetKey.Finished(rawStoneId, designId, ParseFinishedRole(FileStem(parts[8])));
            return true;
        }

        if (EqualsToken(parts[7], "Process") && parts.Length == 10)
        {
            key = ArtAssetKey.ProcessFrame(
                rawStoneId,
                designId,
                ParseProcessStage(parts[8]),
                ParseSequence(FileStem(parts[9])));
            return true;
        }

        key = default;
        return false;
    }

    private static bool TryCreateGradeKey(SpriteAsset asset, out ArtAssetKey key)
    {
        var parts = RelativeParts(asset.Path, GradesRoot);
        if (parts.Length != 2)
        {
            key = default;
            return false;
        }

        key = ArtAssetKey.Grade(parts[0], ParseGradeRole(FileStem(parts[1])));
        return true;
    }

    private static bool TryCreateFlowKey(SpriteAsset asset, out ArtAssetKey key)
    {
        var parts = RelativeParts(asset.Path, FlowRoot);
        if (parts.Length < 2)
        {
            key = default;
            return false;
        }

        parts[parts.Length - 1] = FileStem(parts[parts.Length - 1]);
        key = ArtAssetKey.Flow(parts[0], string.Join("/", parts.Skip(1)));
        return true;
    }

    private static bool TryCreateUiKey(SpriteAsset asset, out ArtAssetKey key)
    {
        var parts = RelativeParts(asset.Path, UiRoot);
        if (parts.Length == 0)
        {
            key = default;
            return false;
        }

        parts[parts.Length - 1] = FileStem(parts[parts.Length - 1]);
        key = ArtAssetKey.Ui(string.Join("/", parts));
        return true;
    }

    private static bool TryCreateFallback(SpriteAsset asset, out ArtSpriteFallback fallback)
    {
        if (!IsBelow(asset.AssetPath, FallbacksRoot))
        {
            fallback = null;
            return false;
        }

        if (!string.Equals(asset.Path, asset.AssetPath, StringComparison.Ordinal))
        {
            throw new FormatException("保底图必须是单 Sprite 图片，不能从多 Sprite 图片中解析。");
        }

        var name = Canonical(FileStem(asset.AssetPath));
        var kind = name switch
        {
            "global" or "missing" => ArtFallbackKind.Global,
            "raw-stone" or "rawstone" => ArtFallbackKind.RawStone,
            "draft" => ArtFallbackKind.Draft,
            "in-progress" or "inprogress" or "process" => ArtFallbackKind.InProgress,
            "finished" => ArtFallbackKind.Finished,
            "grade" => ArtFallbackKind.Grade,
            "location" => ArtFallbackKind.Location,
            "flow" => ArtFallbackKind.Flow,
            "ui" => ArtFallbackKind.Ui,
            _ => throw new FormatException(
                $"未知保底图名称 '{name}'。允许：Global、RawStone、Draft、InProgress、" +
                "Finished、Grade、Location、Flow、UI。")
        };
        fallback = new ArtSpriteFallback(kind, asset.Sprite);
        return true;
    }

    private static void ValidateRawStonePairs(ArtCatalogBuildResult result)
    {
        if (!AssetDatabase.IsValidFolder(ShapesRoot)) return;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ShapesRoot }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid).Replace('\\', '/');
            var parts = RelativeParts(path, ShapesRoot);
            if (parts.Length != 5 || !EqualsToken(parts[3], "Raw")) continue;
            var expectedFolder = path.Substring(0, path.Length - Path.GetExtension(path).Length);
            if (!AssetDatabase.IsValidFolder(expectedFolder))
            {
                result.Errors.Add($"原石主图缺少同名内容文件夹：{path} -> {expectedFolder}/");
            }
        }
    }

    private static DraftSpriteRole ParseDraftRole(string value) => Canonical(value) switch
    {
        "main" => DraftSpriteRole.Main,
        "thumbnail" => DraftSpriteRole.Thumbnail,
        "guide" => DraftSpriteRole.Guide,
        "mask" => DraftSpriteRole.Mask,
        _ => throw new FormatException($"未知设计稿用途文件名：{value}")
    };

    private static FinishedSpriteRole ParseFinishedRole(string value) => Canonical(value) switch
    {
        "main" => FinishedSpriteRole.Main,
        "thumbnail" => FinishedSpriteRole.Thumbnail,
        "mask" => FinishedSpriteRole.Mask,
        _ => throw new FormatException($"未知成品图用途文件名：{value}")
    };

    private static ProcessVisualStage ParseProcessStage(string value) => Canonical(value) switch
    {
        "carving" => ProcessVisualStage.Carving,
        "polishing" => ProcessVisualStage.Polishing,
        "waxing" => ProcessVisualStage.Waxing,
        _ => throw new FormatException($"未知加工阶段目录：{value}")
    };

    private static GradeSpriteRole ParseGradeRole(string value) => Canonical(value) switch
    {
        "badge" => GradeSpriteRole.Badge,
        "frame" => GradeSpriteRole.Frame,
        "glow" => GradeSpriteRole.Glow,
        _ => throw new FormatException($"未知品级图用途文件名：{value}")
    };

    private static int ParseSequence(string value)
    {
        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var sequence) || sequence <= 0)
        {
            throw new FormatException($"加工过程图必须使用正整数序号（如 001.png）：{value}");
        }

        return sequence;
    }

    private static string[] RelativeParts(string path, string root) =>
        path.Substring(root.Length).Trim('/').Split('/');

    private static bool IsBelow(string path, string root) =>
        path.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase);

    private static bool EqualsToken(string value, string expected) =>
        string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);

    private static string FileStem(string path) => Path.GetFileNameWithoutExtension(path);

    private static string Canonical(string value) => value.Trim().ToLowerInvariant();

    private static void EnsureFolder(string parent, string child)
    {
        var path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
    }

    private readonly struct SpriteAsset
    {
        public SpriteAsset(string path, string assetPath, Sprite sprite)
        {
            Path = path;
            AssetPath = assetPath;
            Sprite = sprite;
        }

        public string Path { get; }
        public string AssetPath { get; }
        public Sprite Sprite { get; }
    }
}

public sealed class ArtCatalogBuildResult
{
    public List<ArtSpriteEntry> Entries { get; } = new List<ArtSpriteEntry>();
    public List<ArtSpriteFallback> Fallbacks { get; } = new List<ArtSpriteFallback>();
    public List<string> Errors { get; } = new List<string>();
}
}

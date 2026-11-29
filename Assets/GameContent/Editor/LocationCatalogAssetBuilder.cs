#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace InkStone.GameContent.Art.Editor
{

/// <summary>Creates the first explicit catalog without moving or duplicating source art.</summary>
public static class LocationCatalogAssetBuilder
{
    public const string LocationRoot = "Assets/GameContent/Art/Locations";
    public const string CatalogPath = LocationRoot + "/LocationCatalog.asset";
    public const string DuanQuarryAssetsPath = LocationRoot + "/Sites/location.duan-quarry/LocationAssets.asset";
    public const string DuanQuarryDropsPath = LocationRoot + "/Sites/location.duan-quarry/QuarryDropTable.asset";

    private const string MapOverviewPath = LocationRoot + "/Maps/map.zhaoqing/Overview.png";
    private const string DuanQuarryIconPath = LocationRoot + "/Icons/location.duan-quarry.png";
    private const string DuanQuarryBackgroundPath = LocationRoot + "/Sites/location.duan-quarry/Background.png";
    private const string DuanQuarryStonePath = LocationRoot + "/Sites/location.duan-quarry/Stone.png";

    [MenuItem("Tools/InkStone/Game Content/Provision Location Catalog")]
    public static void Provision()
    {
        EnsureFolders();
        var catalog = AssetDatabase.LoadAssetAtPath<LocationCatalog>(CatalogPath);
        var assets = AssetDatabase.LoadAssetAtPath<LocationAssets>(DuanQuarryAssetsPath);
        var isNewCatalog = catalog == null;
        var isNewAssets = assets == null;
        var drops = AssetDatabase.LoadAssetAtPath<QuarryDropTable>(DuanQuarryDropsPath);

        if (assets == null)
        {
            assets = ScriptableObject.CreateInstance<LocationAssets>();
            AssetDatabase.CreateAsset(assets, DuanQuarryAssetsPath);
        }

        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<LocationCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        if (drops == null)
        {
            drops = ScriptableObject.CreateInstance<QuarryDropTable>();
            AssetDatabase.CreateAsset(drops, DuanQuarryDropsPath);
        }
        if (drops.Quantities.Count == 0 || drops.RawStones.Count == 0 || drops.Grades.Count == 0)
        {
            drops.Configure(
                new[]
                {
                    new QuarryDropQuantityEntry { Count = 1, Weight = 80 },
                    new QuarryDropQuantityEntry { Count = 2, Weight = 20 }
                },
                new[]
                {
                    new QuarryRawStoneDropEntry
                    {
                        RawStoneContentId = "raw-stone.material.duan.rectangle",
                        ShapeId = "shape.rectangle",
                        MaterialId = "material.duan",
                        Weight = 50
                    },
                    new QuarryRawStoneDropEntry
                    {
                        RawStoneContentId = "raw-stone.material.duan.bar",
                        ShapeId = "shape.bar",
                        MaterialId = "material.duan",
                        Weight = 50
                    }
                },
                new[]
                {
                    new QuarryGradeDropEntry { GradeId = "grade.common", BaseScore = 12, Weight = 50 },
                    new QuarryGradeDropEntry { GradeId = "grade.fine", BaseScore = 14, Weight = 30 },
                    new QuarryGradeDropEntry { GradeId = "grade.superior", BaseScore = 16, Weight = 14 },
                    new QuarryGradeDropEntry { GradeId = "grade.rare", BaseScore = 18, Weight = 5 },
                    new QuarryGradeDropEntry { GradeId = "grade.supreme", BaseScore = 20, Weight = 1 }
                });
            EditorUtility.SetDirty(drops);
        }

        var intendedBackground = RequireSprite(DuanQuarryBackgroundPath);
        var intendedStone = RequireSprite(DuanQuarryStonePath);
        if (isNewAssets || string.IsNullOrWhiteSpace(assets.LocationId) ||
            assets.Background != intendedBackground || assets.Stone != intendedStone)
        {
            assets.Configure(
                "location.duan-quarry",
                intendedBackground,
                intendedStone);
            EditorUtility.SetDirty(assets);
        }

        var intendedOverview = RequireSprite(MapOverviewPath);
        if (isNewCatalog || catalog.MapOverview != intendedOverview || catalog.Locations.Count == 0 ||
            catalog.Locations.Any(entry => entry == null || entry.DropTable == null))
        {
            catalog.Configure(
                "map.zhaoqing",
                intendedOverview,
                new[]
                {
                    new LocationCatalogEntry(
                        "location.duan-quarry",
                        "端溪采石场",
                        "已开放的端石采集地点。",
                        "material.duan",
                        "端石",
                        1,
                        true,
                        string.Empty,
                        RequireSprite(DuanQuarryIconPath),
                        new Vector2(.785f, .389f),
                        assets,
                        drops)
                }, new Rect(.08f, .13f, .84f, .72f));
            EditorUtility.SetDirty(catalog);
        }
        else if (catalog.MapContentNormalizedRect.width <= 0f || catalog.MapContentNormalizedRect.height <= 0f)
        {
            catalog.ConfigureMapPresentation(intendedOverview, new Rect(.08f, .13f, .84f, .72f));
            EditorUtility.SetDirty(catalog);
        }
        else if (catalog.MapContentNormalizedRect != new Rect(.08f, .13f, .84f, .72f))
        {
            catalog.ConfigureMapPresentation(intendedOverview, new Rect(.08f, .13f, .84f, .72f));
            EditorUtility.SetDirty(catalog);
        }

        if (catalog.TryGetLocation("location.duan-quarry", out var duanEntry))
        {
            var intendedIcon = RequireSprite(DuanQuarryIconPath);
            if (duanEntry.MapPin != intendedIcon)
            {
                duanEntry.ConfigureMapMarker(intendedIcon, duanEntry.NormalizedMapPosition);
                EditorUtility.SetDirty(catalog);
            }
        }

        var errors = catalog.ValidateCatalog();
        if (errors.Count > 0)
        {
            throw new InvalidOperationException("LocationCatalog 配置无效：\n- " + string.Join("\n- ", errors));
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"LocationCatalog ready: {CatalogPath}", catalog);
    }

    public static void ProvisionForBatchMode() => Provision();

    private static Sprite RequireSprite(string path)
    {
        var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (sprite == null)
        {
            throw new InvalidOperationException($"地点初始配置缺少现有 Sprite：{path}");
        }

        return sprite;
    }

    private static void EnsureFolders()
    {
        EnsureFolder("Assets", "GameContent");
        EnsureFolder("Assets/GameContent", "Art");
        EnsureFolder("Assets/GameContent/Art", "Locations");
        EnsureFolder(LocationRoot, "Maps");
        EnsureFolder(LocationRoot + "/Maps", "map.zhaoqing");
        EnsureFolder(LocationRoot, "Icons");
        EnsureFolder(LocationRoot, "Sites");
        EnsureFolder(LocationRoot + "/Sites", "location.duan-quarry");
    }

    private static void EnsureFolder(string parent, string name)
    {
        var path = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, name);
    }
}
}
#endif

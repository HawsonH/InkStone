using InkStone.GameContent.Art;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Warehouse.Contracts;
using UnityEngine;

namespace InkStone.SceneModules.Warehouse
{
public static class WarehouseItemVisualResolver
{
    public static Sprite Resolve(IArtSpriteCatalog catalog, WarehouseItemSnapshot item)
    {
        if (catalog == null || item?.SourceStone == null) return null;
        var rawStoneId = item.SourceStone.RawStoneContentId;
        return item.Kind switch
        {
            WarehouseItemKind.Stone => ResolveWithFallback(catalog, ArtAssetKey.RawStone(rawStoneId)),
            WarehouseItemKind.InProgressInkstone => ResolveInProgress(catalog, rawStoneId, item.DesignId, item.CurrentStep.Value),
            WarehouseItemKind.FinishedInkstone => ResolveWithFallback(catalog, ArtAssetKey.Finished(rawStoneId, item.DesignId, FinishedSpriteRole.Thumbnail)),
            _ => null
        };
    }

    private static Sprite ResolveInProgress(IArtSpriteCatalog catalog, string rawStoneId, string designId, ProductionStep step)
    {
        var exact = step switch
        {
            ProductionStep.Design => ArtAssetKey.Draft(rawStoneId, designId, DraftSpriteRole.Thumbnail),
            ProductionStep.Carving => ArtAssetKey.ProcessFrame(rawStoneId, designId, ProcessVisualStage.Carving, 1),
            ProductionStep.Polishing => ArtAssetKey.ProcessFrame(rawStoneId, designId, ProcessVisualStage.Polishing, 1),
            ProductionStep.Waxing => ArtAssetKey.ProcessFrame(rawStoneId, designId, ProcessVisualStage.Waxing, 1),
            ProductionStep.Settlement => ArtAssetKey.Finished(rawStoneId, designId, FinishedSpriteRole.Thumbnail),
            _ => default
        };
        if (catalog.TryGetExact(exact, out var sprite)) return sprite;
        if (step == ProductionStep.Design) return ResolveWithFallback(catalog, ArtAssetKey.RawStone(rawStoneId));
        if (step == ProductionStep.Settlement) return ResolveWithFallback(catalog, exact);
        return catalog.TryResolve(exact, out sprite) ? sprite : null;
    }

    private static Sprite ResolveWithFallback(IArtSpriteCatalog catalog, ArtAssetKey key) =>
        catalog.TryResolve(key, out var sprite) ? sprite : null;
}
}
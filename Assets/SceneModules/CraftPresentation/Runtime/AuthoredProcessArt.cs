using System;
using System.Collections.Generic;
using InkStone.GameContent.Art;
using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
    /// <summary>统一验证由原石与设计唯一确定的编号工序美术和雕刻走线。</summary>
    public static class AuthoredProcessArt
    {
        public static bool TryGetSequence(
            IArtSpriteCatalog catalog,
            string rawStoneContentId,
            string designId,
            ProcessVisualStage stage,
            out IReadOnlyList<Sprite> frames,
            out string error)
        {
            frames = Array.Empty<Sprite>();
            if (catalog == null)
            {
                error = "美术目录未绑定。";
                return false;
            }
            if (!catalog.TryGetProcessFramesExact(rawStoneContentId, designId, stage, out frames, out var sequenceError))
            {
                error = Context(rawStoneContentId, designId, stage, sequenceError);
                return false;
            }
            if (frames.Count < 2)
            {
                error = Context(rawStoneContentId, designId, stage, "至少需要两张编号原图。");
                return false;
            }

            var expectedSize = new Vector2Int(Mathf.RoundToInt(frames[0].rect.width), Mathf.RoundToInt(frames[0].rect.height));
            for (var index = 0; index < frames.Count; index++)
            {
                var frame = frames[index];
                if (frame == null)
                {
                    error = Context(rawStoneContentId, designId, stage, $"第 {index + 1:D3} 张 Sprite 为空。");
                    return false;
                }
                var size = new Vector2Int(Mathf.RoundToInt(frame.rect.width), Mathf.RoundToInt(frame.rect.height));
                if (size != expectedSize)
                {
                    error = Context(rawStoneContentId, designId, stage,
                        $"第 {index + 1:D3} 张尺寸 {size.x}x{size.y} 与首帧 {expectedSize.x}x{expectedSize.y} 不一致。");
                    return false;
                }
            }

            error = null;
            return true;
        }

        public static bool TryValidateCarving(
            IArtSpriteCatalog catalog,
            CarvingPathLibrary pathLibrary,
            string rawStoneContentId,
            string designId,
            out IReadOnlyList<Sprite> frames,
            out string error)
        {
            if (!TryGetSequence(catalog, rawStoneContentId, designId, ProcessVisualStage.Carving, out frames, out error))
                return false;
            if (pathLibrary == null)
            {
                error = "雕刻走线目录未绑定。";
                return false;
            }
            if (!TryGetRequiredSprite(catalog, ArtAssetKey.Draft(rawStoneContentId, designId, DraftSpriteRole.Main), out error))
                return false;
            for (var transition = 0; transition < frames.Count; transition++)
            {
                if (!pathLibrary.TryGetExact(rawStoneContentId, designId, transition, out var path, out error))
                    return false;
                if (!path.TryValidate(rawStoneContentId, designId, transition, true, out error))
                {
                    error = Context(rawStoneContentId, designId, ProcessVisualStage.Carving, error);
                    return false;
                }
            }
            error = null;
            return true;
        }

        public static bool TryValidateDesignPackage(
            IArtSpriteCatalog catalog,
            CarvingPathLibrary pathLibrary,
            string rawStoneContentId,
            string designId,
            out string error)
        {
            if (!TryGetRequiredSprite(catalog, ArtAssetKey.Draft(rawStoneContentId, designId, DraftSpriteRole.Main), out error) ||
                !TryGetRequiredSprite(catalog, ArtAssetKey.Draft(rawStoneContentId, designId, DraftSpriteRole.Thumbnail), out error) ||
                !TryGetRequiredSprite(catalog, ArtAssetKey.Finished(rawStoneContentId, designId, FinishedSpriteRole.Main), out error) ||
                !TryGetRequiredSprite(catalog, ArtAssetKey.Finished(rawStoneContentId, designId, FinishedSpriteRole.Thumbnail), out error))
                return false;

            if (!TryValidateCarving(catalog, pathLibrary, rawStoneContentId, designId, out _, out error) ||
                !TryGetSequence(catalog, rawStoneContentId, designId, ProcessVisualStage.Polishing, out _, out error) ||
                !TryGetSequence(catalog, rawStoneContentId, designId, ProcessVisualStage.Waxing, out _, out error))
                return false;

            error = null;
            return true;
        }

        private static bool TryGetRequiredSprite(IArtSpriteCatalog catalog, ArtAssetKey key, out string error)
        {
            if (catalog == null || !catalog.TryGetExact(key, out var sprite) || sprite == null)
            {
                error = "缺少精确美术映射：" + key.Value;
                return false;
            }
            error = null;
            return true;
        }

        private static string Context(string rawStoneContentId, string designId, ProcessVisualStage stage, string detail) =>
            $"{rawStoneContentId} / {designId} / {stage}: {detail}";
    }
}

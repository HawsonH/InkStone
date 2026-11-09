using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Quarry
{
    /// <summary>将本轮实际入库的未鉴别原石，以对应数量的掉落物展示在矿石原位置。</summary>
    public sealed class MiningRawStoneDropPresenter : MonoBehaviour
    {
        [SerializeField] Sprite rawStoneSprite;
        [SerializeField] float itemWorldSize = 0.68f;
        [SerializeField] float popHeight = 0.85f;
        [SerializeField] float displayDuration = 1.15f;
        [SerializeField] int sortingOrder = 30;

        public float DisplayDuration => displayDuration;

        public IEnumerator ShowDrops(Vector3 origin, int count)
        {
            if (!TryBeginDrops(origin, count, out var playback))
                yield break;

            var elapsed = 0f;
            while (elapsed < playback.duration)
            {
                elapsed += Time.deltaTime;
                TickDrops(playback, elapsed);
                yield return null;
            }

            EndDrops(playback);
        }

        public bool TryBeginDrops(Vector3 origin, int count, out DropPlayback playback)
        {
            playback = default;
            if (count <= 0)
                return false;

            var sprite = ResolveSprite();
            if (sprite == null)
                return false;

            playback = new DropPlayback
            {
                drops = CreateDrops(origin, sprite, Mathf.Clamp(count, 1, 3)),
                duration = displayDuration
            };
            TickDrops(playback, 0f);
            return true;
        }

        public bool TryBeginDrops(Vector3 origin, IReadOnlyList<Sprite> sprites, out DropPlayback playback)
        {
            playback = default;
            if (sprites == null || sprites.Count == 0) return false;
            var valid = new List<Sprite>(sprites.Count);
            foreach (var sprite in sprites)
                if (sprite != null) valid.Add(sprite);
            if (valid.Count == 0) return false;

            playback = new DropPlayback
            {
                drops = CreateDrops(origin, valid),
                duration = displayDuration
            };
            TickDrops(playback, 0f);
            return true;
        }

        public void TickDrops(DropPlayback playback, float elapsed)
        {
            if (playback.drops == null || playback.drops.Count == 0)
                return;

            var t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, playback.duration));
            for (var i = 0; i < playback.drops.Count; i++)
                AnimateDrop(playback.drops[i], t);
        }

        public void EndDrops(DropPlayback playback)
        {
            if (playback.drops == null)
                return;

            for (var i = 0; i < playback.drops.Count; i++)
            {
                if (playback.drops[i].renderer != null)
                    Destroy(playback.drops[i].renderer.gameObject);
            }
        }

        Sprite ResolveSprite()
        {
            if (rawStoneSprite != null)
                return rawStoneSprite;
            return Resources.Load<Sprite>("HandmakeInkstone/Inventory/Temp/unidentified_raw_stone");
        }

        List<Drop> CreateDrops(Vector3 origin, Sprite sprite, int count)
        {
            var drops = new List<Drop>(count);
            for (var i = 0; i < count; i++)
            {
                var item = new GameObject("RawStoneDrop_" + (i + 1), typeof(SpriteRenderer));
                var renderer = item.GetComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = sortingOrder + i;
                HandmakeSpriteUtil.EnsureUnlit(renderer);
                var angle = count == 1 ? 0f : Mathf.Lerp(-0.75f, 0.75f, i / (float)(count - 1));
                var spread = count == 1 ? 0f : 0.68f;
                var target = origin + new Vector3(Mathf.Sin(angle) * spread, -0.42f - Mathf.Abs(angle) * 0.12f, -0.1f);
                var scale = itemWorldSize / Mathf.Max(0.001f, sprite.bounds.size.x);
                item.transform.position = origin;
                item.transform.localScale = Vector3.one * scale * 0.35f;
                drops.Add(new Drop { renderer = renderer, start = origin, target = target, angle = angle, scale = scale });
            }
            return drops;
        }

        List<Drop> CreateDrops(Vector3 origin, IReadOnlyList<Sprite> sprites)
        {
            var drops = new List<Drop>(sprites.Count);
            for (var i = 0; i < sprites.Count; i++)
            {
                var sprite = sprites[i];
                var item = new GameObject("RawStoneDrop_" + (i + 1), typeof(SpriteRenderer));
                var renderer = item.GetComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = sortingOrder + i;
                HandmakeSpriteUtil.EnsureUnlit(renderer);
                var ratio = sprites.Count == 1 ? .5f : i / (float)(sprites.Count - 1);
                var angle = sprites.Count == 1 ? 0f : Mathf.Lerp(-.75f, .75f, ratio);
                var target = origin + new Vector3(
                    Mathf.Sin(angle) * .68f,
                    -.42f - Mathf.Abs(angle) * .12f,
                    -.1f);
                var scale = itemWorldSize / Mathf.Max(.001f, sprite.bounds.size.x);
                item.transform.position = origin;
                item.transform.localScale = Vector3.one * scale * .35f;
                drops.Add(new Drop { renderer = renderer, start = origin, target = target, angle = angle, scale = scale });
            }
            return drops;
        }

        void AnimateDrop(Drop drop, float t)
        {
            if (drop.renderer == null)
                return;

            var travel = Mathf.Clamp01(t / 0.68f);
            var position = Vector3.Lerp(drop.start, drop.target, travel);
            position.y += Mathf.Sin(travel * Mathf.PI) * popHeight;
            drop.renderer.transform.position = position;
            drop.renderer.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, drop.angle * 24f, travel));
            var appear = Mathf.Clamp01(t / 0.05f);
            var settle = 1f + Mathf.Sin(Mathf.Clamp01(t / 0.3f) * Mathf.PI) * 0.16f;
            drop.renderer.transform.localScale = Vector3.one * (drop.scale * appear * settle);
            var color = Color.white;
            color.a = t > 0.86f ? Mathf.InverseLerp(1f, 0.86f, t) : 1f;
            drop.renderer.color = color;
        }

        public struct DropPlayback
        {
            public List<Drop> drops;
            public float duration;
        }

        public struct Drop
        {
            public SpriteRenderer renderer;
            public Vector3 start;
            public Vector3 target;
            public float angle;
            public float scale;
        }
    }
}

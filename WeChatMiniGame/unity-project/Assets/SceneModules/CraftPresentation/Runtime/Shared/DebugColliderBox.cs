using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
  /// <summary>
  /// 测试用：用有色填充块 + BoxCollider2D 代替贴图，便于看碰撞范围。
  /// </summary>
  [ExecuteAlways]
  public sealed class DebugColliderBox : MonoBehaviour
  {
    [SerializeField] SpriteRenderer fillRenderer;
    [SerializeField] BoxCollider2D boxCollider;
    [SerializeField] Color fillColor = new Color(0.2f, 0.85f, 0.45f, 0.55f);
    [SerializeField] Vector2 size = new Vector2(1.6f, 1.6f);
    [SerializeField] int sortingOrder = 5;

    public BoxCollider2D Box => boxCollider;
    public Vector2 Size => size;

    public void Configure(Vector2 worldSize, Color color, int order)
    {
      size = worldSize;
      fillColor = color;
      sortingOrder = order;
      EnsureParts();
      Apply();
    }

    void OnEnable()
    {
      EnsureParts();
      Apply();
    }

    void OnValidate()
    {
      EnsureParts();
      Apply();
    }

    void EnsureParts()
    {
      if (fillRenderer == null)
        fillRenderer = GetComponent<SpriteRenderer>();
      if (fillRenderer == null)
        fillRenderer = gameObject.AddComponent<SpriteRenderer>();

      if (boxCollider == null)
        boxCollider = GetComponent<BoxCollider2D>();
      if (boxCollider == null)
        boxCollider = gameObject.AddComponent<BoxCollider2D>();
    }

    void Apply()
    {
      if (fillRenderer != null)
      {
        fillRenderer.sprite = RuntimeWhiteSprite.Get();
        fillRenderer.color = fillColor;
        fillRenderer.sortingOrder = sortingOrder;
        HandmakeSpriteUtil.EnsureUnlit(fillRenderer);
        var spriteSize = fillRenderer.sprite.bounds.size;
        fillRenderer.transform.localScale = new Vector3(
          size.x / Mathf.Max(spriteSize.x, 0.001f),
          size.y / Mathf.Max(spriteSize.y, 0.001f),
          1f);
      }

      if (boxCollider != null)
      {
        boxCollider.isTrigger = true;
        // size is in local units of the transform; keep collider size 1x1 in sprite local
        // and rely on transform scale from fillRenderer
        if (fillRenderer != null)
        {
          var spriteSize = fillRenderer.sprite != null
            ? (Vector2)fillRenderer.sprite.bounds.size
            : Vector2.one;
          boxCollider.size = spriteSize;
          boxCollider.offset = Vector2.zero;
        }
        else
        {
          boxCollider.size = size;
        }
      }
    }
  }
}

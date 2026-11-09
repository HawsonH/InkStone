using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
  /// <summary>
  /// 上蜡场景 Sprite 加载与渲染辅助。
  /// </summary>
  public static class HandmakeSpriteUtil
  {
    const string UnlitMaterialPath = "Assets/SceneModules/CraftPresentation/Art/Materials/HandmakeSpriteUnlit.mat";
    static Material _unlitMaterial;

    public static void EnsureUnlit(SpriteRenderer renderer)
    {
      if (renderer == null)
        return;

        if (_unlitMaterial == null || !IsUsable(_unlitMaterial))
      {
#if UNITY_EDITOR
        _unlitMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
#endif
        if (!IsUsable(_unlitMaterial))
        {
          var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
            ?? Shader.Find("Sprites/Default");
          if (shader != null)
            _unlitMaterial = new Material(shader);
        }
      }

      if (_unlitMaterial != null)
        renderer.sharedMaterial = _unlitMaterial;
      renderer.color = Color.white;
    }

    static bool IsUsable(Material material)
    {
      if (material == null || material.shader == null)
        return false;

      return material.shader != Shader.Find("Hidden/InternalErrorShader") && material.shader.isSupported;
    }

    public static void ScaleToWorldSize(SpriteRenderer renderer, float worldWidth, float worldHeight)
    {
      if (renderer == null || renderer.sprite == null)
        return;

      var size = renderer.sprite.bounds.size;
      if (size.x <= 0f || size.y <= 0f)
        return;

      renderer.transform.localScale = new Vector3(
        worldWidth / size.x,
        worldHeight / size.y,
        1f);
    }

    /// <summary>
    /// Centers a world-space sprite on the camera viewport and scales it to cover every edge.
    /// The final bounds alignment is important for sprites with a non-centred pivot.
    /// </summary>
    public static void ScaleToCoverCamera(
      SpriteRenderer renderer,
      Camera cam,
      float overscan = 1.02f)
    {
      if (renderer == null || renderer.sprite == null || cam == null || !cam.orthographic)
        return;

      var spriteSize = renderer.sprite.bounds.size;
      if (spriteSize.x <= 0f || spriteSize.y <= 0f)
        return;

      var distance = Vector3.Dot(renderer.bounds.center - cam.transform.position, cam.transform.forward);
      if (distance <= 0f)
        distance = Mathf.Max(cam.nearClipPlane, 0.01f);

      var viewportMinimum = cam.ViewportToWorldPoint(new Vector3(0f, 0f, distance));
      var viewportMaximum = cam.ViewportToWorldPoint(new Vector3(1f, 1f, distance));
      var visibleWidth = Mathf.Abs(viewportMaximum.x - viewportMinimum.x);
      var visibleHeight = Mathf.Abs(viewportMaximum.y - viewportMinimum.y);
      var scale = Mathf.Max(visibleWidth / spriteSize.x, visibleHeight / spriteSize.y) *
                  Mathf.Max(1f, overscan);
      renderer.transform.localScale = new Vector3(scale, scale, 1f);

      var viewportCenter = cam.ViewportToWorldPoint(new Vector3(.5f, .5f, distance));
      renderer.transform.position += viewportCenter - renderer.bounds.center;
    }
  }
}

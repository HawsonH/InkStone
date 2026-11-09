namespace InkStone.SceneModules.CraftPresentation
{
  /// <summary>
  /// 手工砚流程测试开关。开启后 Boot 锁定进选料，并用碰撞框替代贴图。
  /// </summary>
  public static class HandmakeTestMode
  {
    public const bool Enabled = false;
    public const string LockedSceneName = "MaterialSelection";
  }
}

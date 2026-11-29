#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.GameSystems.GameFlow.Unity.Editor
{
public static class SettingsOverlayEntryPrefabBuilder
{
    public const string PrefabPath = "Assets/GameSystems/GameFlow/Unity/Resources/SettingsOverlayButton.prefab";
    private const string GearPath = "Assets/SceneModules/Settings/Art/Resources/Settings/icon_settings_gear.png";

    [MenuItem("InkStone/Build Settings Overlay Entry Prefab")]
    public static void Build()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath)!);
        var owner = new GameObject(
            "SettingsOverlayButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button),
            typeof(SettingsOverlayButton));
        var rect = owner.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(192f, 192f);
        var image = owner.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(GearPath);
        image.color = Color.white;
        image.raycastTarget = true;
        var button = owner.GetComponent<Button>();
        button.targetGraphic = image;
        var binding = owner.GetComponent<SettingsOverlayButton>();
        var serialized = new SerializedObject(binding);
        serialized.FindProperty("button").objectReferenceValue = button;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(owner, PrefabPath);
        Object.DestroyImmediate(owner);
        AssetDatabase.SaveAssets();
    }

    public static void BuildFromCommandLine() => Build();
}
}
#endif

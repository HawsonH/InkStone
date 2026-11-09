#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using InkStone.GameContent.Art;
using InkStone.GameContent.Art.Editor;
using InkStone.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkStone.SceneModules.Map.Editor
{

public static class MapSceneAssetBuilder
{
    private const string BootstrapScenePath = "Assets/Bootstrap/Scenes/Bootstrap.unity";
    private static readonly string[] ExistingScenePaths =
    {
        BootstrapScenePath,
        "Assets/SceneModules/Quarry/Scenes/Quarry.unity",
        "Assets/SceneModules/Design/Scenes/Design.unity",
        "Assets/SceneModules/Carving/Scenes/Carving.unity",
        "Assets/SceneModules/Settlement/Scenes/Settlement.unity",
        "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity"
    };

    public const string ScenePath = "Assets/SceneModules/Map/Scenes/Map.unity";
    private const string MarkerPrefabPath = "Assets/SceneModules/Map/Prefabs/MapLocationMarkerView.prefab";
    private const string NotesPanelPath = "Assets/SceneModules/Map/Art/map_notes_panel_v04.png";
    private const string ReturnButtonPath = "Assets/SceneModules/Map/Art/button_return_v04.png";
    private const string EnterButtonPath = "Assets/SceneModules/Map/Art/button_enter_v04.png";

    [MenuItem("InkStone/Repair/Map Location Presentation")]
    public static void Repair()
    {
        if (InkStone.Shared.UI.UiMigrationGuard.ValidateIfMigrated(ScenePath)) return;
        LocationCatalogAssetBuilder.Provision();
        var catalog = AssetDatabase.LoadAssetAtPath<LocationCatalog>(LocationCatalogAssetBuilder.CatalogPath);
        if (catalog == null) throw new InvalidOperationException("LocationCatalog provisioning failed.");

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = scene.GetRootGameObjects()
            .SelectMany(owner => owner.GetComponentsInChildren<MapSceneRoot>(true))
            .SingleOrDefault();
        if (root == null) throw new InvalidOperationException("MapSceneRoot is missing from the authored Map scene.");

        var overview = SimplifyMapPaper(scene, catalog);
        ApplyV04StaticControls(scene, overview);
        var markerContainer = EnsureMarkerContainer(overview.rectTransform);
        var prefab = EnsureMarkerPrefab();
        var authoredMarker = EnsureAuthoredMarker(markerContainer, prefab, catalog);
        RemoveLegacyRegionButtons(scene);

        var serializedRoot = new SerializedObject(root);
        AssignIfMissing(serializedRoot, "locationCatalog", catalog);
        AssignIfMissing(serializedRoot, "mapOverviewImage", overview);
        AssignIfMissing(serializedRoot, "mapMarkerContainer", markerContainer);
        AssignIfMissing(serializedRoot, "mapLocationMarkerPrefab", prefab);
        SetObjectArray(serializedRoot, "authoredLocationMarkers", authoredMarker);
        ClearArray(serializedRoot, "legacyRegionButtons");
        ClearArray(serializedRoot, "legacyRegionMarks");
        serializedRoot.ApplyModifiedPropertiesWithoutUndo();

        InkStone.Shared.Editor.AuthoredUiControlArt.Apply(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Map paper and location marker references repaired without rebuilding authored layout.", root);
    }

    [MenuItem("InkStone/Build Map Scene")]
    public static void Build() => Repair();

    public static void RepairForLegacyPresentation() => Repair();

    private static Image SimplifyMapPaper(Scene scene, LocationCatalog catalog)
    {
        var overviewOwner = FindInScene(scene, "InkBackground");
        if (overviewOwner == null) overviewOwner = FindInScene(scene, "MapPaper");
        var overview = overviewOwner?.GetComponent<Image>();
        if (overview == null) throw new InvalidOperationException("Map scene is missing the overview Image.");

        var obsoletePaper = FindInScene(scene, "MapPaper");
        if (obsoletePaper != null && obsoletePaper != overviewOwner)
        {
            UnityEngine.Object.DestroyImmediate(obsoletePaper);
        }

        overviewOwner.name = "MapPaper";
        overview.sprite = catalog.MapOverview;
        overview.color = Color.white;
        overview.preserveAspect = true;
        overview.raycastTarget = false;
        overview.rectTransform.anchorMin = Vector2.zero;
        overview.rectTransform.anchorMax = Vector2.one;
        overview.rectTransform.offsetMin = Vector2.zero;
        overview.rectTransform.offsetMax = Vector2.zero;

        var markerContainer = overviewOwner.transform.Find("LocationMarkerContainer");
        for (var index = overviewOwner.transform.childCount - 1; index >= 0; index--)
        {
            var child = overviewOwner.transform.GetChild(index);
            if (child == markerContainer) continue;
            UnityEngine.Object.DestroyImmediate(child.gameObject);
        }

        RemoveMapDecoration(scene);
        return overview;
    }

    private static void ApplyV04StaticControls(Scene scene, Image overview)
    {
        ConfigureSprite(NotesPanelPath, new Vector4(116f, 116f, 116f, 116f));
        ConfigureSprite(ReturnButtonPath, Vector4.zero);
        ConfigureSprite(EnterButtonPath, Vector4.zero);

        var description = FindInScene(scene, "MapDescriptionPanel");
        if (description != null)
        {
            var image = description.GetComponent<Image>() ?? description.AddComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(NotesPanelPath);
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0f);
            rect.pivot = new Vector2(.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 268f);
            rect.sizeDelta = new Vector2(920f, 370f);
        }

        ApplyButtonArtwork(FindInScene(scene, "ReturnButton"), ReturnButtonPath,
            new Vector2(.22f, .085f), new Vector2(260f, 108f));
        ApplyButtonArtwork(FindInScene(scene, "OpenMinesButton"), EnterButtonPath,
            new Vector2(.78f, .085f), new Vector2(260f, 108f));

        // Keep labels separate from the source images and consistently readable.
        foreach (var label in overview.GetComponentsInParent<Canvas>(true)[0]
                     .GetComponentsInChildren<Text>(true))
        {
            if (label.name == "MapDescriptionText" || label.name == "MapStatusText")
            {
                label.color = new Color(.20f, .15f, .10f, 1f);
            }
        }
    }

    private static void ApplyButtonArtwork(GameObject owner, string spritePath, Vector2 anchor, Vector2 size)
    {
        if (owner == null) return;
        var image = owner.GetComponent<Image>() ?? owner.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.color = Color.white;
        var rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
        foreach (var label in owner.GetComponentsInChildren<Text>(true))
        {
            label.color = new Color(.21f, .15f, .10f, 1f);
            label.fontStyle = FontStyle.Bold;
        }
    }

    private static void ConfigureSprite(string path, Vector4 border)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 4096;
        importer.spriteBorder = border;
        importer.SaveAndReimport();
    }

    private static void RemoveMapDecoration(Scene scene)
    {
        var names = new HashSet<string>(StringComparer.Ordinal)
        {
            "TopWash", "BottomWash", "FarMountainA", "FarMountainB", "FarMountainC",
            "CinnabarSun", "River", "RiverLabel", "MapCaption", "Seal", "TitleArea"
        };
        var obsolete = scene.GetRootGameObjects()
            .SelectMany(owner => owner.GetComponentsInChildren<Transform>(true))
            .Where(transform => names.Contains(transform.name))
            .Select(transform => transform.gameObject)
            .ToArray();
        foreach (var item in obsolete) UnityEngine.Object.DestroyImmediate(item);
    }

    private static RectTransform EnsureMarkerContainer(RectTransform overview)
    {
        var existing = overview.Find("LocationMarkerContainer") as RectTransform;
        if (existing != null) return existing;

        var container = new GameObject("LocationMarkerContainer", typeof(RectTransform)).GetComponent<RectTransform>();
        container.SetParent(overview, false);
        container.anchorMin = Vector2.zero;
        container.anchorMax = Vector2.one;
        container.offsetMin = Vector2.zero;
        container.offsetMax = Vector2.zero;
        container.SetAsLastSibling();
        return container;
    }

    private static MapLocationMarkerView EnsureMarkerPrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<MapLocationMarkerView>(MarkerPrefabPath);
        var folder = Path.GetDirectoryName(MarkerPrefabPath)!.Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder("Assets/SceneModules/Map", "Prefabs");
        }

        var markerObject = existing == null
            ? new GameObject("MapLocationMarkerView", typeof(RectTransform), typeof(Image), typeof(MapLocationMarkerView))
            : PrefabUtility.LoadPrefabContents(MarkerPrefabPath);
        ConfigureMarkerPrefab(markerObject);
        PrefabUtility.SaveAsPrefabAsset(markerObject, MarkerPrefabPath);
        if (existing == null) UnityEngine.Object.DestroyImmediate(markerObject);
        else PrefabUtility.UnloadPrefabContents(markerObject);
        return AssetDatabase.LoadAssetAtPath<MapLocationMarkerView>(MarkerPrefabPath);
    }

    private static void ConfigureMarkerPrefab(GameObject markerObject)
    {
        markerObject.name = "MapLocationMarkerView";
        var rect = markerObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(34f, 34f);

        foreach (var component in markerObject.GetComponents<Button>()) UnityEngine.Object.DestroyImmediate(component);
        foreach (var component in markerObject.GetComponents<Outline>()) UnityEngine.Object.DestroyImmediate(component);
        for (var index = markerObject.transform.childCount - 1; index >= 0; index--)
        {
            UnityEngine.Object.DestroyImmediate(markerObject.transform.GetChild(index).gameObject);
        }

        var anchor = markerObject.GetComponent<Image>() ?? markerObject.AddComponent<Image>();
        anchor.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        anchor.type = Image.Type.Simple;
        anchor.preserveAspect = true;
        anchor.raycastTarget = false;
        anchor.color = new Color(.82f, .25f, .13f, 1f);

        var iconOwner = new GameObject("LocationIcon", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
        iconOwner.transform.SetParent(markerObject.transform, false);
        var iconRect = iconOwner.GetComponent<RectTransform>();
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(.5f, .5f);
        iconRect.pivot = new Vector2(.5f, 0f);
        iconRect.anchoredPosition = new Vector2(0f, 18f);
        iconRect.sizeDelta = new Vector2(104f, 104f);
        var icon = iconOwner.GetComponent<Image>();
        icon.preserveAspect = true;
        icon.color = Color.white;
        var outline = iconOwner.GetComponent<Outline>();
        outline.effectColor = new Color(.95f, .66f, .42f, 1f);
        outline.effectDistance = new Vector2(3f, -3f);
        outline.enabled = false;
        var button = iconOwner.GetComponent<Button>();
        button.targetGraphic = icon;

        var view = markerObject.GetComponent<MapLocationMarkerView>();
        var serializedView = new SerializedObject(view);
        serializedView.FindProperty("_button").objectReferenceValue = button;
        serializedView.FindProperty("_anchor").objectReferenceValue = anchor;
        serializedView.FindProperty("_icon").objectReferenceValue = icon;
        serializedView.FindProperty("_selectionOutline").objectReferenceValue = outline;
        serializedView.ApplyModifiedPropertiesWithoutUndo();
    }

    private static MapLocationMarkerView EnsureAuthoredMarker(
        RectTransform container,
        MapLocationMarkerView prefab,
        LocationCatalog catalog)
    {
        if (!catalog.TryGetLocation("location.duan-quarry", out var duan))
        {
            throw new InvalidOperationException("LocationCatalog 缺少正式地点 'location.duan-quarry'。");
        }

        var marker = container.GetComponentsInChildren<MapLocationMarkerView>(true)
            .FirstOrDefault(candidate => candidate.MatchesLocation(duan.LocationId));
        if (marker == null)
        {
            marker = PrefabUtility.InstantiatePrefab(prefab, container) as MapLocationMarkerView;
            if (marker == null) throw new InvalidOperationException("无法创建地点标记 Prefab 实例。");
        }

        marker.name = $"LocationMarker.{duan.LocationId}";
        marker.gameObject.SetActive(true);
        var serializedMarker = new SerializedObject(marker);
        serializedMarker.FindProperty("_locationId").stringValue = duan.LocationId;
        serializedMarker.ApplyModifiedPropertiesWithoutUndo();
        marker.SetEditorPreview(duan.MapPin);
        return marker;
    }

    private static void RemoveLegacyRegionButtons(Scene scene)
    {
        var obsolete = scene.GetRootGameObjects()
            .SelectMany(owner => owner.GetComponentsInChildren<Transform>(true))
            .Where(transform => transform.name.EndsWith("RegionButton", StringComparison.Ordinal))
            .Select(transform => transform.gameObject)
            .ToArray();
        foreach (var marker in obsolete) UnityEngine.Object.DestroyImmediate(marker);
    }

    private static GameObject FindInScene(Scene scene, string name) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
        .Select(transform => transform.gameObject)
        .FirstOrDefault(candidate => candidate.name == name);

    private static void ClearArray(SerializedObject target, string propertyName)
    {
        var property = target.FindProperty(propertyName);
        if (property != null && property.isArray) property.ClearArray();
    }

    private static void SetObjectArray(SerializedObject target, string propertyName, params UnityEngine.Object[] values)
    {
        var property = target.FindProperty(propertyName);
        if (property == null || !property.isArray) return;
        property.arraySize = values.Length;
        for (var index = 0; index < values.Length; index++)
        {
            property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
        }
    }

    private static void AssignIfMissing(SerializedObject target, string propertyName, UnityEngine.Object value)
    {
        var property = target.FindProperty(propertyName);
        if (property != null && property.objectReferenceValue == null)
        {
            property.objectReferenceValue = value;
        }
    }

    private static GameObject CreateCanvas()
    {
        var gameObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        gameObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = gameObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        return gameObject;
    }

    private static RectTransform CreateContainer(Transform parent)
    {
        var gameObject = new GameObject("LocationsContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
        gameObject.transform.SetParent(parent, false);
        var rect = gameObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(1450, 650);
        rect.anchoredPosition = new Vector2(0, 15);
        var layout = gameObject.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 18;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        return rect;
    }

    private static MapLocationRowView CreateLocationRow(RectTransform parent)
    {
        var rowObject = new GameObject("LocationRowTemplate", typeof(RectTransform), typeof(Image), typeof(MapLocationRowView));
        rowObject.transform.SetParent(parent, false);
        rowObject.GetComponent<RectTransform>().sizeDelta = new Vector2(1400, 180);
        rowObject.GetComponent<Image>().color = new Color(0.15f, 0.17f, 0.19f, 1f);
        var name = CreateText(rowObject.transform, "LocationNameText", "Location", new Vector2(-285, 55), new Vector2(750, 45), 30, FontStyle.Bold);
        var description = CreateText(rowObject.transform, "LocationDescriptionText", "Description", new Vector2(-285, 2), new Vector2(750, 58), 22, FontStyle.Normal);
        var material = CreateText(rowObject.transform, "MaterialText", "Material", new Vector2(-285, -55), new Vector2(750, 40), 24, FontStyle.Bold);
        var select = CreateButton(rowObject.transform, "SelectButton", "Select", new Vector2(490, 0), new Vector2(260, 75));
        var serializedRow = new SerializedObject(rowObject.GetComponent<MapLocationRowView>());
        serializedRow.FindProperty("_nameText").objectReferenceValue = name;
        serializedRow.FindProperty("_descriptionText").objectReferenceValue = description;
        serializedRow.FindProperty("_materialText").objectReferenceValue = material;
        serializedRow.FindProperty("_selectButton").objectReferenceValue = select;
        serializedRow.ApplyModifiedPropertiesWithoutUndo();
        rowObject.SetActive(false);
        return rowObject.GetComponent<MapLocationRowView>();
    }

    private static void EnsureBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in ExistingScenePaths)
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException($"Required existing scene is missing: {path}", path);
            }

            if (known.Add(path))
            {
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }
        }

        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void CreatePanel(Transform parent)
    {
        var gameObject = new GameObject("Background", typeof(RectTransform), typeof(Image));
        gameObject.transform.SetParent(parent, false);
        var rect = gameObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        gameObject.GetComponent<Image>().color = new Color(0.07f, 0.10f, 0.11f, 1f);
    }

    private static Text CreateText(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, FontStyle style)
    {
        var gameObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        gameObject.transform.SetParent(parent, false);
        var rect = gameObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        var text = gameObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.color = new Color(0.93f, 0.90f, 0.82f, 1f);
        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size)
    {
        var gameObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        gameObject.transform.SetParent(parent, false);
        var rect = gameObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        var image = gameObject.GetComponent<Image>();
        image.color = new Color(0.32f, 0.24f, 0.14f, 1f);
        var button = gameObject.GetComponent<Button>();
        button.targetGraphic = image;
        var labelText = CreateText(gameObject.transform, "Label", label, Vector2.zero, size, 25, FontStyle.Bold);
        var labelRect = labelText.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        return button;
    }
}
}
#endif

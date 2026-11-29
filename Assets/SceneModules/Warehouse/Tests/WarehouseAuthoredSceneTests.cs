using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Warehouse.Tests
{
public sealed class WarehouseAuthoredSceneTests
{
    private const string ScenePath = "Assets/SceneModules/Warehouse/Scenes/Warehouse.unity";

    [Test]
    public void Scene_ContainsCenteredAuthoredThreeColumnVerticalInventory()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var canvas = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Canvas>(true))
                .Single(value => value.name == "WarehouseCanvas");
            var safeArea = canvas.transform.Find("SafeArea/PageContent");
            var panel = safeArea.Find("WarehousePanel").GetComponent<RectTransform>();
            var scroll = panel.Find("InventoryViewport").GetComponent<ScrollRect>();
            var grid = scroll.content.GetComponent<GridLayoutGroup>();

            Assert.That(panel.anchorMin, Is.EqualTo(new Vector2(.5f, .5f)));
            Assert.That(panel.anchorMax, Is.EqualTo(new Vector2(.5f, .5f)));
            Assert.That(panel.pivot, Is.EqualTo(new Vector2(.5f, .5f)));
            Assert.That(panel.anchoredPosition, Is.EqualTo(Vector2.zero));
            Assert.That(panel.rect.width, Is.LessThanOrEqualTo(1080f));
            Assert.That(scroll.vertical, Is.True);
            Assert.That(scroll.horizontal, Is.False);
            Assert.That(grid.constraint, Is.EqualTo(GridLayoutGroup.Constraint.FixedColumnCount));
            Assert.That(grid.constraintCount, Is.EqualTo(3));
            scroll.content.GetComponent<InkStone.Shared.UI.ResponsiveInventoryGrid>().Refresh();
            Assert.That(grid.cellSize.x * 3 + grid.spacing.x * 2 + grid.padding.horizontal,
                Is.EqualTo(scroll.viewport.rect.width).Within(.1f));
            Assert.That(grid.childAlignment, Is.EqualTo(TextAnchor.UpperCenter));
            Assert.That(scroll.viewport.anchorMin.x, Is.EqualTo(.5f));
            Assert.That(scroll.viewport.anchorMax.x, Is.EqualTo(.5f));
            Assert.That(scroll.viewport.anchoredPosition.x, Is.EqualTo(0f));
            Assert.That(scroll.verticalScrollbar, Is.Not.Null);
            Assert.That(scroll.verticalScrollbarVisibility, Is.EqualTo(ScrollRect.ScrollbarVisibility.AutoHide));
            Assert.That(scroll.content.GetComponentsInChildren<WarehouseItemSlotView>(true), Has.Length.EqualTo(12));
            Assert.That(scroll.content.GetComponentsInChildren<Text>(true), Is.Empty);
            Assert.That(safeArea.Find("FinishedDetailOverlay"), Is.Not.Null);
            Assert.That(safeArea.Find("FinishedDetailOverlay/DetailPanel/SaleButton"), Is.Not.Null);
            Assert.That(canvas.transform.Find("BackgroundDimmer"), Is.Null);
            Assert.That(panel.Find("TitleRule"), Is.Null);
            Assert.That(panel.Find("SelectedSummary"), Is.Null);
            Assert.That(safeArea.Find("FeedbackText"), Is.Not.Null);
            var tabs = panel.Find("CategoryTabs").GetComponent<RectTransform>();
            Assert.That(tabs.anchoredPosition.x, Is.EqualTo(0f));
            Assert.That(tabs.anchorMin.y, Is.EqualTo(1f));
            Assert.That(tabs.anchoredPosition.y, Is.LessThan(0f));
            Assert.That(tabs.Find("Category_Stone").GetComponent<RectTransform>().anchoredPosition.x, Is.LessThan(0f));
            Assert.That(tabs.Find("Category_InProgressInkstone").GetComponent<RectTransform>().anchoredPosition.x, Is.EqualTo(0f));
            Assert.That(tabs.Find("Category_FinishedInkstone").GetComponent<RectTransform>().anchoredPosition.x, Is.GreaterThan(0f));
            foreach (var name in new[] { "Category_Stone", "Category_InProgressInkstone", "Category_FinishedInkstone" })
            {
                var tab = tabs.Find(name);
                Assert.That(tab.Find("CategoryIcon").GetComponent<Image>().sprite, Is.Not.Null);
                Assert.That(tab.Find("Count").GetComponent<Text>(), Is.Not.Null);
                Assert.That(tab.GetComponent<Button>().targetGraphic, Is.SameAs(tab.Find("CategoryIcon").GetComponent<Image>()));
            }
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void Scene_HasNoMissingScriptsAndRootReferencesAreAssigned()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var roots = scene.GetRootGameObjects();
            Assert.That(
                roots.Sum(root => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root)),
                Is.Zero);

            var root = roots.SelectMany(value => value.GetComponentsInChildren<WarehouseSceneRoot>(true)).Single();
            var serialized = new SerializedObject(root);
            Assert.That(serialized.FindProperty("warehouseCanvas").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("inventoryScrollRect").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("inventoryContent").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("slotPrefab").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("slotViews").arraySize, Is.EqualTo(12));
            Assert.That(serialized.FindProperty("feedbackText").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("finishedDetailView").objectReferenceValue, Is.Not.Null);
            var detail = serialized.FindProperty("finishedDetailView").objectReferenceValue as WarehouseFinishedDetailView;
            var detailSerialized = new SerializedObject(detail);
            Assert.That(detailSerialized.FindProperty("saleButton").objectReferenceValue, Is.Not.Null);
            Assert.That(detailSerialized.FindProperty("saleButtonText").objectReferenceValue, Is.Not.Null);
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    [TestCase("Assets/SceneModules/Warehouse/Art/UIv04/warehouse_v04_panel.png")]
    [TestCase("Assets/SceneModules/Warehouse/Art/UIv04/warehouse_v04_slot.png")]
    public void ScalableFrames_HaveNineSliceBorders(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        Assert.That(importer, Is.Not.Null);
        Assert.That(importer.spriteBorder, Is.Not.EqualTo(Vector4.zero));
    }
}
}

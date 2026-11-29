using System.Linq;
using System.IO;
using InkStone.SceneModules.Home.Editor;
using InkStone.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Home.Tests
{
public sealed class HomeAuthoredLayoutTests
{
    private const string ScenePath = "Assets/SceneModules/Home/Scenes/Home.unity";

    [Test]
    public void StaminaPurchase_HasStaticRaycastableButtonAndDialog()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = scene.GetRootGameObjects().SelectMany(owner => owner.GetComponentsInChildren<HomeSceneRoot>(true)).Single();
        var serialized = new SerializedObject(root);
        var button = serialized.FindProperty("staminaButton").objectReferenceValue as Button;
        var dialog = serialized.FindProperty("staminaPurchaseDialog").objectReferenceValue as StaminaPurchaseConfirmationView;
        Assert.That(button, Is.Not.Null);
        Assert.That(button.targetGraphic, Is.SameAs(button.GetComponent<Image>()));
        Assert.That(button.image.raycastTarget, Is.True);
        Assert.That(button.GetComponentsInChildren<Graphic>(true).Where(graphic => graphic != button.image)
            .All(graphic => !graphic.raycastTarget), Is.True);
        Assert.That(dialog, Is.Not.Null);
        Assert.That(dialog.gameObject.activeSelf, Is.False);
    }

    [Test]
    public void DailyBuilder_PreservesAuthoredTransformsAndIsIdempotent()
    {
        var before = File.ReadAllBytes(ScenePath);
        HomeSceneAssetBuilder.Build();
        HomeSceneAssetBuilder.Build();
        CollectionAssert.AreEqual(before, File.ReadAllBytes(ScenePath));
    }

    [Test]
    public void Scene_AuthorsV04SafeAreaControlsWithoutMail()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var homeCanvas = scene.GetRootGameObjects()
            .Select(owner => owner.transform)
            .Single(owner => owner.name == "HomeCanvas");
        var safeArea = homeCanvas.GetComponent<InkStone.Shared.UI.ResponsivePageLayout>().Content;
        var statusRow = safeArea.Find("TopStatusRow");
        var actionColumn = safeArea.Find("TopActionColumn");
        var bottomRow = safeArea.Find("BottomNavigationRow");

        Assert.That(statusRow.GetComponent<HorizontalLayoutGroup>(), Is.Not.Null);
        Assert.That(actionColumn.GetComponent<VerticalLayoutGroup>(), Is.Not.Null);
        Assert.That(bottomRow.GetComponent<HorizontalLayoutGroup>(), Is.Not.Null);
        Assert.That(statusRow.GetChild(0).name, Is.EqualTo("MoneyStatus"));
        Assert.That(statusRow.GetChild(1).name, Is.EqualTo("StaminaStatus"));
        Assert.That(actionColumn.GetChild(0).name, Is.EqualTo("SettingsButton"));
        Assert.That(actionColumn.GetChild(1).name, Is.EqualTo("OrderButton"));
        Assert.That(bottomRow.GetChild(0).name, Is.EqualTo("WarehouseButton"));
        Assert.That(bottomRow.GetChild(1).name, Is.EqualTo("MapButton"));
        Assert.That(bottomRow.GetChild(2).name, Is.EqualTo("WorkshopButton"));

        var workshopButton = homeCanvas.GetComponentsInChildren<Button>(true)
            .Single(button => button.name == "WorkshopButton");
        Assert.That(workshopButton.image.sprite, Is.Not.Null);
        Assert.That(workshopButton.image.sprite.name, Does.StartWith("card_workshop"));
        Assert.That(homeCanvas.GetComponentsInChildren<Button>(true)
            .Any(button => button.name == "MarketButton"), Is.False);
        Assert.That(homeCanvas.GetComponentsInChildren<Button>(true)
            .Any(button => button.name == "MailButton"), Is.False);
        Assert.That(scene.GetRootGameObjects()
            .Any(owner => owner.name == "PortraitCanvas"), Is.False);

        var statusRect = statusRow.GetComponent<RectTransform>();
        var actionRect = actionColumn.GetComponent<RectTransform>();
        var bottomRect = bottomRow.GetComponent<RectTransform>();
        Assert.That(statusRect.anchorMin, Is.EqualTo(new Vector2(.5f, 1f)));
        Assert.That(actionRect.anchorMin, Is.EqualTo(new Vector2(1f, 1f)));
        Assert.That(bottomRect.anchorMin, Is.EqualTo(new Vector2(.5f, 0f)));

        Assert.That(
            homeCanvas.Find("Background").GetComponent<Image>().sprite.name,
            Does.StartWith("home_v04_background"));
        Assert.That(
            safeArea.Find("TopStatusRow/MoneyStatus").GetComponent<Image>().sprite.name,
            Does.StartWith("status_money"));
        Assert.That(
            safeArea.Find("TopStatusRow/StaminaStatus").GetComponent<Image>().sprite.name,
            Does.StartWith("status_stamina"));
    }
}
}

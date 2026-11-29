using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Order.Tests
{
public sealed class OrderAuthoredSceneTests
{
    private const string ScenePath = "Assets/SceneModules/Order/Scenes/Order.unity";

    [Test]
    public void Scene_ContainsV04VerticalOrderCardsWithoutAcceptedOrderLayout()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = scene.GetRootGameObjects().SelectMany(owner =>
            owner.GetComponentsInChildren<OrderPageSceneRoot>(true)).Single();
        var scroll = scene.GetRootGameObjects().SelectMany(owner =>
            owner.GetComponentsInChildren<ScrollRect>(true)).Single(item => item.name == "OrdersViewport");
        var cards = scene.GetRootGameObjects().SelectMany(owner =>
            owner.GetComponentsInChildren<OrderCardView>(true)).ToArray();

        Assert.That(root, Is.Not.Null);
        Assert.That(scroll.horizontal, Is.False);
        Assert.That(scroll.vertical, Is.True);
        Assert.That(scroll.content.GetComponent<VerticalLayoutGroup>(), Is.Not.Null);
        Assert.That(cards, Has.Length.EqualTo(3));
        Assert.That(cards.All(card => card.SubmitButton != null), Is.True);
        Assert.That(cards.All(card => card.GetComponent<RectTransform>().rect.height <= 360.5f), Is.True);
        Assert.That(scroll.viewport.rect.height, Is.GreaterThanOrEqualTo(1200f));
        Assert.That(cards.All(card => card.SubmitButton.GetComponent<RectTransform>().rect.height >= 88f), Is.True);
        Assert.That(Find(scene, "ReturnButton").GetComponent<Button>(), Is.Not.Null);
        Assert.That(Find(scene, "RecordsOverlay").GetComponent<CanvasGroup>(), Is.Not.Null);
        Assert.That(Find(scene, "OrderCanvas").transform.Find("Background").GetComponent<Image>().sprite.name,
            Does.StartWith("order_v04_background"));
        Assert.That(cards.All(card => card.GetComponent<Image>().sprite.name.StartsWith("order_card")), Is.True);
        Assert.That(scene.GetRootGameObjects()
            .SelectMany(owner => owner.GetComponentsInChildren<Transform>(true))
            .Any(item => item.name is "OrderPanel" or "BackgroundDimmer" or "PageSubtitle" or "AcceptedOrders"), Is.False);
    }

    [Test]
    public void OrderCard_IsSavedAsIndependentPrefab()
    {
        var card = UnityEditor.AssetDatabase.LoadAssetAtPath<OrderCardView>(
            "Assets/SceneModules/Order/Prefabs/OrderCard.prefab");

        Assert.That(card, Is.Not.Null);
        Assert.That(card.SubmitButton, Is.Not.Null);
        Assert.That(card.GetComponent<Image>().sprite, Is.Not.Null);
        Assert.That(card.GetComponent<Image>().type, Is.EqualTo(Image.Type.Sliced));
    }

    private static GameObject Find(UnityEngine.SceneManagement.Scene scene, string name) =>
        scene.GetRootGameObjects()
            .SelectMany(owner => owner.GetComponentsInChildren<Transform>(true))
            .Single(item => item.name == name)
            .gameObject;
}
}

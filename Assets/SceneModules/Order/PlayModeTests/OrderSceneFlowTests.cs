using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Order.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace InkStone.SceneModules.Order.PlayModeTests
{
public sealed class OrderSceneFlowTests
{
    [UnityTest]
    public IEnumerator SubmitButton_ReturnsOnlyOrderIdAndLocksRepeatedSubmission()
    {
        yield return LoadOrder();
        var root = FindRoot();
        StartModule(root, Request());

        FindButton("SubmitButton").onClick.Invoke();
        yield return null;

        var result = root.Completion.Result;
        Assert.That(result.Outcome, Is.EqualTo(OrderOutcome.DeliveryRequested));
        Assert.That(result.OrderId, Is.EqualTo("order-1"));
        Assert.That(result.InkstoneId, Is.Null);
        Assert.That(FindButton("ReturnButton").interactable, Is.False);
        FindButton("SubmitButton").onClick.Invoke();
        Assert.That(root.Completion.Result, Is.SameAs(result));
    }

    [UnityTest]
    public IEnumerator ReturnButton_SubmitsCancelledResult()
    {
        yield return LoadOrder();
        var root = FindRoot();
        StartModule(root, Request());

        FindButton("ReturnButton").onClick.Invoke();
        yield return null;

        Assert.That(root.Completion.Result.Outcome, Is.EqualTo(OrderOutcome.Cancelled));
    }

    [UnityTest]
    public IEnumerator EmptyOrders_ShowsEmptyStateAndKeepsReturnAvailable()
    {
        yield return LoadOrder();
        var root = FindRoot();
        StartModule(root, new OrderRequest(
            Array.Empty<OrderOfferSnapshot>(),
            Array.Empty<FinishedInkstoneSnapshot>(),
            currentStamina: 10,
            maximumStamina: 20,
            currentCoins: 100));
        yield return null;

        Assert.That(GameObject.Find("EmptyText").activeInHierarchy, Is.True);
        Assert.That(FindButton("ReturnButton").interactable, Is.True);
        root.Dispose();
    }

    [UnityTest]
    public IEnumerator MoreThanThreeOrders_ExpandsVerticalContent()
    {
        yield return LoadOrder();
        var root = FindRoot();
        var orders = Enumerable.Range(1, 4)
            .Select(index => new OrderOfferSnapshot(
                $"order-{index}",
                $"定制订单 {index}",
                "需要一方评分合格、纹样端正的端砚。",
                new OrderRequirementSnapshot(minimumTotalScore: 60, maximumTotalScore: 100),
                200 + index))
            .ToArray();
        StartModule(root, new OrderRequest(
            orders,
            Array.Empty<FinishedInkstoneSnapshot>(),
            currentStamina: 10,
            maximumStamina: 20,
            currentCoins: 100));
        yield return null;

        var scroll = GameObject.Find("OrdersViewport").GetComponent<ScrollRect>();
        Assert.That(scroll.content.GetComponentsInChildren<OrderCardView>(true), Has.Length.EqualTo(4));
        Assert.That(scroll.vertical, Is.True);
        Assert.That(scroll.horizontal, Is.False);
        Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height));
        root.Dispose();
    }

    [UnityTest]
    public IEnumerator RecordsButton_OpensAndClosesV04Overlay()
    {
        yield return LoadOrder();
        var root = FindRoot();
        StartModule(root, Request());

        var overlay = FindIncludingInactive(SceneManager.GetActiveScene(), "RecordsOverlay");
        FindButton("RecordsButton").onClick.Invoke();
        yield return null;
        Assert.That(overlay.activeSelf, Is.True);
        FindButton("CloseButton").onClick.Invoke();
        Assert.That(overlay.activeSelf, Is.False);
        root.Dispose();
    }

    [UnityTest]
    public IEnumerator Records_EmptySingleAndOverflowRemainScrollableAndComplete()
    {
        foreach (var count in new[] { 0, 1, 7 })
        {
            yield return LoadOrder();
            var root = FindRoot();
            var records = Enumerable.Range(0, count).Select(i => new OrderCompletionRecordSnapshot(
                "凡品委托", "栖鸟砚", "精品", 80 + i, 300, DateTimeOffset.UtcNow.AddMinutes(-i)));
            StartModule(root, new OrderRequest(Array.Empty<OrderOfferSnapshot>(), Array.Empty<FinishedInkstoneSnapshot>(),
                completedRecords: records));
            FindButton("RecordsButton").onClick.Invoke();
            yield return null;
            Canvas.ForceUpdateCanvases();
            var scroll = FindIncludingInactive(SceneManager.GetActiveScene(), "RecordsViewport").GetComponent<ScrollRect>();
            var rows = scroll.content.GetComponentsInChildren<Text>(false);
            Assert.That(rows, Has.Length.EqualTo(count));
            Assert.That(rows.All(row => row.text.Contains("/100") && row.text.Contains("300") && row.text.Contains(":")), Is.True);
            Assert.That(FindIncludingInactive(SceneManager.GetActiveScene(), "RecordsEmptyText").activeSelf, Is.EqualTo(count == 0));
            if (count > 5) Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height));
            Assert.That(scroll.vertical && !scroll.horizontal, Is.True);
            root.Dispose();
        }
    }

    [UnityTest]
    public IEnumerator EnglishStandardOrders_KeepThreeCompleteCardsWithoutDuplicateRequirements()
    {
        InkStone.Shared.LanguageState.Set(InkStone.Global.Contracts.Localization.GameLanguage.English);
        yield return LoadOrder();
        var root = FindRoot();
        var orders = new[] { ("凡品委托", 60, 300), ("雅砚委托", 70, 700), ("藏家珍品", 90, 1500) }
            .Select((o, i) => new OrderOfferSnapshot("order-" + i, o.Item1, $"需要一方得分至少 {o.Item2} 的端砚。",
                new OrderRequirementSnapshot(minimumTotalScore: o.Item2), o.Item3));
        StartModule(root, new OrderRequest(orders, Array.Empty<FinishedInkstoneSnapshot>()));
        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();
        var scroll = GameObject.Find("OrdersViewport").GetComponent<ScrollRect>();
        foreach (var card in scroll.content.GetComponentsInChildren<OrderCardView>())
        {
            Assert.That(card.GetComponent<LayoutElement>().preferredHeight, Is.EqualTo(360));
            Assert.That(card.transform.Find("Description").GetComponent<Text>().text, Is.Empty);
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, card.transform);
            Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(scroll.viewport.rect.yMin - 1));
            Assert.That(bounds.max.y, Is.LessThanOrEqualTo(scroll.viewport.rect.yMax + 1));
        }
        root.Dispose();
        InkStone.Shared.LanguageState.Set(InkStone.Global.Contracts.Localization.GameLanguage.ChineseSimplified);
    }

    [UnityTest]
    public IEnumerator VisualCapture_ShowsThreeCompactIndependentOrderCards()
    {
        Screen.SetResolution(1080, 1920, false);
        yield return LoadOrder();
        var root = FindRoot();
        StartModule(root, VisualRequest());
        yield return Capture("Order.png");
        root.Dispose();
    }

    private static IEnumerator LoadOrder()
    {
        var operation = SceneManager.LoadSceneAsync("Order", LoadSceneMode.Single);
        while (!operation.isDone)
        {
            yield return null;
        }
    }

    private static OrderPageSceneRoot FindRoot() =>
        SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(value => value.GetComponentsInChildren<OrderPageSceneRoot>(true))
            .Single();

    private static Button FindButton(string name) =>
        GameObject.Find(name).GetComponent<Button>();

    private static GameObject FindIncludingInactive(Scene scene, string name) =>
        scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Single(item => item.name == name)
            .gameObject;

    private static void StartModule(OrderPageSceneRoot root, OrderRequest request)
    {
        var context = new SceneModuleContext(
            OrderSceneId.Value,
            CancellationToken.None,
            new SilentLogger());
        root.Initialize(context);
        root.Initialize(context, request);
        ((ISceneModule)root).Start();
    }

    private static OrderRequest Request() => new(
        new[]
        {
            new OrderOfferSnapshot(
                "order-1",
                "书院定制",
                "需要一方评分合格的端砚。",
                new OrderRequirementSnapshot(minimumTotalScore: 60, maximumTotalScore: 100),
                200)
        },
        Array.Empty<FinishedInkstoneSnapshot>(),
        currentStamina: 10,
        maximumStamina: 20,
        currentCoins: 100);

    private static OrderRequest VisualRequest() => new(
        new[]
        {
            new OrderOfferSnapshot("order-1", "书院定制", "需要一方评分合格、纹样端正的端砚。", new OrderRequirementSnapshot(minimumTotalScore: 60, maximumTotalScore: 100), 200),
            new OrderOfferSnapshot("order-2", "雅集清供", "寻找一方细腻温润的端砚，用于案头清供。", new OrderRequirementSnapshot(minimumTotalScore: 70, maximumTotalScore: 100), 360),
            new OrderOfferSnapshot("order-3", "藏家珍品", "征集高评分端砚，工序需完整。", new OrderRequirementSnapshot(minimumTotalScore: 90, maximumTotalScore: 100), 680)
        },
        Array.Empty<FinishedInkstoneSnapshot>(),
        currentStamina: 10,
        maximumStamina: 20,
        currentCoins: 100);

    private sealed class SilentLogger : ISceneModuleLogger
    {
        public void Info(SceneId sceneId, string message) { }
        public void Error(SceneId sceneId, string message, Exception exception) { }
    }

    private static IEnumerator Capture(string fileName)
    {
        var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/VisualChecks"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, fileName);
        if (File.Exists(path)) File.Delete(path);

        var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        var cameraOwner = new GameObject("VisualCaptureCamera", typeof(Camera));
        var camera = cameraOwner.GetComponent<Camera>();
        cameraOwner.transform.position = new Vector3(0f, 0f, -10f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.orthographic = true;
        camera.orthographicSize = 9.6f;
        camera.cullingMask = ~0;
        var renderTexture = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = renderTexture;
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        var canvasRect = canvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(1080f, 1920f);
        canvasRect.localScale = Vector3.one * .01f;
        Canvas.ForceUpdateCanvases();
        yield return null;
        Canvas.ForceUpdateCanvases();
        camera.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = renderTexture;
        var texture = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0f, 0f, 1080f, 1920f), 0, 0);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        RenderTexture.active = previous;
        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(texture);
        UnityEngine.Object.DestroyImmediate(renderTexture);
        UnityEngine.Object.DestroyImmediate(cameraOwner);
        Assert.That(File.Exists(path), Is.True, path);
    }
}
}

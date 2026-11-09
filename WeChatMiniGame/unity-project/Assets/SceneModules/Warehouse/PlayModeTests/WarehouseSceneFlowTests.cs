using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Warehouse.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace InkStone.SceneModules.Warehouse.PlayModeTests
{
public sealed class WarehouseSceneFlowTests
{
    [UnityTest]
    public IEnumerator RawStone_OpenSubmitsOneRealSelection()
    {
        yield return LoadWarehouse();
        var root = FindRoot();
        StartModule(root, new WarehouseRequest(new[] { StoneItem("stone-1") }));

        FindButton("WarehouseItemSlot_01").onClick.Invoke();
        FindButton("OpenButton").onClick.Invoke();
        yield return null;

        Assert.That(root.Completion.IsCompleted, Is.True);
        var result = root.Completion.Result;
        Assert.That(result.Outcome, Is.EqualTo(WarehouseOutcome.ItemSelected));
        Assert.That(result.ItemId, Is.EqualTo("stone-1"));
        Assert.That(result.Kind, Is.EqualTo(WarehouseItemKind.Stone));
        FindButton("OpenButton").onClick.Invoke();
        Assert.That(root.Completion.Result, Is.SameAs(result));
    }

    [UnityTest]
    public IEnumerator FinishedItem_OpenShowsAndClosesDetailWithoutCompletingScene()
    {
        yield return LoadWarehouse();
        var root = FindRoot();
        StartModule(root, new WarehouseRequest(new[] { FinishedItem("finished-1") }));

        FindButton("WarehouseItemSlot_01").onClick.Invoke();
        FindButton("OpenButton").onClick.Invoke();
        yield return null;

        var overlay = GameObject.Find("FinishedDetailOverlay");
        Assert.That(overlay, Is.Not.Null);
        Assert.That(overlay.activeSelf, Is.True);
        Assert.That(root.Completion.IsCompleted, Is.False);
        FindButton("CloseButton").onClick.Invoke();
        Assert.That(overlay.activeSelf, Is.False);
        Assert.That(root.Completion.IsCompleted, Is.False);
        root.Dispose();
    }

    [UnityTest]
    public IEnumerator FinishedItem_SaleButtonSubmitsValueSaleRequest()
    {
        yield return LoadWarehouse();
        var root = FindRoot();
        StartModule(root, new WarehouseRequest(new[] { FinishedItem("finished-1") }));

        FindButton("WarehouseItemSlot_01").onClick.Invoke();
        FindButton("OpenButton").onClick.Invoke();
        FindButton("SaleButton").onClick.Invoke();
        yield return null;

        var result = root.Completion.Result;
        Assert.That(result.Outcome, Is.EqualTo(WarehouseOutcome.SaleRequested));
        Assert.That(result.ItemId, Is.EqualTo("finished-1"));
        Assert.That(result.Kind, Is.EqualTo(WarehouseItemKind.FinishedInkstone));
    }

    [UnityTest]
    public IEnumerator Slot_DoubleClickQuicklyOpensSelectedItem()
    {
        yield return LoadWarehouse();
        var root = FindRoot();
        StartModule(root, new WarehouseRequest(new[] { StoneItem("stone-1") }));

        var slot = FindButton("WarehouseItemSlot_01");
        slot.onClick.Invoke();
        slot.onClick.Invoke();
        yield return null;

        Assert.That(root.Completion.Result.Outcome, Is.EqualTo(WarehouseOutcome.ItemSelected));
        Assert.That(root.Completion.Result.ItemId, Is.EqualTo("stone-1"));
    }

    [UnityTest]
    public IEnumerator InitialFinishedItem_SelectsAndFocusesNewlyCompletedInkstone()
    {
        yield return LoadWarehouse();
        var root = FindRoot();
        StartModule(root, new WarehouseRequest(
            new WarehouseItemSnapshot[]
            {
                StoneItem("stone-1"),
                FinishedItem("finished-new")
            },
            initialItemId: "finished-new"));
        yield return null;

        Assert.That(FindButton("OpenButton").interactable, Is.True);
        FindButton("OpenButton").onClick.Invoke();
        yield return null;

        Assert.That(GameObject.Find("FinishedDetailOverlay").activeSelf, Is.True);
        Assert.That(root.Completion.IsCompleted, Is.False);
        root.Dispose();
    }

    [UnityTest]
    public IEnumerator MoreThanTwelveItems_ExpandsContentAndRemainsVerticalOnly()
    {
        yield return LoadWarehouse();
        var root = FindRoot();
        var items = Enumerable.Range(1, 15).Select(index => StoneItem($"stone-{index}")).ToArray();
        StartModule(root, new WarehouseRequest(items));
        yield return null;

        var scroll = GameObject.Find("InventoryViewport").GetComponent<ScrollRect>();
        Assert.That(scroll.content.GetComponentsInChildren<WarehouseItemSlotView>(true), Has.Length.EqualTo(15));
        Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height));
        Assert.That(scroll.vertical, Is.True);
        Assert.That(scroll.horizontal, Is.False);
        Assert.That(scroll.verticalScrollbar, Is.Not.Null);
        Assert.That(scroll.verticalScrollbarVisibility, Is.EqualTo(ScrollRect.ScrollbarVisibility.AutoHide));
        root.Dispose();
    }

    [UnityTest]
    public IEnumerator InventorySlots_ShowOnlyCenteredArtAndFeedbackUsesDedicatedText()
    {
        yield return LoadWarehouse();
        var root = FindRoot();
        StartModule(root, new WarehouseRequest(
            new[] { StoneItem("stone-art") },
            feedbackMessage: "库存已更新"));
        yield return null;

        var slot = GameObject.Find("WarehouseItemSlot_01");
        Assert.That(slot.GetComponentsInChildren<Text>(true), Is.Empty);
        Assert.That(slot.transform.Find("ItemImage").GetComponent<Image>().enabled, Is.True);
        Assert.That(GameObject.Find("FeedbackText").GetComponent<Text>().text, Is.EqualTo("库存已更新"));

        slot.GetComponent<Button>().onClick.Invoke();
        Assert.That(slot.transform.Find("Selection").gameObject.activeSelf, Is.True);
        Assert.That(FindButton("OpenButton").interactable, Is.True);
        root.Dispose();
    }

    [UnityTest]
    public IEnumerator ReturnButton_SubmitsCancelledResult()
    {
        yield return LoadWarehouse();
        var root = FindRoot();
        StartModule(root, new WarehouseRequest(Array.Empty<WarehouseItemSnapshot>()));

        FindButton("ReturnButton").onClick.Invoke();
        yield return null;

        Assert.That(root.Completion.Result.Outcome, Is.EqualTo(WarehouseOutcome.Cancelled));
    }

    [UnityTest]
    public IEnumerator VisualCapture_FinishedDetailShowsSaleAboveClose()
    {
        Screen.SetResolution(1080, 1920, false);
        yield return LoadWarehouse();
        var root = FindRoot();
        StartModule(root, new WarehouseRequest(new[] { FinishedItem("finished-visual") }));
        FindButton("WarehouseItemSlot_01").onClick.Invoke();
        FindButton("OpenButton").onClick.Invoke();
        yield return Capture("WarehouseDetail.png");
        root.Dispose();
    }

    [UnityTest]
    public IEnumerator VisualCapture_MainWarehouseShowsTwelveSlotsOnPortraitAndLongScreen()
    {
        var items = Enumerable.Range(1, 12).Select(index => StoneItem($"stone-visual-{index}")).ToArray();

        Screen.SetResolution(1080, 1920, false);
        yield return LoadWarehouse();
        var root = FindRoot();
        StartModule(root, new WarehouseRequest(items));
        yield return null;
        AssertVisibleGrid(items.Length);
        yield return Capture("WarehouseMain.png", 1080, 1920);
        root.Dispose();

        Screen.SetResolution(1080, 2400, false);
        yield return LoadWarehouse();
        root = FindRoot();
        StartModule(root, new WarehouseRequest(items));
        yield return null;
        AssertVisibleGrid(items.Length);
        yield return Capture("WarehouseMainLong.png", 1080, 2400);
        root.Dispose();
    }

    private static IEnumerator LoadWarehouse()
    {
        var operation = SceneManager.LoadSceneAsync("Warehouse", LoadSceneMode.Single);
        while (!operation.isDone)
        {
            yield return null;
        }
    }

    private static WarehouseSceneRoot FindRoot() =>
        SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(value => value.GetComponentsInChildren<WarehouseSceneRoot>(true))
            .Single();

    private static Button FindButton(string name) => GameObject.Find(name).GetComponent<Button>();

    private static void AssertVisibleGrid(int expectedItemCount)
    {
        var scroll = GameObject.Find("InventoryViewport").GetComponent<ScrollRect>();
        Canvas.ForceUpdateCanvases();
        var slots = scroll.content.GetComponentsInChildren<WarehouseItemSlotView>(true);
        Assert.That(slots, Has.Length.EqualTo(expectedItemCount));
        foreach (var slot in slots)
        {
            Assert.That(slot.gameObject.activeInHierarchy, Is.True, slot.name);
            Assert.That(slot.GetComponent<Image>().enabled, Is.True, slot.name);
            var centre = ((RectTransform)slot.transform).TransformPoint(Vector3.zero);
            var localCentre = scroll.viewport.InverseTransformPoint(centre);
            Assert.That(scroll.viewport.rect.Contains(localCentre), Is.True, slot.name);
        }
    }

    private static void StartModule(WarehouseSceneRoot root, WarehouseRequest request)
    {
        var context = new SceneModuleContext(
            WarehouseSceneId.Value,
            CancellationToken.None,
            new SilentLogger());
        root.Initialize(context);
        root.Initialize(context, request);
        ((ISceneModule)root).Start();
    }

    private static WarehouseItemSnapshot StoneItem(string id) => new(
        id,
        "端溪原石",
        WarehouseItemKind.Stone,
        null,
        null,
        Stone(id),
        null,
        null,
        null,
        null);

    private static WarehouseItemSnapshot FinishedItem(string id) => new(
        id,
        "山水砚",
        WarehouseItemKind.FinishedInkstone,
        null,
        86,
        Stone("source-1"),
        "design.mountain",
        "山水砚",
        "上品",
        680,
        new List<ProcessScoreSnapshot>
        {
            new(ProductionStep.Design, "设计", 90),
            new(ProductionStep.Carving, "雕刻", 84),
            new(ProductionStep.Polishing, "打磨", 82),
            new(ProductionStep.Waxing, "上蜡", 88)
        });

    private static StoneSnapshot Stone(string id) => new(
        id,
        "raw.duan",
        "端溪原石",
        "shape.rectangle",
        "长方形",
        "material.duan",
        "端石",
        "grade.good",
        "良质",
        18);

    private sealed class SilentLogger : ISceneModuleLogger
    {
        public void Info(SceneId sceneId, string message) { }
        public void Error(SceneId sceneId, string message, Exception exception) { }
    }

    private static IEnumerator Capture(string fileName, int width = 1080, int height = 1920)
    {
        var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/VisualChecks"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, fileName);
        if (File.Exists(path)) File.Delete(path);
        yield return null;
        RenderActiveCanvas(path, width, height);
        Assert.That(File.Exists(path), Is.True, path);
    }

    private static void RenderActiveCanvas(string path, int width, int height)
    {
        var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        var cameraOwner = new GameObject("VisualCaptureCamera", typeof(Camera));
        var camera = cameraOwner.GetComponent<Camera>();
        cameraOwner.transform.position = new Vector3(0f, 0f, -10f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.orthographic = true;
        camera.cullingMask = ~0;
        var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = renderTexture;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1f;
        Canvas.ForceUpdateCanvases();
        camera.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = renderTexture;
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        RenderTexture.active = previous;
        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(texture);
        UnityEngine.Object.DestroyImmediate(renderTexture);
        UnityEngine.Object.DestroyImmediate(cameraOwner);
    }
}
}

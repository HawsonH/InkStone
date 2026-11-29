using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using InkStone.GameContent.Art;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Contracts.Localization;
using InkStone.Shared;
using InkStone.SceneModules.Carving.Contracts;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Design.Contracts;
using InkStone.SceneModules.PolishingWaxing.Contracts;
using InkStone.SceneModules.Quarry.Contracts;
using InkStone.SceneModules.MaterialSelection.Contracts;
using InkStone.SceneModules.Order.Contracts;
using InkStone.SceneModules.Settlement.Contracts;
using InkStone.SceneModules.Home.Contracts;
using InkStone.SceneModules.Map.Contracts;
using InkStone.SceneModules.Settings.Contracts;
using InkStone.SceneModules.Warehouse.Contracts;
using InkStone.SceneModules.Shop.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace InkStone.Global.Tests.Navigation
{
public sealed class CraftSceneSmokeTests
{
    [UnitySetUp]
    public IEnumerator IsolateScenePresentation()
    {
        // Other real-navigation fixtures may leave their host scene loaded.
        var previous = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).ToArray();
        var host = SceneManager.CreateScene("CraftSmokeHost-" + System.Guid.NewGuid().ToString("N"));
        SceneManager.SetActiveScene(host);
        foreach (var scene in previous)
            if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        LanguageState.Set(GameLanguage.ChineseSimplified);
        Time.timeScale = 1;
        yield return null;
    }

    private static readonly string[] RuntimeUiNames =
    {
        "DesignInstructionCanvas",
        "LegacyBackCanvas",
        "LegacyEventSystem",
        "MiningCompletionCanvas",
        "WorkbenchCanvas",
        "ToolPointerCanvas"
    };

    private const string QuarryPath = "Assets/SceneModules/Quarry/Scenes/Quarry.unity";
    private const string DesignPath = "Assets/SceneModules/Design/Scenes/Design.unity";
    private const string CarvingPath = "Assets/SceneModules/Carving/Scenes/Carving.unity";
    private const string PolishingPath = "Assets/SceneModules/PolishingWaxing/Scenes/Polishing.unity";
    private const string WaxingPath = "Assets/SceneModules/PolishingWaxing/Scenes/Waxing.unity";

    [UnityTest]
    public IEnumerator Quarry_LoadsWithPortraitTouchUi() => RunScene<QuarryRequest, QuarryResult>(
        QuarryPath,
        QuarrySceneId.Value,
        new QuarryRequest("location.duan-quarry", "端溪采石场", "material.duan", "端石", 20, 1));

    [UnityTest]
    public IEnumerator Design_LoadsFiveCatalogCardsWithPortraitTouchUi()
    {
        var options = new[]
        {
            Design("design.plain-rectangle", "莲华"),
            Design("design.cloud-rectangle", "云纹"),
            Design("design.crane-rectangle", "松鹤"),
            Design("design.landscape-rectangle", "山水"),
            Design("design.bamboo-rectangle", "竹纹")
        };
        yield return RunScene<DesignRequest, DesignResult>(
            DesignPath,
            DesignSceneId.Value,
            new DesignRequest(Stone(), options),
            (_, module) => AssertDesignCardAssets(module));
    }

    [UnityTest]
    public IEnumerator Carving_UsesMatchingCatalogFrameAndReducedStoneSizeForEveryDesign()
    {
        foreach (var option in Designs())
        {
            yield return RunScene<CarvingRequest, CarvingResult>(
                CarvingPath,
                CarvingSceneId.Value,
                new CarvingRequest("production-1", Stone(), option.DesignId, option.DisplayName),
                (_, module) => AssertCarvingPresentation(module, option.DesignId));
        }
    }

    [UnityTest]
    public IEnumerator Carving_BarDesignsKeepExactSequenceAndTransitionAlignment()
    {
        const string rawId = "raw-stone.material.duan.bar";
        foreach (var id in new[] { "ancient-jade-bar", "mist-valley-bar", "mystic-qilin-bar", "plum-bar", "plain-heart-bar" })
        {
            var designId = "design." + id;
            yield return RunScene<CarvingRequest, CarvingResult>(CarvingPath, CarvingSceneId.Value,
                new CarvingRequest("production-bar", Stone(rawId, "shape.bar"), designId, designId),
                (_, module) => AssertCarvingPresentation(module, designId, rawId));
        }
    }

    [UnityTest]
    public IEnumerator Polishing_LoadsWithPortraitTouchUi() =>
        RunScene<PolishingWaxingRequest, PolishingWaxingResult>(
            PolishingPath,
            PolishingSceneId.Value,
            ProcessRequest(ProductionStep.Polishing));

    [UnityTest]
    public IEnumerator Waxing_LoadsWithPortraitTouchUi() =>
        RunScene<PolishingWaxingRequest, PolishingWaxingResult>(
            WaxingPath,
            WaxingSceneId.Value,
            ProcessRequest(ProductionStep.Waxing));

    [UnityTest]
    public IEnumerator Experience_ProcessScreensRenderAtThreePortraitSizes()
    {
        foreach (var language in new[] { GameLanguage.ChineseSimplified, GameLanguage.English })
        {
            LanguageState.Set(language);
            foreach (var size in new[] { new Vector2Int(1080, 1920), new Vector2Int(1080, 2400), new Vector2Int(1080, 2520) })
            {
                yield return CaptureProcess(PolishingPath, PolishingSceneId.Value,
                    ProcessRequest(ProductionStep.Polishing), size);
                yield return CaptureProcess(WaxingPath, WaxingSceneId.Value,
                    ProcessRequest(ProductionStep.Waxing), size);
                yield return CaptureProcess(CarvingPath, CarvingSceneId.Value,
                    new CarvingRequest("visual", Stone(), "design.plain-rectangle", "栖鸟砚"), size);
            }
        }
        LanguageState.Set(GameLanguage.ChineseSimplified);
    }

    [UnityTest]
    public IEnumerator Home_RenderAtPortraitAndLongScreen()
    {
        foreach (var size in new[] { new Vector2Int(1080, 1920), new Vector2Int(1080, 2400) })
            yield return CaptureProcess("Assets/SceneModules/Home/Scenes/Home.unity", HomeSceneId.Value,
                new HomeRequest(12, 20, 88, 3), size);
    }

    [UnityTest]
    public IEnumerator Experience_SelectionSettlementAndOrdersRenderInBothLanguages()
    {
        foreach (var language in new[] { GameLanguage.ChineseSimplified, GameLanguage.English })
        {
            LanguageState.Set(language);
            foreach (var size in new[] { new Vector2Int(1080, 1920), new Vector2Int(1080, 2400) })
            {
                yield return CaptureProcess("Assets/SceneModules/MaterialSelection/Scenes/MaterialSelection.unity", MaterialSelectionSceneId.Value,
                    new MaterialSelectionRequest(Enumerable.Range(0, 5).Select(index =>
                        new MaterialSelectionItemSnapshot("stone." + index, "raw-stone.material.duan.rectangle", "端溪方砚原石", "良品", 30 + index))), size);
                yield return CaptureProcess(DesignPath, DesignSceneId.Value, new DesignRequest(Stone(), Designs()), size);
                yield return CaptureProcess("Assets/SceneModules/Settlement/Scenes/Settlement.unity", SettlementSceneId.Value,
                    new SettlementRequest("saved.finished", Stone(), "design.plain-rectangle", "栖鸟砚",
                        System.Array.Empty<ProcessScoreSnapshot>(), 85, "精品", 700), size);
                var orders = new[]
                {
                    new OrderOfferSnapshot("common", "凡品委托", "需要一方得分至少 60 的端砚。", new OrderRequirementSnapshot(minimumTotalScore: 60), 300),
                    new OrderOfferSnapshot("elegant", "雅砚委托", "需要一方得分至少 70 的端砚。", new OrderRequirementSnapshot(minimumTotalScore: 70), 700),
                    new OrderOfferSnapshot("collector", "藏家珍品", "需要一方得分至少 90 的端砚。", new OrderRequirementSnapshot(minimumTotalScore: 90), 1500)
                };
                yield return CaptureProcess("Assets/SceneModules/Order/Scenes/Order.unity", OrderSceneId.Value,
                    new OrderRequest(orders, System.Array.Empty<FinishedInkstoneSnapshot>()), size);
            }
        }
        LanguageState.Set(GameLanguage.ChineseSimplified);
    }

    [UnityTest, Timeout(1200000)]
    public IEnumerator UnifiedUi_AllThirteenPagesAtPhoneAndTabletSizes()
    {
        var finished = new FinishedInkstoneSnapshot("finished.ui", "栖鸟砚", Stone(), "design.plain-rectangle", "栖鸟砚",
            System.Array.Empty<ProcessScoreSnapshot>(), 85, "精品", 700);
        var cases = new (string Module, string Page, SceneId Id, SceneRequest Request)[]
        {
            ("Home", "Home", HomeSceneId.Value, new HomeRequest(12, 20, 888, 3)),
            ("Settings", "Settings", SettingsSceneId.Value, new SettingsRequest(.75f, .5f, LanguageState.Current)),
            ("Map", "Map", MapSceneId.Value, new MapRequest(new[] { new MapLocationSnapshot("location.duan-quarry", "端溪采石场", "端溪采石场", "material.duan", "端石", 1, true) }, 12)),
            ("Quarry", "Quarry", QuarrySceneId.Value, new QuarryRequest("location.duan-quarry", "端溪采石场", "material.duan", "端石", 12, 1)),
            ("MaterialSelection", "MaterialSelection", MaterialSelectionSceneId.Value, new MaterialSelectionRequest(Enumerable.Range(0, 8).Select(i => new MaterialSelectionItemSnapshot("stone." + i, "raw-stone.material.duan.rectangle", "端溪方砚原石", "良品", 30 + i)))),
            ("Design", "Design", DesignSceneId.Value, new DesignRequest(Stone(), Designs())),
            ("Carving", "Carving", CarvingSceneId.Value, new CarvingRequest("visual", Stone(), "design.plain-rectangle", "栖鸟砚")),
            ("PolishingWaxing", "Polishing", PolishingSceneId.Value, ProcessRequest(ProductionStep.Polishing)),
            ("PolishingWaxing", "Waxing", WaxingSceneId.Value, ProcessRequest(ProductionStep.Waxing)),
            ("Warehouse", "Warehouse", WarehouseSceneId.Value, new WarehouseRequest(Enumerable.Range(0, 20).Select(i => new WarehouseItemSnapshot("stone." + i, "端溪方砚原石", WarehouseItemKind.Stone, null, null, Stone(), null, null, null, null)))),
            ("Order", "Order", OrderSceneId.Value, new OrderRequest(new[] {
                new OrderOfferSnapshot("common", "凡品委托", "需要一方得分至少 60 的端砚。", new OrderRequirementSnapshot(minimumTotalScore: 60), 300),
                new OrderOfferSnapshot("elegant", "雅砚委托", "需要一方得分至少 70 的端砚。", new OrderRequirementSnapshot(minimumTotalScore: 70), 700),
                new OrderOfferSnapshot("collector", "藏家珍品", "需要一方得分至少 90 的端砚。", new OrderRequirementSnapshot(minimumTotalScore: 90), 1500) }, new[] { finished })),
            ("Settlement", "Settlement", SettlementSceneId.Value, new SettlementRequest("saved.finished", Stone(), "design.plain-rectangle", "栖鸟砚", System.Array.Empty<ProcessScoreSnapshot>(), 85, "精品", 700)),
            ("Shop", "Shop", ShopSceneId.Value, new ShopRequest(new[] { new ShopItemSnapshot(finished) }, 888, 12, 20))
        };
        foreach (var language in new[] { GameLanguage.ChineseSimplified, GameLanguage.English })
        {
            LanguageState.Set(language);
#if UNITY_EDITOR
            SafeAreaRect.PreviewNormalizedArea = new Rect(0, .025f, 1, .94f);
#endif
            foreach (var size in new[] { new Vector2Int(720, 1280), new Vector2Int(1080, 1920), new Vector2Int(1080, 2400), new Vector2Int(1080, 2520), new Vector2Int(1536, 2048), new Vector2Int(1600, 2560) })
                foreach (var page in cases)
                    yield return CaptureProcess("Assets/SceneModules/" + page.Module + "/Scenes/" + page.Page + ".unity", page.Id, page.Request, size, true);
        }
        LanguageState.Set(GameLanguage.ChineseSimplified);
#if UNITY_EDITOR
        SafeAreaRect.PreviewNormalizedArea = null;
#endif
    }

    private static IEnumerator CaptureProcess(string scenePath, SceneId sceneId, SceneRequest request, Vector2Int size, bool variants = false)
    {
#if UNITY_EDITOR
        ConfigureGameView(size);
#endif
        Screen.SetResolution(size.x, size.y, false);
        yield return null;
        yield return null;
        yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
        var scene = SceneManager.GetSceneByPath(scenePath);
        var camera = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Camera>(true)).SingleOrDefault()
            ?? SceneModuleViewport.EnsureCamera(scene);
        var target = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32);
        target.Create();
        camera.targetTexture = target;
        camera.aspect = size.x / (float)size.y;
        var module = scene.GetRootGameObjects().SelectMany(root => root.GetComponents<MonoBehaviour>()).OfType<ISceneModule>().Single();
        var typedInitialize = module.GetType().GetMethod("Initialize", new[] { typeof(SceneModuleContext), request.GetType() });
        // Module sessions require the identical context object for both initialization calls.
        var context = new SceneModuleContext(sceneId, CancellationToken.None, new SilentLogger());
        module.Initialize(context);
        typedInitialize.Invoke(module, new object[] { context, request });
        module.Start();
        // Start configures overlay-only cameras with an empty culling mask.
        camera.cullingMask = ~0;
        foreach (var canvas in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Canvas>(true)))
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
        }
        Canvas.ForceUpdateCanvases();
        if (variants) CaptureAdditionalFrame(scene, camera, target, size, "first");
        Assert.That(new Vector2Int(Screen.width, Screen.height), Is.EqualTo(size),
            "Capture must use the same real screen dimensions as Cover and touch conversion.");
        yield return null;
        yield return null;
        if (scene.name == "Home")
        {
            foreach (var name in new[] { "MoneyStatus", "StaminaStatus" })
            foreach (var label in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Text>())
                .Where(t => t.transform.parent.name == name))
                Assert.That(label.rectTransform.rect.height + 1, Is.GreaterThanOrEqualTo(label.preferredHeight),
                    "Home status text must fit without hiding its generated lines: " + label.name);
        }
        if (scene.name == "Order")
        {
            yield return null;
            foreach (var layout in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(false)).Where(c => c.GetType().Name == "ResponsiveOrderCard"))
            {
                var card = (RectTransform)layout.transform;
                foreach (var text in card.GetComponentsInChildren<Text>())
                {
                    var bounds = new Vector3[4]; text.rectTransform.GetWorldCorners(bounds);
                    Assert.That(bounds.All(p => card.rect.Contains(card.InverseTransformPoint(p))), Is.True, "Order text must stay inside its card: " + text.name);
                }
            }
        }
        if (variants && (scene.name == "MaterialSelection" || scene.name == "Design"))
        {
            var carousel = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
                .First(c => c.GetType().Name == (scene.name == "Design" ? "DesignCardStack" : "EllipticalStoneCarousel"));
            if (scene.name == "Design") carousel.GetType().GetMethod("BeginOrbitSnap", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(carousel, new object[] { 1 });
            else carousel.GetType().GetMethod("SelectFromItem").Invoke(carousel, new object[] { 1 });
            yield return new WaitForSecondsRealtime(.10f);
            CaptureAdditionalFrame(scene, camera, target, size, "motion");
            yield return new WaitForSecondsRealtime(.4f);
        }
        if (variants && scene.name == "Home")
        {
            var view = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<StaminaPurchaseConfirmationView>(true)).Single();
            view.Show(LocalizationService.Format("花费{0}银两，恢复{1}点体力？", 100, 1), true, () => { }, () => { });
            Canvas.ForceUpdateCanvases();
            CaptureAdditionalFrame(scene, camera, target, size, "purchase");
            view.Hide();
        }
        if (variants && scene.name == "Order")
        {
            GetField<Button>(module, "recordsButton").onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            CaptureAdditionalFrame(scene, camera, target, size, "records");
            var original = (OrderRequest)request;
            var withRecords = new OrderRequest(original.Orders, original.FinishedInkstones,
                completedRecords: Enumerable.Range(0, 7).Select(i => new OrderCompletionRecordSnapshot(
                    "凡品委托", "栖鸟砚", "精品", 80 + i, 300, System.DateTimeOffset.UtcNow.AddMinutes(-i))));
            var requestField = module.GetType().GetField("authoredRequest", BindingFlags.NonPublic | BindingFlags.Instance);
            var bindRecords = module.GetType().GetMethod("BindAuthoredRecords", BindingFlags.NonPublic | BindingFlags.Instance);
            requestField.SetValue(module, withRecords);
            bindRecords.Invoke(module, null);
            Canvas.ForceUpdateCanvases();
            yield return null;
            CaptureAdditionalFrame(scene, camera, target, size, "records-filled");
            GetField<ScrollRect>(module, "recordsScrollRect").verticalNormalizedPosition = 0;
            Canvas.ForceUpdateCanvases();
            CaptureAdditionalFrame(scene, camera, target, size, "records-tail");
            requestField.SetValue(module, original);
            bindRecords.Invoke(module, null);
            GetField<Button>(module, "recordsCloseButton").onClick.Invoke();
        }
        if (variants && scene.name == "Warehouse")
        {
            var detail = GetField<MonoBehaviour>(module, "finishedDetailView");
            var item = new WarehouseItemSnapshot("finished.visual", "栖鸟砚", WarehouseItemKind.FinishedInkstone,
                null, 85, Stone(), "design.plain-rectangle", "栖鸟砚", "精品", 700);
            var catalog = GetField<ArtSpriteCatalog>(module, "artCatalog");
            Assert.That(catalog.TryGetExact(ArtAssetKey.Finished(Stone().RawStoneContentId, item.DesignId, FinishedSpriteRole.Main), out var visual), Is.True);
            detail.GetType().GetMethod("Show").Invoke(detail, new object[] { item, visual, (System.Action<WarehouseItemSnapshot>)(_ => { }) });
            Canvas.ForceUpdateCanvases();
            CaptureAdditionalFrame(scene, camera, target, size, "detail");
            detail.GetType().GetMethod("Hide").Invoke(detail, null);
        }
        if (variants && scene.name == "Shop")
        {
            var product = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Button>()).First(b => b.GetComponent("ShopProductView") != null);
            product.onClick.Invoke();
            GetField<Button>(module, "sellButton").onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            CaptureAdditionalFrame(scene, camera, target, size, "confirm");
            GetField<Button>(module, "cancelButton").onClick.Invoke();
        }
        var pixels = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);
        var previous = RenderTexture.active;
        System.Exception failure = null;
        try
        {
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
            pixels.Apply();
            SaveCapture(pixels, scene.name, size, null);
            AssertRendered(pixels);
            if (LanguageState.Current == GameLanguage.English)
            {
                foreach (var label in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Text>(false)))
                    Assert.That(System.Text.RegularExpressions.Regex.IsMatch(label.text, @"[\u3400-\u9fff]"), Is.False,
                        scene.name + "/" + label.name + ": " + label.text);
            }
        }
        catch (System.Exception exception)
        {
            failure = exception;
        }
        finally
        {
            RenderTexture.active = previous;
            camera.targetTexture = null;
            Object.Destroy(pixels);
            target.Release();
            Object.Destroy(target);
            module.Dispose();
        }
        yield return SceneManager.UnloadSceneAsync(scene);
        yield return Resources.UnloadUnusedAssets();
        if (failure != null) throw failure;
    }

    private static void CaptureAdditionalFrame(Scene scene, Camera camera, RenderTexture target, Vector2Int size, string state)
    {
        var texture = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);
        var previous = RenderTexture.active;
        try
        {
            camera.Render(); RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0); texture.Apply();
            SaveCapture(texture, scene.name, size, state);
            AssertRendered(texture);
        }
        finally { RenderTexture.active = previous; Object.Destroy(texture); }
    }

    private static void SaveCapture(Texture2D texture, string page, Vector2Int size, string state)
    {
        var folder = Path.Combine(Directory.GetCurrentDirectory(), "TestResults", "Optimization-20261101", "Screenshots");
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, page + "-" + size.x + "x" + size.y + "-" + LanguageState.Current +
            (state == null ? "" : "-" + state) + ".png"), texture.EncodeToPNG());
    }

    private static void AssertRendered(Texture2D texture)
    {
        Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null));
        var minimum = 255; var maximum = 0;
        for (var y = 10; y < texture.height; y += 80)
        for (var x = 10; x < texture.width; x += 80)
        {
            var pixel = (Color32)texture.GetPixel(x, y);
            minimum = Mathf.Min(minimum, pixel.r, pixel.g, pixel.b);
            maximum = Mathf.Max(maximum, pixel.r, pixel.g, pixel.b);
        }
        Assert.That(maximum - minimum, Is.GreaterThan(12), "Blank capture; saved for inspection. This check is not visual acceptance.");
    }

#if UNITY_EDITOR
    private static void ConfigureGameView(Vector2Int size)
    {
        var editorAssembly = typeof(UnityEditor.EditorWindow).Assembly;
        var sizesType = editorAssembly.GetType("UnityEditor.GameViewSizes", true);
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.FlattenHierarchy;
        var sizes = sizesType.GetProperty("instance", flags).GetValue(null);
        var groupType = editorAssembly.GetType("UnityEditor.GameViewSizeGroupType", true);
        var group = sizesType.GetProperty("currentGroup", flags)?.GetValue(sizes)
            ?? sizesType.GetMethod("GetGroup", flags).Invoke(sizes, new[] { System.Enum.Parse(groupType,
                UnityEditor.EditorUserBuildSettings.activeBuildTarget == UnityEditor.BuildTarget.Android ? "Android" : "Standalone") });
        var groupClass = group.GetType();
        var count = (int)groupClass.GetMethod("GetTotalCount", flags).Invoke(group, null);
        var selected = -1;
        for (var index = 0; index < count; index++)
        {
            var item = groupClass.GetMethod("GetGameViewSize", flags).Invoke(group, new object[] { index });
            if (item.GetType().GetProperty("sizeType", flags).GetValue(item).ToString() == "FixedResolution" &&
                (int)item.GetType().GetProperty("width", flags).GetValue(item) == size.x &&
                (int)item.GetType().GetProperty("height", flags).GetValue(item) == size.y) { selected = index; break; }
        }
        if (selected < 0)
        {
            var valueType = editorAssembly.GetType("UnityEditor.GameViewSize", true);
            var kindType = editorAssembly.GetType("UnityEditor.GameViewSizeType", true);
            var value = System.Activator.CreateInstance(valueType, System.Enum.Parse(kindType, "FixedResolution"), size.x, size.y, "InkStone verification");
            groupClass.GetMethod("AddCustomSize", flags).Invoke(group, new[] { value });
            selected = count;
        }
        var viewType = editorAssembly.GetType("UnityEditor.GameView", true);
        var view = UnityEditor.EditorWindow.GetWindow(viewType);
        viewType.GetProperty("selectedSizeIndex", flags).SetValue(view, selected);
        view.Repaint();
    }
#endif

    private static IEnumerator RunScene<TRequest, TResult>(
        string scenePath,
        SceneId sceneId,
        TRequest request,
        System.Action<Scene, ISceneModule<TRequest, TResult>> assertRuntime = null)
        where TRequest : SceneRequest
        where TResult : SceneResult
    {
        yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
        var scene = SceneManager.GetSceneByPath(scenePath);
        ISceneModule<TRequest, TResult> module = null;
        System.Exception failure = null;
        try
        {
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True);

            var modules = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
                .OfType<ISceneModule<TRequest, TResult>>()
                .ToArray();
            Assert.That(modules, Has.Length.EqualTo(1));
            module = modules[0];
            Assert.That(module.Id, Is.EqualTo(sceneId));

            var context = new SceneModuleContext(sceneId, CancellationToken.None, new SilentLogger());
            module.Initialize(context);
            module.Initialize(context, request);
            ((ISceneModule)module).Start();
        }
        catch (System.Exception exception)
        {
            failure = exception;
        }

        yield return null;

        if (failure == null)
        {
            try
            {
                AssertVisibleLegacyPresentation(scene);
                AssertPortraitTouchUi(scene);
                AssertRuntimeUiOwnedBy(scene);
                assertRuntime?.Invoke(scene, module);
            }
            catch (System.Exception exception)
            {
                failure = exception;
            }
        }

        ((ISceneModule)module)?.Dispose();
        if (scene.IsValid() && scene.isLoaded)
            yield return SceneManager.UnloadSceneAsync(scene);
        yield return null;

        if (failure == null)
        {
            AssertRuntimeUiRemoved();
            LogAssert.NoUnexpectedReceived();
            yield break;
        }

        throw failure;
    }

    private static void AssertRuntimeUiOwnedBy(Scene expectedScene)
    {
        foreach (var transform in Object.FindObjectsByType<Transform>(
                     FindObjectsInactive.Include,
                     FindObjectsSortMode.None))
        {
            if (!RuntimeUiNames.Contains(transform.name))
            {
                continue;
            }

            Assert.That(
                transform.gameObject.scene,
                Is.EqualTo(expectedScene),
                $"{transform.name} must belong to the scene that created it.");
        }
    }

    private static void AssertRuntimeUiRemoved()
    {
        var residualObjects = Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None)
            .Where(transform => RuntimeUiNames.Contains(transform.name))
            .Select(transform => $"{transform.name}@{transform.gameObject.scene.name}")
            .ToArray();

        Assert.That(
            residualObjects,
            Is.Empty,
            "Scene-created UI must not remain after the scene unloads.");
    }

    private static void AssertVisibleLegacyPresentation(Scene scene)
    {
        var cameras = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
            .Where(camera => camera.enabled)
            .ToArray();
        Assert.That(cameras, Is.Not.Empty);
        Assert.That(cameras.Any(camera => camera.cullingMask != 0), Is.True,
            "The migrated SpriteRenderer scene must not be blanked by the UI-only viewport bootstrap.");

        var visibleWorldSprites = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
            .Count(renderer => renderer.enabled && renderer.sprite != null);
        var visibleUiSprites = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Image>(true))
            .Count(image => image.enabled && image.sprite != null && image.color.a > 0f);
        Assert.That(visibleWorldSprites + visibleUiSprites, Is.GreaterThan(0));
    }

    private static void AssertPortraitTouchUi(Scene scene)
    {
        var portraitScaler = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<CanvasScaler>(true))
            .Any(scaler => scaler.referenceResolution == new Vector2(1080f, 1920f));
        Assert.That(portraitScaler, Is.True);

        Assert.That(EventSystem.current, Is.Not.Null);
        Assert.That(EventSystem.current.currentInputModule, Is.Not.Null);
        Assert.That(EventSystem.current.currentInputModule.GetType().Name, Is.EqualTo("InputSystemUIInputModule"));
    }

    private static StoneSnapshot Stone(string rawId = "raw-stone.material.duan.rectangle", string shapeId = "shape.rectangle") => new(
        "stone-1",
        rawId,
        "端溪原石",
        shapeId,
        "长方形",
        "material.duan",
        "端石",
        "grade.common",
        "普通石",
        12);

    private static DesignOptionSnapshot Design(string id, string name) =>
        new(id, name, name + "长方端砚");

    private static IEnumerable<DesignOptionSnapshot> Designs()
    {
        yield return new DesignOptionSnapshot("design.plain-rectangle", "栖鸟砚", "栖鸟纹方砚。");
        yield return new DesignOptionSnapshot("design.cloud-rectangle", "流川砚", "流川纹方砚。");
        yield return new DesignOptionSnapshot("design.crane-rectangle", "清篁砚", "清篁纹方砚。");
        yield return new DesignOptionSnapshot("design.landscape-rectangle", "玄兽砚", "玄兽纹方砚。");
        yield return new DesignOptionSnapshot("design.bamboo-rectangle", "疏梅砚", "疏梅纹方砚。");
    }

    private static void AssertDesignCardAssets(ISceneModule<DesignRequest, DesignResult> module)
    {
        var catalog = GetField<ArtSpriteCatalog>(module, "artCatalog");
        var cardStack = module.GetType().GetProperty("CardStack")?.GetValue(module);
        Assert.That(cardStack, Is.Not.Null);
        var templates = GetField<IEnumerable>(cardStack, "_templates").Cast<object>().ToArray();
        Assert.That(templates, Has.Length.EqualTo(5));
        var cards = GetField<IEnumerable>(cardStack, "_cards").Cast<object>().ToArray();
        Assert.That(cards, Is.Not.Empty);
        var selectIndex = cardStack.GetType().GetMethod("SelectIndex");
        Assert.That(selectIndex, Is.Not.Null);
        var camera = Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .FirstOrDefault(candidate => candidate.enabled && candidate.gameObject.scene == ((MonoBehaviour)module).gameObject.scene);
        Assert.That(camera, Is.Not.Null);

        var expectedByTemplate = new Dictionary<string, string>
        {
            ["plain"] = "design.plain-rectangle",
            ["cloud"] = "design.cloud-rectangle",
            ["crane"] = "design.crane-rectangle",
            ["landscape"] = "design.landscape-rectangle",
            ["bamboo"] = "design.bamboo-rectangle"
        };
        for (var index = 0; index < templates.Length; index++)
        {
            var template = templates[index];
            var templateType = template.GetType();
            var templateId = (string)templateType.GetField("templateId")?.GetValue(template);
            var pattern = (Sprite)templateType.GetField("overlayPattern")?.GetValue(template);
            var thumbnail = (Sprite)templateType.GetField("thumbnail")?.GetValue(template);
            Assert.That(expectedByTemplate.TryGetValue(templateId, out var designId), Is.True, templateId);
            Assert.That(catalog.TryGetExact(
                ArtAssetKey.Draft(Stone().RawStoneContentId, designId, DraftSpriteRole.Main),
                out var expectedPattern), Is.True);
            Assert.That(catalog.TryGetExact(
                ArtAssetKey.Draft(Stone().RawStoneContentId, designId, DraftSpriteRole.Thumbnail),
                out var expectedThumbnail), Is.True);
            Assert.That(pattern, Is.SameAs(expectedPattern), designId);
            Assert.That(thumbnail, Is.SameAs(expectedThumbnail), designId);

            selectIndex.Invoke(cardStack, new object[] { index, false });
            var frontCard = cards[0];
            var renderer = frontCard.GetType().GetProperty("PatternRenderer")?.GetValue(frontCard) as SpriteRenderer;
            Assert.That(renderer, Is.Not.Null, designId);
            Assert.That(renderer.sprite, Is.SameAs(expectedPattern), designId);
            Assert.That(renderer.enabled && renderer.gameObject.activeInHierarchy, Is.True, designId);
            Assert.That(renderer.color.a, Is.GreaterThan(0.99f), designId);
            Assert.That(
                GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(camera), renderer.bounds),
                Is.True,
                $"{designId} must be visible in the design camera.");
        }
    }

    private static void AssertCarvingPresentation(
        ISceneModule<CarvingRequest, CarvingResult> module,
        string designId,
        string rawId = "raw-stone.material.duan.rectangle")
    {
        var catalog = GetField<ArtSpriteCatalog>(module, "artCatalog");
        var workbench = GetField<object>(module, "workbench");
        Assert.That(GetField<float>(workbench, "stoneViewportWidthRatio"), Is.EqualTo(.8f).Within(.001f));

        var framePlayer = workbench.GetType().GetProperty("FramePlayer")?.GetValue(workbench);
        Assert.That(framePlayer, Is.Not.Null);
        var currentSprite = framePlayer.GetType().GetProperty("CurrentSprite")?.GetValue(framePlayer) as Sprite;
        var resolvedFrames = GetField<IReadOnlyList<Sprite>>(module, "_frames");
        Assert.That(catalog.TryGetProcessFramesExact(
            rawId,
            designId,
            ProcessVisualStage.Carving,
            out var expectedFrames,
            out var error), Is.True, error);
        Assert.That(resolvedFrames, Has.Count.EqualTo(expectedFrames.Count), designId);
        for (var index = 0; index < expectedFrames.Count; index++)
        {
            Assert.That(resolvedFrames[index], Is.SameAs(expectedFrames[index]),
                $"{designId} Carving {(index + 1):D3}");
        }
        Assert.That(catalog.TryGetExact(ArtAssetKey.Draft(rawId, designId, DraftSpriteRole.Main), out var draft), Is.True);
        Assert.That(currentSprite, Is.SameAs(draft), designId);

        var surface = workbench.GetType().GetProperty("StoneSurface")?.GetValue(workbench);
        var renderer = surface?.GetType().GetProperty("Renderer")?.GetValue(surface) as SpriteRenderer;
        var camera = workbench.GetType().GetProperty("TargetCamera")?.GetValue(workbench) as Camera;
        var widthMethod = workbench.GetType().GetMethod(
            "ResolveVisibleSpriteWidth", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.That(renderer, Is.Not.Null);
        Assert.That(camera, Is.Not.Null);
        Assert.That(widthMethod, Is.Not.Null);
        var visibleSpriteWidth = (float)widthMethod.Invoke(null, new object[] { currentSprite });
        var visibleWorldWidth = visibleSpriteWidth * Mathf.Abs(renderer.transform.lossyScale.x);
        var viewportWidth = camera.orthographicSize * 2f * camera.aspect;
        Assert.That(visibleWorldWidth / viewportWidth, Is.LessThanOrEqualTo(.8f), designId);
        // Tall bar stones are constrained by work-area height, not rectangle width.
        var workArea = GetField<RectTransform>(workbench, "stoneWorkArea");
        var corners = new Vector3[4]; workArea.GetWorldCorners(corners);
        var canvas = workArea.GetComponentInParent<Canvas>();
        var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var left = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[0]);
        var right = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[2]);
        var workWidth = (right.x - left.x) / camera.pixelWidth * viewportWidth;
        Assert.That(visibleWorldWidth / workWidth,
            Is.GreaterThan(rawId == "raw-stone.material.duan.bar" ? .1f : .2f), designId);
        Assert.That(visibleWorldWidth, Is.LessThanOrEqualTo(workWidth + .01f), designId + " exceeds its centered work area.");

        var scene = ((MonoBehaviour)module).gameObject.scene;
        var guides = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<LineRenderer>(true))
            .Where(line => line.name.StartsWith("GuideStroke"))
            .ToArray();
        var toleranceGuides = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<LineRenderer>(true))
            .Where(line => line.name.StartsWith("ToleranceStroke"))
            .ToArray();
        Assert.That(guides, Is.Not.Empty, designId);
        Assert.That(toleranceGuides, Has.Length.EqualTo(guides.Length), designId);
        Assert.That(guides.All(line => line.startWidth < toleranceGuides[0].startWidth), Is.True, designId);
        Assert.That(guides.All(line => line.numCapVertices == 8 && line.numCornerVertices == 8), Is.True, designId);
        Assert.That(toleranceGuides.All(line => line.startColor.a <= .21f), Is.True, designId);
        var advance = module.GetType().GetMethod("OnStepCompleted", BindingFlags.Instance | BindingFlags.NonPublic);
        for (var index = 0; index < expectedFrames.Count; index++)
        {
            advance.Invoke(module, new object[] { 100f });
            Assert.That(framePlayer.GetType().GetProperty("CurrentSprite")?.GetValue(framePlayer),
                Is.SameAs(expectedFrames[index]), $"{designId}: completed operation {index}");
        }
        var rear = GetField<SpriteRenderer>(framePlayer, "backRenderer");
        Assert.That(rear, Is.Not.Null);
        Assert.That(Vector3.Distance(rear.transform.position, renderer.transform.position), Is.LessThan(.001f), designId);
        Assert.That(Vector3.Distance(rear.transform.lossyScale, renderer.transform.lossyScale), Is.LessThan(.001f), designId);
        Assert.That(scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>(true))
            .Any(go => go.name == "ProgressBack" || go.name == "ProgressOuterFrame"), Is.False);
    }

    private static T GetField<T>(object target, string fieldName)
    {
        var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, fieldName);
        return (T)field.GetValue(target);
    }

    private static PolishingWaxingRequest ProcessRequest(ProductionStep step) => new(
        "production-1",
        Stone(),
        "design.plain-rectangle",
        "莲华",
        step,
        step == ProductionStep.Polishing
            ? new[]
            {
                new ProcessScoreSnapshot(ProductionStep.Design, "设计", 80),
                new ProcessScoreSnapshot(ProductionStep.Carving, "雕刻", 70)
            }
            : new[]
            {
                new ProcessScoreSnapshot(ProductionStep.Design, "设计", 80),
                new ProcessScoreSnapshot(ProductionStep.Carving, "雕刻", 70),
                new ProcessScoreSnapshot(ProductionStep.Polishing, "打磨", 60)
            });

    private sealed class SilentLogger : ISceneModuleLogger
    {
        public void Info(SceneId sceneId, string message) { }
        public void Error(SceneId sceneId, string message, System.Exception exception) { }
    }
}
}

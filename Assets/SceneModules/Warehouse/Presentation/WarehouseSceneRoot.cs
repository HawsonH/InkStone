using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameContent.Art;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Warehouse.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Warehouse
{
/// <summary>仓库仅呈现请求快照并返回用户选择；库存和路由由 GameFlow 处理。</summary>
public sealed class WarehouseSceneRoot : MonoBehaviour, ISceneModule<WarehouseRequest, WarehouseResult>
{
    private const int ColumnCount = 3;
    private const int MinimumSlots = 12;
    [SerializeField] private Sprite backgroundSprite;
    [SerializeField] private Sprite panelSprite;
    [SerializeField] private Sprite slotSprite;
    [SerializeField] private Sprite openIconSprite;
    [SerializeField] private ArtSpriteCatalog artCatalog;

    private readonly TaskCompletionSource<WarehouseResult> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<WarehouseItemSnapshot> visibleItems = new();
    private SceneModuleContext context;
    private WarehouseRequest request;
    private CancellationTokenRegistration cancellationRegistration;
    private Font chineseFont;
    private WarehouseItemKind category = WarehouseItemKind.Stone;
    private WarehouseItemSnapshot selectedItem;
    private ScrollRect scrollRect;
    private Button[] categoryButtons;
    private Text[] categoryLabels;
    private Text selectedSummary;
    private Button openButton;
    private bool completed;

    public SceneId Id => WarehouseSceneId.Value;
    public Task<WarehouseResult> Completion => completion.Task;

    public void Initialize(SceneModuleContext sceneContext)
    {
        context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
        if (context.SceneId != Id) throw new ArgumentException("Warehouse scene id does not match its navigation context.", nameof(sceneContext));
    }

    public void Initialize(SceneModuleContext sceneContext, WarehouseRequest sceneRequest)
    {
        if (!ReferenceEquals(context, sceneContext)) throw new InvalidOperationException("Initialize(context) must run before request initialization.");
        request = sceneRequest ?? throw new ArgumentNullException(nameof(sceneRequest));
    }

    void ISceneModule.Start()
    {
        if (context == null || request == null) throw new InvalidOperationException("Warehouse must receive a request before it starts.");
        BuildPage();
        cancellationRegistration = context.CancellationToken.Register(Cancel);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && !completed) Cancel();
    }

    private void BuildPage()
    {
        chineseFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Noto Sans CJK SC", "PingFang SC" }, 28)
            ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var canvas = CreateCanvas();
        var safeArea = new GameObject("SafeArea", typeof(RectTransform), typeof(WarehouseSafeArea));
        safeArea.transform.SetParent(canvas.transform, false);
        Stretch(safeArea.GetComponent<RectTransform>());

        var background = CreateImage(canvas.transform, "WarehouseBackground", backgroundSprite, new Color(.22f, .15f, .09f, 1));
        Stretch(background.rectTransform);
        background.preserveAspect = false;
        var dimmer = CreateImage(canvas.transform, "BackgroundDimmer", null, new Color(.08f, .05f, .025f, .34f));
        Stretch(dimmer.rectTransform);

        CreateText(safeArea.transform, "Title", "仓库", new Vector2(0, 800), new Vector2(470, 76), 48, FontStyle.Bold);
        var panel = CreatePanel(safeArea.transform, "WarehousePanel", new Vector2(0, -25), new Vector2(960, 1580), new Color(1, 1, 1, .96f), panelSprite);
        CreateCategoryTabs(panel.transform);
        CreateInventoryGrid(panel.transform);
        CreateFooter(panel.transform);
        SelectInitialCategory();
    }

    private Canvas CreateCanvas()
    {
        var owner = new GameObject("WarehouseCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = owner.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        var scaler = owner.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .65f;
        return canvas;
    }

    private void CreateCategoryTabs(Transform parent)
    {
        categoryButtons = new Button[3];
        categoryLabels = new Text[3];
        var kinds = new[] { WarehouseItemKind.Stone, WarehouseItemKind.InProgressInkstone, WarehouseItemKind.FinishedInkstone };
        for (var index = 0; index < kinds.Length; index++)
        {
            var kind = kinds[index];
            var button = CreateButton(parent, "Category_" + kind, string.Empty, new Vector2(-310 + index * 310, 640), new Vector2(280, 108), new Color(.64f, .56f, .43f, .96f), panelSprite);
            var label = button.GetComponentInChildren<Text>();
            categoryButtons[index] = button;
            categoryLabels[index] = label;
            button.onClick.AddListener(() => SelectCategory(kind));
        }
    }

    private void CreateInventoryGrid(Transform parent)
    {
        var viewport = CreatePanel(parent, "GridViewport", new Vector2(0, 40), new Vector2(852, 1100), new Color(0.21f, 0.15f, 0.09f, .24f));
        viewport.AddComponent<Mask>().showMaskGraphic = false;
        var scroll = viewport.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        var content = new GameObject("GridContent", typeof(RectTransform), typeof(GridLayoutGroup));
        content.transform.SetParent(viewport.transform, false);
        var contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(.5f, 1); contentRect.anchorMax = new Vector2(.5f, 1); contentRect.pivot = new Vector2(.5f, 1);
        var grid = content.GetComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = ColumnCount;
        grid.cellSize = new Vector2(260, 254);
        grid.spacing = new Vector2(20, 20);
        grid.padding = new RectOffset(16, 16, 16, 16);
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = contentRect;
        scrollRect = scroll;
    }

    private void CreateFooter(Transform parent)
    {
        selectedSummary = CreateText(parent, "SelectedSummary", "请选择一件物品。", new Vector2(0, -570), new Vector2(760, 86), 25, FontStyle.Normal);
        var back = CreateButton(parent, "ReturnButton", "返回", new Vector2(-225, -695), new Vector2(360, 112), new Color(.50f, .43f, .34f, .98f), panelSprite);
        back.onClick.AddListener(Cancel);
        openButton = CreateButton(parent, "OpenButton", "打开", new Vector2(225, -695), new Vector2(360, 112), new Color(.61f, .35f, .25f, .98f), panelSprite);
        openButton.onClick.AddListener(OpenSelected);
        if (openIconSprite != null)
        {
            var icon = CreateImage(openButton.transform, "OpenIcon", openIconSprite, Color.white);
            Place(icon.rectTransform, new Vector2(-110, 0), new Vector2(45, 45)); icon.preserveAspect = true;
        }
    }

    private void SelectInitialCategory()
    {
        if (Count(WarehouseItemKind.Stone) == 0)
        {
            category = Count(WarehouseItemKind.InProgressInkstone) > 0 ? WarehouseItemKind.InProgressInkstone : WarehouseItemKind.FinishedInkstone;
        }
        RefreshCategory();
    }

    private void SelectCategory(WarehouseItemKind value)
    {
        if (completed || category == value) return;
        category = value;
        selectedItem = null;
        RefreshCategory();
    }

    private void RefreshCategory()
    {
        visibleItems.Clear();
        visibleItems.AddRange(request.Items.Where(item => item.Kind == category));
        visibleItems.Sort(CompareItems);
        UpdateTabs();
        RebuildGrid();
        RefreshSelection();
        Canvas.ForceUpdateCanvases();
        if (scrollRect != null) scrollRect.verticalNormalizedPosition = 1f;
    }

    private void UpdateTabs()
    {
        var kinds = new[] { WarehouseItemKind.Stone, WarehouseItemKind.InProgressInkstone, WarehouseItemKind.FinishedInkstone };
        for (var index = 0; index < kinds.Length; index++)
        {
            var active = kinds[index] == category;
            categoryButtons[index].GetComponent<Image>().color = active ? new Color(.70f, .35f, .20f, 1) : new Color(.54f, .48f, .37f, .96f);
            categoryLabels[index].text = $"{CategoryName(kinds[index])}\n{Count(kinds[index])} 件";
        }
    }

    private void RebuildGrid()
    {
        var content = scrollRect.content;
        for (var index = content.childCount - 1; index >= 0; index--) Destroy(content.GetChild(index).gameObject);
        var slotCount = Math.Max(MinimumSlots, visibleItems.Count);
        for (var index = 0; index < slotCount; index++) CreateSlot(content, index < visibleItems.Count ? visibleItems[index] : null);
        var rows = Mathf.CeilToInt(slotCount / (float)ColumnCount);
        content.sizeDelta = new Vector2(0, rows * 254 + Math.Max(0, rows - 1) * 20 + 32);
    }

    private void CreateSlot(Transform parent, WarehouseItemSnapshot item)
    {
        var card = CreatePanel(parent, item == null ? "EmptySlot" : "Item_" + item.ItemId, Vector2.zero, new Vector2(260, 254), Color.white, slotSprite);
        var image = card.GetComponent<Image>(); image.type = slotSprite == null ? Image.Type.Simple : Image.Type.Sliced;
        if (item == null) { image.color = new Color(1, 1, 1, .52f); return; }
        var button = card.AddComponent<Button>(); button.targetGraphic = image;
        var visual = CreateImage(card.transform, "Visual", WarehouseItemVisualResolver.Resolve(artCatalog, item), Color.white);
        Place(visual.rectTransform, new Vector2(0, 42), new Vector2(190, 130)); visual.preserveAspect = true;
        CreateText(card.transform, "Name", ItemPrimaryText(item), new Vector2(0, -62), new Vector2(224, 40), 20, FontStyle.Bold);
        CreateText(card.transform, "Detail", ItemSecondaryText(item), new Vector2(0, -103), new Vector2(224, 32), 18, FontStyle.Normal, TextAnchor.MiddleCenter, new Color(.29f, .20f, .14f));
        var highlight = CreateImage(card.transform, "Selection", null, new Color(.84f, .47f, .16f, .52f));
        Stretch(highlight.rectTransform); highlight.raycastTarget = false; highlight.gameObject.SetActive(ReferenceEquals(item, selectedItem));
        button.onClick.AddListener(() => { selectedItem = item; RefreshCategory(); });
    }

    private void RefreshSelection()
    {
        if (selectedItem == null)
        {
            selectedSummary.text = visibleItems.Count == 0 ? $"{CategoryName(category)}为空。" : "请选择一件物品。";
            openButton.interactable = false;
            return;
        }

        selectedSummary.text = selectedItem.Kind switch
        {
            WarehouseItemKind.Stone => $"已选择：{selectedItem.DisplayName} · {selectedItem.SourceStone?.GradeDisplayName}",
            WarehouseItemKind.InProgressInkstone => $"已选择：{selectedItem.DesignDisplayName} · {StepName(selectedItem.CurrentStep.Value)}",
            WarehouseItemKind.FinishedInkstone => $"已选择：{selectedItem.DesignDisplayName} · {selectedItem.QualityDisplayName} · {selectedItem.TotalScore}/100",
            _ => string.Empty
        };
        openButton.interactable = true;
    }

    private void OpenSelected()
    {
        if (completed || selectedItem == null) return;
        Complete(WarehouseResult.ItemSelected(selectedItem.ItemId, selectedItem.Kind));
    }

    private int Count(WarehouseItemKind kind) => request.Items.Count(item => item.Kind == kind);
    private static string CategoryName(WarehouseItemKind kind) => kind switch
    {
        WarehouseItemKind.Stone => "原石",
        WarehouseItemKind.InProgressInkstone => "在制砚",
        WarehouseItemKind.FinishedInkstone => "成品砚",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };
    private static string ItemPrimaryText(WarehouseItemSnapshot item) => item.Kind == WarehouseItemKind.Stone ? item.DisplayName : item.DesignDisplayName;
    private static string ItemSecondaryText(WarehouseItemSnapshot item) => item.Kind switch
    {
        WarehouseItemKind.Stone => item.SourceStone?.GradeDisplayName ?? "原石",
        WarehouseItemKind.InProgressInkstone => StepName(item.CurrentStep.Value),
        WarehouseItemKind.FinishedInkstone => $"{item.QualityDisplayName} · {item.TotalScore}/100",
        _ => string.Empty
    };
    private static string StepName(ProductionStep step) => step switch
    {
        ProductionStep.Design => "待设计",
        ProductionStep.Carving => "雕刻",
        ProductionStep.Polishing => "打磨",
        ProductionStep.Waxing => "上蜡",
        ProductionStep.Settlement => "待结算",
        _ => throw new ArgumentOutOfRangeException(nameof(step), step, null)
    };
    private static int CompareItems(WarehouseItemSnapshot left, WarehouseItemSnapshot right)
    {
        var difference = left.Kind switch
        {
            WarehouseItemKind.Stone => (right.SourceStone?.BaseScore ?? 0).CompareTo(left.SourceStone?.BaseScore ?? 0),
            WarehouseItemKind.InProgressInkstone => (right.CurrentStep.Value).CompareTo(left.CurrentStep.Value),
            WarehouseItemKind.FinishedInkstone => (right.TotalScore ?? 0).CompareTo(left.TotalScore ?? 0),
            _ => 0
        };
        return difference != 0 ? difference : string.CompareOrdinal(left.ItemId, right.ItemId);
    }

    private Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
    {
        var owner = new GameObject(name, typeof(RectTransform), typeof(Image)); owner.transform.SetParent(parent, false);
        var image = owner.GetComponent<Image>(); image.sprite = sprite; image.color = color; return image;
    }
    private GameObject CreatePanel(Transform parent, string name, Vector2 position, Vector2 size, Color color, Sprite sprite = null)
    {
        var image = CreateImage(parent, name, sprite, color); Place(image.rectTransform, position, size); return image.gameObject;
    }
    private Text CreateText(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, FontStyle style = FontStyle.Normal, TextAnchor alignment = TextAnchor.MiddleCenter, Color? color = null)
    {
        var owner = new GameObject(name, typeof(RectTransform), typeof(Text)); owner.transform.SetParent(parent, false);
        var text = owner.GetComponent<Text>(); text.font = chineseFont; text.text = value; text.fontSize = fontSize; text.fontStyle = style; text.alignment = alignment;
        text.color = color ?? new Color(.18f, .13f, .09f); text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate; Place(text.rectTransform, position, size); return text;
    }
    private Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size, Color color, Sprite sprite = null)
    {
        var panel = CreatePanel(parent, name, position, size, color, sprite); var image = panel.GetComponent<Image>(); if (sprite != null) image.type = Image.Type.Sliced;
        var button = panel.AddComponent<Button>(); button.targetGraphic = image; var text = CreateText(panel.transform, "Label", label, Vector2.zero, size, 28, FontStyle.Bold); Stretch(text.rectTransform); return button;
    }
    private static void Place(RectTransform rect, Vector2 position, Vector2 size) { rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, .5f); rect.sizeDelta = size; rect.anchoredPosition = position; }
    private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    private void Cancel() => Complete(WarehouseResult.Cancelled());
    private void Complete(WarehouseResult result) { if (completed) return; completed = true; cancellationRegistration.Dispose(); completion.TrySetResult(result); }
    public void Dispose() => Cancel();
    private void OnDestroy() { cancellationRegistration.Dispose(); if (!completed) completion.TrySetResult(WarehouseResult.Cancelled()); if (chineseFont != null) Destroy(chineseFont); }
}
}
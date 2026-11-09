using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameContent.Art;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Warehouse.Contracts;
using InkStone.Shared;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace InkStone.SceneModules.Warehouse
{
/// <summary>仓库只绑定场景内已制作的控件，并把可继续加工的物品选择交还给 GameFlow。</summary>
public sealed class WarehouseSceneRoot : MonoBehaviour, ISceneModule<WarehouseRequest, WarehouseResult>
{
    private const int MinimumSlots = 12;

    [Header("Scene-authored UI")]
    [SerializeField] private Canvas warehouseCanvas;
    [SerializeField] private ScrollRect inventoryScrollRect;
    [SerializeField] private RectTransform inventoryContent;
    [SerializeField] private WarehouseItemSlotView slotPrefab;
    [SerializeField] private List<WarehouseItemSlotView> slotViews = new();
    [SerializeField] private Button[] categoryButtons;
    [SerializeField] private Text[] categoryLabels;
    [SerializeField] private Text[] categoryCounts;
    [SerializeField] private Text feedbackText;
    [SerializeField] private Button returnButton;
    [SerializeField] private Button openButton;
    [SerializeField] private WarehouseFinishedDetailView finishedDetailView;

    [Header("Content")]
    [SerializeField] private ArtSpriteCatalog artCatalog;

    private readonly TaskCompletionSource<WarehouseResult> completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<WarehouseItemSnapshot> visibleItems = new();
    private SceneModuleContext context;
    private WarehouseRequest request;
    private CancellationTokenRegistration cancellationRegistration;
    private Font chineseFont;
    private WarehouseItemKind category = WarehouseItemKind.Stone;
    private WarehouseItemSnapshot selectedItem;
    private bool completed;

    public SceneId Id => WarehouseSceneId.Value;
    public Task<WarehouseResult> Completion => completion.Task;

    public void Initialize(SceneModuleContext sceneContext)
    {
        context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
        if (context.SceneId != Id)
        {
            throw new ArgumentException("Warehouse scene id does not match its navigation context.", nameof(sceneContext));
        }
    }

    public void Initialize(SceneModuleContext sceneContext, WarehouseRequest sceneRequest)
    {
        if (!ReferenceEquals(context, sceneContext))
        {
            throw new InvalidOperationException("Initialize(context) must run before request initialization.");
        }

        request = sceneRequest ?? throw new ArgumentNullException(nameof(sceneRequest));
    }

    void ISceneModule.Start()
    {
        if (context == null || request == null)
        {
            throw new InvalidOperationException("Warehouse must receive a request before it starts.");
        }

        RequireSceneReferences();
        SceneModuleViewport.EnsureCamera(gameObject.scene);
        SceneModuleViewport.EnsureCover(gameObject.scene, "WarehouseBackground");
        ApplyChineseFont();
        RegisterSceneControls();
        finishedDetailView.Hide();
        SelectInitialCategory();
        cancellationRegistration = context.CancellationToken.Register(CancelFromFlow);
    }

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame != true || completed)
        {
            return;
        }

        if (finishedDetailView.IsVisible)
        {
            finishedDetailView.Hide();
            return;
        }

        ReturnToHome();
    }

    private void RegisterSceneControls()
    {
        var kinds = CategoryKinds();
        for (var index = 0; index < kinds.Length; index++)
        {
            var kind = kinds[index];
            categoryButtons[index].onClick.RemoveAllListeners();
            categoryButtons[index].onClick.AddListener(() => SelectCategory(kind));
        }

        returnButton.onClick.RemoveAllListeners();
        returnButton.onClick.AddListener(ReturnToHome);
        openButton.onClick.RemoveAllListeners();
        openButton.onClick.AddListener(OpenSelected);
    }

    private void SelectInitialCategory()
    {
        var requestedItem = string.IsNullOrWhiteSpace(request.InitialItemId)
            ? null
            : request.Items.FirstOrDefault(item => item.ItemId == request.InitialItemId);
        if (requestedItem != null)
        {
            category = requestedItem.Kind;
            selectedItem = requestedItem;
        }
        else if (request.InitialCategory.HasValue)
        {
            category = request.InitialCategory.Value;
        }
        else if (Count(WarehouseItemKind.Stone) == 0)
        {
            category = Count(WarehouseItemKind.InProgressInkstone) > 0
                ? WarehouseItemKind.InProgressInkstone
                : WarehouseItemKind.FinishedInkstone;
        }

        RefreshCategory(true);
        if (requestedItem != null)
        {
            ScrollToSelected();
        }
    }

    private void SelectCategory(WarehouseItemKind value)
    {
        if (completed || category == value)
        {
            return;
        }

        category = value;
        selectedItem = null;
        finishedDetailView.Hide();
        RefreshCategory(true);
    }

    private void RefreshCategory(bool resetScroll)
    {
        visibleItems.Clear();
        visibleItems.AddRange(request.Items.Where(item => item.Kind == category));
        visibleItems.Sort(CompareItems);
        UpdateTabs();
        BindSlots();
        RefreshSelection();
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(inventoryContent);
        if (resetScroll)
        {
            inventoryScrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private void UpdateTabs()
    {
        var kinds = CategoryKinds();
        for (var index = 0; index < kinds.Length; index++)
        {
            var active = kinds[index] == category;
            categoryButtons[index].targetGraphic.color = active
                ? new Color(.72f, .86f, .84f, 1f)
                : Color.white;
            if (categoryCounts != null && index < categoryCounts.Length && categoryCounts[index] != null)
            {
                InkStone.Shared.LocalizedText.Set(categoryLabels[index], CategoryName(kinds[index]));
                InkStone.Shared.LocalizedText.Set(categoryCounts[index], "{0} 件", Count(kinds[index]));
            }
            else InkStone.Shared.LocalizedText.Set(categoryLabels[index], "{0}\n{1} 件", CategoryName(kinds[index]), Count(kinds[index]));
        }
    }

    private void BindSlots()
    {
        var requiredCount = Math.Max(MinimumSlots, visibleItems.Count);
        EnsureSlotCount(requiredCount);

        for (var index = 0; index < slotViews.Count; index++)
        {
            var slot = slotViews[index];
            var visible = index < requiredCount;
            slot.gameObject.SetActive(visible);
            if (!visible)
            {
                slot.Clear();
                continue;
            }

            if (index >= visibleItems.Count)
            {
                slot.Clear();
                continue;
            }

            var item = visibleItems[index];
            slot.Bind(
                item,
                WarehouseItemVisualResolver.Resolve(artCatalog, item),
                SelectItem,
                OpenItem);
            slot.SetSelected(ReferenceEquals(item, selectedItem));
        }
    }

    private void EnsureSlotCount(int requiredCount)
    {
        while (slotViews.Count < requiredCount)
        {
            var slot = Instantiate(slotPrefab, inventoryContent);
            slot.name = $"WarehouseItemSlot_{slotViews.Count + 1:00}";
            slotViews.Add(slot);
        }
    }

    private void SelectItem(WarehouseItemSnapshot item)
    {
        if (completed)
        {
            return;
        }

        selectedItem = item;
        foreach (var slot in slotViews)
        {
            slot.SetSelected(ReferenceEquals(slot.Item, selectedItem));
        }

        RefreshSelection();
    }

    private void RefreshSelection()
    {
        InkStone.Shared.LocalizedText.Set(feedbackText, request.FeedbackMessage ?? string.Empty);
        openButton.interactable = selectedItem != null;
    }

    private void ScrollToSelected()
    {
        var index = visibleItems.IndexOf(selectedItem);
        if (index < 0)
        {
            return;
        }

        const int columns = 3;
        const int visibleRows = 4;
        var totalRows = Mathf.CeilToInt(Mathf.Max(MinimumSlots, visibleItems.Count) / (float)columns);
        if (totalRows <= visibleRows)
        {
            inventoryScrollRect.verticalNormalizedPosition = 1f;
            return;
        }

        var selectedRow = index / columns;
        inventoryScrollRect.verticalNormalizedPosition =
            1f - Mathf.Clamp01(selectedRow / (float)(totalRows - visibleRows));
    }

    private void OpenSelected()
    {
        if (completed || selectedItem == null)
        {
            return;
        }

        if (selectedItem.Kind == WarehouseItemKind.FinishedInkstone)
        {
            finishedDetailView.Show(
                selectedItem,
                WarehouseItemVisualResolver.Resolve(artCatalog, selectedItem),
                RequestSale);
            return;
        }

        LockNavigationControls();
        Complete(WarehouseResult.ItemSelected(selectedItem.ItemId, selectedItem.Kind));
    }

    private void OpenItem(WarehouseItemSnapshot item)
    {
        if (completed || item == null) return;
        selectedItem = item;
        OpenSelected();
    }

    private void RequestSale(WarehouseItemSnapshot item)
    {
        if (completed || item == null || item.Kind != WarehouseItemKind.FinishedInkstone) return;
        LockNavigationControls();
        Complete(WarehouseResult.SaleRequested(item.ItemId));
    }

    private void ReturnToHome()
    {
        if (completed)
        {
            return;
        }

        LockNavigationControls();
        Complete(WarehouseResult.Cancelled());
    }

    private void LockNavigationControls()
    {
        openButton.interactable = false;
        returnButton.interactable = false;
        foreach (var button in categoryButtons)
        {
            button.interactable = false;
        }

        foreach (var slot in slotViews)
        {
            slot.SetInteractable(false);
        }
    }

    private void ApplyChineseFont()
    {
        chineseFont = InkStone.Shared.UI.UiTheme.SharedFont;
        foreach (var text in warehouseCanvas.GetComponentsInChildren<Text>(true))
        {
            text.font = chineseFont;
        }

        finishedDetailView.SetFont(chineseFont);
    }

    private void RequireSceneReferences()
    {
        if (warehouseCanvas == null || inventoryScrollRect == null || inventoryContent == null ||
            slotPrefab == null || feedbackText == null || returnButton == null || openButton == null ||
            finishedDetailView == null || artCatalog == null)
        {
            throw new InvalidOperationException("Warehouse scene requires all authored UI and content references.");
        }

        if (categoryButtons == null || categoryButtons.Length != 3 ||
            categoryLabels == null || categoryLabels.Length != 3)
        {
            throw new InvalidOperationException("Warehouse scene requires exactly three category controls.");
        }

        if (slotViews == null || slotViews.Count < MinimumSlots || slotViews.Any(slot => slot == null))
        {
            throw new InvalidOperationException("Warehouse scene requires at least twelve authored item slots.");
        }
    }

    private int Count(WarehouseItemKind kind) => request.Items.Count(item => item.Kind == kind);

    private static WarehouseItemKind[] CategoryKinds() => new[]
    {
        WarehouseItemKind.Stone,
        WarehouseItemKind.InProgressInkstone,
        WarehouseItemKind.FinishedInkstone
    };

    private static string CategoryName(WarehouseItemKind kind) => kind switch
    {
        WarehouseItemKind.Stone => "原石",
        WarehouseItemKind.InProgressInkstone => "在制砚",
        WarehouseItemKind.FinishedInkstone => "成品砚",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    private static int CompareItems(WarehouseItemSnapshot left, WarehouseItemSnapshot right)
    {
        var difference = left.Kind switch
        {
            WarehouseItemKind.Stone =>
                (right.SourceStone?.BaseScore ?? 0).CompareTo(left.SourceStone?.BaseScore ?? 0),
            WarehouseItemKind.InProgressInkstone =>
                right.CurrentStep.Value.CompareTo(left.CurrentStep.Value),
            WarehouseItemKind.FinishedInkstone =>
                (right.TotalScore ?? 0).CompareTo(left.TotalScore ?? 0),
            _ => 0
        };
        return difference != 0 ? difference : string.CompareOrdinal(left.ItemId, right.ItemId);
    }

    private void CancelFromFlow() => Complete(WarehouseResult.Cancelled());

    private void Complete(WarehouseResult result)
    {
        if (completed)
        {
            return;
        }

        completed = true;
        cancellationRegistration.Dispose();
        completion.TrySetResult(result);
    }

    public void Dispose() => CancelFromFlow();

    private void OnDestroy()
    {
        cancellationRegistration.Dispose();
        if (!completed)
        {
            completion.TrySetResult(WarehouseResult.Cancelled());
        }

    }
}
}

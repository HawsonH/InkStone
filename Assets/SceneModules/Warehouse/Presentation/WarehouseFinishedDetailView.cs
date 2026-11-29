using System;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Warehouse.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Warehouse
{
public sealed class WarehouseFinishedDetailView : MonoBehaviour
{
    [SerializeField] private GameObject overlay;
    [SerializeField] private Image itemImage;
    [SerializeField] private Text nameText;
    [SerializeField] private Text materialText;
    [SerializeField] private Text designText;
    [SerializeField] private Text scoreText;
    [SerializeField] private Text resultText;
    [SerializeField] private Text saleButtonText;
    [SerializeField] private Button saleButton;
    [SerializeField] private Button closeButton;

    private WarehouseItemSnapshot item;
    private Action<WarehouseItemSnapshot> saleRequested;

    public bool IsVisible => overlay != null && overlay.activeSelf;

    private void Awake()
    {
        closeButton.onClick.RemoveListener(Hide);
        closeButton.onClick.AddListener(Hide);
        saleButton.onClick.RemoveListener(RequestSale);
        saleButton.onClick.AddListener(RequestSale);
    }

    public void Show(WarehouseItemSnapshot item, Sprite visual, Action<WarehouseItemSnapshot> onSaleRequested)
    {
        if (item == null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        if (item.Kind != WarehouseItemKind.FinishedInkstone)
        {
            throw new ArgumentException("Only finished inkstones can be shown in the finished detail view.", nameof(item));
        }

        this.item = item;
        saleRequested = onSaleRequested ?? throw new ArgumentNullException(nameof(onSaleRequested));
        itemImage.sprite = visual;
        itemImage.gameObject.SetActive(visual != null);
        InkStone.Shared.LocalizedText.Set(nameText, item.DisplayName);
        InkStone.Shared.LocalizedText.Set(materialText, "石材：{0} · {1}", item.SourceStone?.MaterialDisplayName ?? "--", item.SourceStone?.GradeDisplayName ?? "--");
        InkStone.Shared.LocalizedText.Set(designText, "纹样：{0}", item.DesignDisplayName ?? "--");
        InkStone.Shared.LocalizedText.Set(scoreText, "设计 {0}    雕刻 {1}\n打磨 {2}    上蜡 {3}",
            ScoreFor(item, ProductionStep.Design), ScoreFor(item, ProductionStep.Carving),
            ScoreFor(item, ProductionStep.Polishing), ScoreFor(item, ProductionStep.Waxing));
        InkStone.Shared.LocalizedText.Set(resultText, "最终评价：{0}\n总分：{1}/100    价值：{2}",
            item.QualityDisplayName ?? "--", item.TotalScore?.ToString() ?? "--", item.Value?.ToString() ?? "--");
        InkStone.Shared.LocalizedText.Set(saleButtonText, "出售");
        saleButton.interactable = item.Value > 0;
        closeButton.interactable = true;
        overlay.SetActive(true);
        overlay.transform.SetAsLastSibling();
    }

    public void Hide()
    {
        if (overlay != null)
        {
            overlay.SetActive(false);
        }
    }

    private void RequestSale()
    {
        if (item == null || !saleButton.interactable) return;
        saleButton.interactable = false;
        closeButton.interactable = false;
        saleRequested?.Invoke(item);
    }

    public void SetFont(Font font)
    {
        if (font == null)
        {
            return;
        }

        nameText.font = font;
        materialText.font = font;
        designText.font = font;
        scoreText.font = font;
        resultText.font = font;
        saleButtonText.font = font;
        var label = closeButton.GetComponentInChildren<Text>(true);
        if (label != null)
        {
            label.font = font;
        }
    }

    private static string ScoreFor(WarehouseItemSnapshot item, ProductionStep step)
    {
        foreach (var score in item.ProcessScores)
        {
            if (score.Step == step)
            {
                return score.Score.ToString();
            }
        }

        return "--";
    }

    private void OnDestroy()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(Hide);
        }
        if (saleButton != null)
        {
            saleButton.onClick.RemoveListener(RequestSale);
        }
    }
}
}

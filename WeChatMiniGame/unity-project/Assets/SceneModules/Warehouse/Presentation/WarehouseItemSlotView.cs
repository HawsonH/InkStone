using System;
using InkStone.SceneModules.Warehouse.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Warehouse
{
public sealed class WarehouseItemSlotView : MonoBehaviour
{
    [SerializeField] private Image frameImage;
    [SerializeField] private Image itemImage;
    [SerializeField] private Image selectionImage;
    [SerializeField] private Button selectButton;

    private Action<WarehouseItemSnapshot> selected;
    private Action<WarehouseItemSnapshot> opened;
    private float lastClickTime = float.NegativeInfinity;
    private const float DoubleClickInterval = .35f;

    public WarehouseItemSnapshot Item { get; private set; }

    public void Bind(
        WarehouseItemSnapshot item,
        Sprite visual,
        Action<WarehouseItemSnapshot> onSelected,
        Action<WarehouseItemSnapshot> onOpened)
    {
        Item = item ?? throw new ArgumentNullException(nameof(item));
        selected = onSelected ?? throw new ArgumentNullException(nameof(onSelected));
        opened = onOpened ?? throw new ArgumentNullException(nameof(onOpened));
        lastClickTime = float.NegativeInfinity;
        itemImage.sprite = visual;
        itemImage.gameObject.SetActive(visual != null);
        frameImage.color = Color.white;
        selectButton.interactable = true;
        selectButton.onClick.RemoveListener(NotifySelected);
        selectButton.onClick.AddListener(NotifySelected);
    }

    public void Clear()
    {
        Item = null;
        selected = null;
        opened = null;
        lastClickTime = float.NegativeInfinity;
        itemImage.sprite = null;
        itemImage.gameObject.SetActive(false);
        selectionImage.gameObject.SetActive(false);
        frameImage.color = new Color(1f, 1f, 1f, .52f);
        selectButton.interactable = false;
        selectButton.onClick.RemoveListener(NotifySelected);
    }

    public void SetSelected(bool value)
    {
        selectionImage.gameObject.SetActive(Item != null && value);
    }

    public void SetInteractable(bool value)
    {
        selectButton.interactable = Item != null && value;
    }

    private void NotifySelected()
    {
        if (Item != null)
        {
            selected?.Invoke(Item);
            var now = Time.unscaledTime;
            if (now - lastClickTime <= DoubleClickInterval)
            {
                lastClickTime = float.NegativeInfinity;
                opened?.Invoke(Item);
                return;
            }

            lastClickTime = now;
        }
    }

    private void OnDestroy()
    {
        if (selectButton != null)
        {
            selectButton.onClick.RemoveListener(NotifySelected);
        }
    }
}
}

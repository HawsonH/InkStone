using System;
using InkStone.SceneModules.Shop.Contracts;
using InkStone.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Shop
{
    public sealed class ShopProductView : MonoBehaviour
    {
        [SerializeField] private Image thumbnail;
        [SerializeField] private Image selection;
        [SerializeField] private Text nameText;
        [SerializeField] private Text valueText;
        [SerializeField] private Button chooseButton;
        private Action choose;
        private void Awake() => chooseButton.onClick.AddListener(Choose);
        public void Bind(ShopItemSnapshot item, Sprite sprite, bool selected, Action onChoose)
        {
            thumbnail.sprite = sprite;
            thumbnail.color = Color.white;
            thumbnail.enabled = sprite != null;
            selection.enabled = selected;
            LocalizedText.Set(nameText, item.Inkstone.DesignDisplayName);
            LocalizedText.Set(valueText, "{0} 银两", item.SalePrice);
            choose = onChoose;
        }
        private void Choose() => choose?.Invoke();
    }
}

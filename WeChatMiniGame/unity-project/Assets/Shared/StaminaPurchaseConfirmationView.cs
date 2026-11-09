using System;
using UnityEngine;
using UnityEngine.UI;
using InkStone.Shared.UI;

namespace InkStone.Shared
{
    /// <summary>Reusable modal presentation only. Scene roots own all business decisions.</summary>
    public sealed class StaminaPurchaseConfirmationView : MonoBehaviour
    {
        [SerializeField] Button _confirmButton;
        [SerializeField] Button _cancelButton;
        [SerializeField] Text _messageText;
        Action _onConfirm;
        Action _onCancel;

        public bool IsVisible => gameObject.activeSelf;

        private void Awake()
        {
            LocalizedText.Set(_confirmButton.GetComponentInChildren<Text>(true), "确认");
            LocalizedText.Set(_cancelButton.GetComponentInChildren<Text>(true), "取消");
            _confirmButton.onClick.AddListener(Confirm);
            _cancelButton.onClick.AddListener(Cancel);
        }

        public static StaminaPurchaseConfirmationView GetOrCreate(MonoBehaviour owner)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            var existing = owner.GetComponentInChildren<StaminaPurchaseConfirmationView>(true);
            if (existing != null) return existing;

            Canvas canvas = null;
            foreach (var root in owner.gameObject.scene.GetRootGameObjects())
            {
                var authored = root.GetComponentInChildren<StaminaPurchaseConfirmationView>(true);
                if (authored != null) return authored;
                if (canvas == null) canvas = root.GetComponentInChildren<Canvas>(true);
            }
            if (canvas == null) throw new InvalidOperationException("体力购买弹层需要一个 Canvas。");
            var prefab = Resources.Load<StaminaPurchaseConfirmationView>("UI/StaminaPurchaseConfirmation");
            if (prefab == null) throw new InvalidOperationException("Missing shared stamina confirmation prefab.");
            var result = Instantiate(prefab, canvas.transform, false);
            result.gameObject.SetActive(false);
            return result;
        }

        public void Show(string message, bool canConfirm, Action onConfirm, Action onCancel, params object[] arguments)
        {
            _onConfirm = onConfirm;
            _onCancel = onCancel;
            InkStone.Shared.LocalizedText.Set(_messageText, message ?? string.Empty, arguments);
            _confirmButton.interactable = canConfirm;
            _cancelButton.interactable = true;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        public void SetBusy(string message)
        {
            InkStone.Shared.LocalizedText.Set(_messageText, message ?? string.Empty);
            _confirmButton.interactable = false;
            _cancelButton.interactable = false;
        }

        public void Hide()
        {
            _onConfirm = null;
            _onCancel = null;
            gameObject.SetActive(false);
        }

        void Confirm()
        {
            if (!_confirmButton.interactable) return;
            var callback = _onConfirm;
            _onConfirm = null;
            callback?.Invoke();
        }

        void Cancel()
        {
            if (_cancelButton.interactable) _onCancel?.Invoke();
        }

    }
}

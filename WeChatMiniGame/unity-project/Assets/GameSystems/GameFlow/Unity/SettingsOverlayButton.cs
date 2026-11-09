using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.GameSystems.GameFlow.Unity
{
public sealed class SettingsOverlayButton : MonoBehaviour
{
    [SerializeField] private Button button;
    private Func<Task> _open;

    public Button Button => button;

    public void Initialize(Func<Task> open)
    {
        _open = open ?? throw new ArgumentNullException(nameof(open));
        button ??= GetComponent<Button>();
        button.onClick.RemoveListener(Open);
        button.onClick.AddListener(Open);
    }

    private async void Open()
    {
        if (_open == null || !button.interactable) return;
        await _open();
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(Open);
    }
}
}
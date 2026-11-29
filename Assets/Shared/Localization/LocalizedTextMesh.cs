using System;
using InkStone.Global.Contracts.Localization;
using UnityEngine;

namespace InkStone.Shared
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(TextMesh))]
    public sealed class LocalizedTextMesh : MonoBehaviour
    {
        [SerializeField] private string key = string.Empty;
        private object[] _arguments = Array.Empty<object>();
        private TextMesh _label;

        public void Bind(string sourceKey, params object[] arguments)
        {
            key = sourceKey ?? string.Empty;
            _arguments = arguments ?? Array.Empty<object>();
            Refresh();
        }

        private void OnEnable()
        {
            LanguageState.Changed += OnLanguageChanged;
            Refresh();
        }

        private void OnDisable() => LanguageState.Changed -= OnLanguageChanged;
        private void OnLanguageChanged(GameLanguage _) => Refresh();

        private void Refresh()
        {
            if (_label == null) _label = GetComponent<TextMesh>();
            var value = LocalizationService.Format(key, _arguments);
            if (_label.text != value) _label.text = value;
        }
    }
}

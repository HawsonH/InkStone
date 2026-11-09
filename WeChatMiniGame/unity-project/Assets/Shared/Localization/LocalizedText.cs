using System;
using InkStone.Global.Contracts.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.Shared
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string key = string.Empty;
        private object[] _arguments = Array.Empty<object>();
        private Text _label;

        public string Key => key;

        public static void Set(Text label, string sourceKey, params object[] arguments)
        {
            if (label == null) return;
            var binding = label.GetComponent<LocalizedText>() ?? label.gameObject.AddComponent<LocalizedText>();
            binding.Bind(sourceKey, arguments);
        }

        public static void Set(TextMesh label, string sourceKey, params object[] arguments)
        {
            if (label == null) return;
            var binding = label.GetComponent<LocalizedTextMesh>() ?? label.gameObject.AddComponent<LocalizedTextMesh>();
            binding.Bind(sourceKey, arguments);
        }

        public void Bind(string sourceKey, params object[] arguments)
        {
            key = sourceKey ?? string.Empty;
            _arguments = arguments ?? Array.Empty<object>();
            Refresh();
        }

        private void Awake()
        {
            _label = GetComponent<Text>();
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
            if (_label == null) _label = GetComponent<Text>();
            var value = LocalizationService.Format(key, _arguments);
            if (_label.text != value) _label.text = value;
        }
    }
}

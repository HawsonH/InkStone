using System;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Home.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkStone.SceneModules.Home
{
    /// <summary>
    /// 端砚作坊首页的竖屏黑盒展示层，同时实现既有 Home 模块的显式导航生命周期。
    /// 设置和展示数据仅存在于当前场景内存中。
    /// </summary>
    public sealed class HomeHubBlackBoxController : MonoBehaviour, ISceneModule<HomeRequest, HomeResult>
    {
        [Header("顶部与主功能")]
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button warehouseButton;
        [SerializeField] private Button mapButton;
        [SerializeField] private Button orderButton;
        [SerializeField] private Button marketButton;

        [Header("功能反馈")]
        [SerializeField] private CanvasGroup feedbackModal;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Button feedbackCloseButton;

        [Header("本地设置")]
        [SerializeField] private CanvasGroup settingsModal;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Text musicVolumeValueText;
        [SerializeField] private Slider soundVolumeSlider;
        [SerializeField] private Text soundVolumeValueText;
        [SerializeField] private Toggle uiSoundToggle;
        [SerializeField] private Text uiSoundStateText;
        [SerializeField] private Toggle vibrationToggle;
        [SerializeField] private Text vibrationStateText;
        [SerializeField] private Button settingsCloseButton;

        [Header("纯 UGUI 装饰动效")]
        [SerializeField] private RectTransform inkstoneGlow;
        [SerializeField] private RectTransform leftLantern;
        [SerializeField] private RectTransform rightLantern;
        [SerializeField] private Image[] dustMotes;

        private Font runtimeChineseFont;
        private Quaternion leftLanternBaseRotation;
        private Quaternion rightLanternBaseRotation;
        private readonly TaskCompletionSource<HomeResult> completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SceneModuleContext context;
        private HomeRequest request;
        private CancellationTokenRegistration cancellationRegistration;
        private bool initialized;
        private bool started;
        private bool disposed;

        public SceneId Id => HomeSceneId.Value;

        public Task<HomeResult> Completion => completion.Task;

        private void Awake()
        {
            ReplaceFontsForChineseText();

            leftLanternBaseRotation = leftLantern.localRotation;
            rightLanternBaseRotation = rightLantern.localRotation;

            settingsButton.onClick.AddListener(OpenSettings);
            warehouseButton.onClick.AddListener(ShowWarehouseFeedback);
            mapButton.onClick.AddListener(ShowMapFeedback);
            orderButton.onClick.AddListener(ShowOrderFeedback);
            marketButton.onClick.AddListener(ShowMarketFeedback);
            feedbackCloseButton.onClick.AddListener(CloseFeedback);
            settingsCloseButton.onClick.AddListener(CloseSettings);
            musicVolumeSlider.onValueChanged.AddListener(UpdateMusicVolume);
            soundVolumeSlider.onValueChanged.AddListener(UpdateSoundVolume);
            uiSoundToggle.onValueChanged.AddListener(UpdateUiSoundState);
            vibrationToggle.onValueChanged.AddListener(UpdateVibrationState);

            musicVolumeSlider.SetValueWithoutNotify(.7f);
            soundVolumeSlider.SetValueWithoutNotify(.8f);
            uiSoundToggle.SetIsOnWithoutNotify(true);
            vibrationToggle.SetIsOnWithoutNotify(true);
            UpdateMusicVolume(musicVolumeSlider.value);
            UpdateSoundVolume(soundVolumeSlider.value);
            UpdateUiSoundState(uiSoundToggle.isOn);
            UpdateVibrationState(vibrationToggle.isOn);
            SetModalVisible(feedbackModal, false);
            SetModalVisible(settingsModal, false);
        }

        public void Initialize(SceneModuleContext sceneContext)
        {
            ThrowIfDisposed();
            context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
            if (context.SceneId != Id)
            {
                throw new ArgumentException(
                    $"Expected scene id '{Id}', but received '{context.SceneId}'.",
                    nameof(sceneContext));
            }
        }

        public void Initialize(SceneModuleContext sceneContext, HomeRequest homeRequest)
        {
            ThrowIfDisposed();
            if (!ReferenceEquals(context, sceneContext))
            {
                throw new InvalidOperationException("Initialize(context) must run before request initialization.");
            }

            request = homeRequest ?? throw new ArgumentNullException(nameof(homeRequest));
            initialized = true;
        }

        void ISceneModule.Start()
        {
            ThrowIfDisposed();
            if (!initialized || context == null || request == null)
            {
                throw new InvalidOperationException("The home scene must be fully initialized before Start().");
            }

            if (started)
            {
                throw new InvalidOperationException("The home scene can only be started once.");
            }

            started = true;
            cancellationRegistration = context.CancellationToken.Register(Dispose);
        }

        private void Update()
        {
            var time = Time.unscaledTime;
            var glowScale = 1f + Mathf.Sin(time * 1.6f) * .035f;
            inkstoneGlow.localScale = Vector3.one * glowScale;
            leftLantern.localRotation = leftLanternBaseRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(time * 1.15f) * 2.2f);
            rightLantern.localRotation = rightLanternBaseRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(time * 1.15f + 1.7f) * 2.2f);

            for (var i = 0; i < dustMotes.Length; i++)
            {
                var mote = dustMotes[i];
                var phase = time * (.24f + i * .025f) + i * 1.31f;
                var position = mote.rectTransform.anchoredPosition;
                position.y = -360f + Mathf.Repeat(phase * 125f, 770f);
                position.x += Mathf.Sin(time * .55f + i) * Time.unscaledDeltaTime * 5f;
                mote.rectTransform.anchoredPosition = position;
                var color = mote.color;
                color.a = .12f + Mathf.PingPong(phase * .12f, .20f);
                mote.color = color;
            }
        }

        private void OpenSettings()
        {
            SetModalVisible(feedbackModal, false);
            SetModalVisible(settingsModal, true);
        }

        private void CloseSettings()
        {
            SetModalVisible(settingsModal, false);
        }

        private void ShowWarehouseFeedback()
        {
            if (started)
            {
                Complete(HomeResult.OpenWarehouse());
                return;
            }

            SceneManager.LoadScene("Assets/SceneModules/Warehouse/Scenes/Warehouse.unity", LoadSceneMode.Single);
        }

        private void ShowMapFeedback()
        {
            if (started)
            {
                Complete(HomeResult.OpenMap());
                return;
            }

            SceneManager.LoadScene("Assets/SceneModules/Map/Scenes/Map.unity", LoadSceneMode.Single);
        }

        private void ShowOrderFeedback()
        {
            if (started)
            {
                Complete(HomeResult.OpenOrder());
                return;
            }

            SceneManager.LoadScene("Assets/SceneModules/Order/Scenes/Order.unity", LoadSceneMode.Single);
        }

        private void ShowMarketFeedback()
        {
            SceneManager.LoadScene("Assets/SceneModules/Shop/Scenes/Shop.unity", LoadSceneMode.Single);
        }

        private void ShowFeedback(string message)
        {
            SetModalVisible(settingsModal, false);
            feedbackText.text = message;
            SetModalVisible(feedbackModal, true);
        }

        private void CloseFeedback()
        {
            SetModalVisible(feedbackModal, false);
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            cancellationRegistration.Dispose();
        }

        private void Complete(HomeResult result)
        {
            if (!started || disposed || !completion.TrySetResult(result))
            {
                return;
            }

            SetModalVisible(settingsModal, false);
            SetModalVisible(feedbackModal, false);
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(HomeHubBlackBoxController));
            }
        }

        private void UpdateMusicVolume(float value)
        {
            musicVolumeValueText.text = Mathf.RoundToInt(value * 100f) + "%";
        }

        private void UpdateSoundVolume(float value)
        {
            soundVolumeValueText.text = Mathf.RoundToInt(value * 100f) + "%";
        }

        private void UpdateUiSoundState(bool enabled)
        {
            uiSoundStateText.text = enabled ? "开" : "关";
        }

        private void UpdateVibrationState(bool enabled)
        {
            vibrationStateText.text = enabled ? "开" : "关";
        }

        private static void SetModalVisible(CanvasGroup modal, bool visible)
        {
            modal.alpha = visible ? 1f : 0f;
            modal.interactable = visible;
            modal.blocksRaycasts = visible;
            modal.gameObject.SetActive(visible);
        }

        private void ReplaceFontsForChineseText()
        {
            runtimeChineseFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei", "SimHei", "Arial Unicode MS" }, 32);
            if (runtimeChineseFont == null) return;
            foreach (var text in GetComponentsInChildren<Text>(true)) text.font = runtimeChineseFont;
        }

        private void OnDestroy()
        {
            Dispose();
            if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
            if (warehouseButton != null) warehouseButton.onClick.RemoveListener(ShowWarehouseFeedback);
            if (mapButton != null) mapButton.onClick.RemoveListener(ShowMapFeedback);
            if (orderButton != null) orderButton.onClick.RemoveListener(ShowOrderFeedback);
            if (marketButton != null) marketButton.onClick.RemoveListener(ShowMarketFeedback);
            if (feedbackCloseButton != null) feedbackCloseButton.onClick.RemoveListener(CloseFeedback);
            if (settingsCloseButton != null) settingsCloseButton.onClick.RemoveListener(CloseSettings);
            if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.RemoveListener(UpdateMusicVolume);
            if (soundVolumeSlider != null) soundVolumeSlider.onValueChanged.RemoveListener(UpdateSoundVolume);
            if (uiSoundToggle != null) uiSoundToggle.onValueChanged.RemoveListener(UpdateUiSoundState);
            if (vibrationToggle != null) vibrationToggle.onValueChanged.RemoveListener(UpdateVibrationState);
            if (runtimeChineseFont != null) Destroy(runtimeChineseFont);
        }
    }
}

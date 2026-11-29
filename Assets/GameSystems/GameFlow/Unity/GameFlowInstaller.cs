using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameContent.Art;
using InkStone.GameSystems.Currency.Domain;
using InkStone.GameSystems.GameFlow.Application;
using InkStone.GameSystems.GameFlow.Runtime;
using InkStone.GameSystems.GameFlow.SceneModules;
using InkStone.GameSystems.Order.Domain;
using InkStone.GameSystems.Stamina.Domain;
using InkStone.GameSystems.Warehouse.Domain;
using InkStone.GameSystems.Warehouse.Contracts;
using InkStone.Global.Contracts.Composition;
using InkStone.Global.Contracts.Navigation;
using InkStone.Persistence.Contracts;
using InkStone.Persistence.Unity;
using InkStone.SceneModules.Carving.Contracts;
using InkStone.SceneModules.Design.Contracts;
using InkStone.SceneModules.Home.Contracts;
using InkStone.SceneModules.Map.Contracts;
using InkStone.SceneModules.MaterialSelection.Contracts;
using InkStone.SceneModules.Order.Contracts;
using InkStone.SceneModules.PolishingWaxing.Contracts;
using InkStone.SceneModules.Quarry.Contracts;
using InkStone.SceneModules.Settlement.Contracts;
using InkStone.SceneModules.Settings.Contracts;
using InkStone.SceneModules.Shop.Contracts;
using InkStone.SceneModules.Warehouse.Contracts;
using InkStone.Shared;
using UnityEngine;

namespace InkStone.GameSystems.GameFlow.Unity
{

/// <summary>
/// Bootstrap 使用的显式 GameFlow 组合根。只在 Install 中注册和组装，不自行启动流程。
/// </summary>
public sealed class GameFlowInstaller : MonoBehaviour, IGameInstaller
{
    [Header("Initial state")]
    [SerializeField, Min(0)] private int _initialCoins;
    [SerializeField, Min(1)] private int _maximumStamina = 20;
    [SerializeField, Min(0)] private int _initialStamina = 20;

    [Header("Persistence")]
    [SerializeField] private string _saveDirectoryName = "Saves";
    [SerializeField] private string _saveSlot = "autosave";
    [SerializeField, Min(1f)] private float _autoSaveIntervalSeconds = 120f;

    [Header("Scene locations")]
    [SerializeField] private SceneLocations _scenes = new SceneLocations();

    [Header("Content")]
    [SerializeField] private LocationCatalog _locationCatalog;
    [SerializeField] private List<DesignContent> _designs = new List<DesignContent>();
    [SerializeField] private List<DisplayNameContent> _displayNames = new List<DisplayNameContent>();

    private GameSaveLifecycle _saveLifecycle;

    public void Install(IGameCompositionBuilder builder)
    {
        if (builder == null) throw new ArgumentNullException(nameof(builder));
        ValidateConfiguration();

        RegisterScenes(builder);

        var currency = new CurrencySystem(_initialCoins);
        var stamina = new StaminaSystem(_maximumStamina, _initialStamina);
        var warehouse = new WarehouseSystem();
        var orders = new OrderSystem();
        var content = CreateContentCatalog();
        var orderPool = new OrderPoolService(orders, CreateOrderDefinitions());
        var settlementCalculator = new InkstoneSettlementCalculator();
        var settings = new PlayerPrefsGameSettingsService();
        var feedback = gameObject.GetComponent<InkStone.Feedback.GameFeedbackController>();
        if (feedback != null) feedback.ApplySettings(settings.MusicVolume, settings.SoundEffectsVolume, settings.HapticsEnabled);
        var localization = gameObject.GetComponent<RuntimeLocalizationController>() ??
            gameObject.AddComponent<RuntimeLocalizationController>();
        localization.Initialize(settings.Language);
        var settingsOverlay = gameObject.GetComponent<SettingsOverlayCoordinator>() ??
            gameObject.AddComponent<SettingsOverlayCoordinator>();
        settingsOverlay.Initialize(builder.OverlayNavigator, settings);

        var saveDirectory = Path.Combine(
            UnityEngine.Application.persistentDataPath,
            _saveDirectoryName.Trim());
        var saveService = GameSaveComposition.CreateDefault(
            currency,
            stamina,
            warehouse,
            orders,
            saveDirectory,
            _saveSlot.Trim(),
            settlementCalculator);
        _saveLifecycle = gameObject.AddComponent<GameSaveLifecycle>();

        var operations = new GameFlowOperations(
            currency,
            stamina,
            warehouse,
            orders,
            content,
            settlementCalculator: settlementCalculator);
        var sessionLifecycle = new UnityGameFlowSessionLifecycle(_saveLifecycle);
        var gateway = new SceneModuleGameFlowGateway(
            builder.Navigator,
            currency,
            stamina,
            warehouse,
            orders,
            content,
            orderPool,
            settlementCalculator,
            operations,
            sessionLifecycle);

        var controller = new GameFlowController(
            gateway,
            operations,
            sessionLifecycle);
        builder.SetEntryPoint(new LoadSaveThenRunGameFlow(
            saveService,
            _saveLifecycle,
            _autoSaveIntervalSeconds,
            orderPool,
            controller));
    }

    private void RegisterScenes(IGameCompositionBuilder builder)
    {
        builder.RegisterScene(new SceneRegistration(HomeSceneId.Value, _scenes.Home));
        builder.RegisterScene(new SceneRegistration(SettingsSceneId.Value, _scenes.Settings));
        builder.RegisterScene(new SceneRegistration(MapSceneId.Value, _scenes.Map));
        builder.RegisterScene(new SceneRegistration(QuarrySceneId.Value, _scenes.Quarry));
        builder.RegisterScene(new SceneRegistration(MaterialSelectionSceneId.Value, _scenes.MaterialSelection));
        builder.RegisterScene(new SceneRegistration(WarehouseSceneId.Value, _scenes.Warehouse));
        builder.RegisterScene(new SceneRegistration(DesignSceneId.Value, _scenes.Design));
        builder.RegisterScene(new SceneRegistration(CarvingSceneId.Value, _scenes.Carving));
        builder.RegisterScene(new SceneRegistration(PolishingSceneId.Value, _scenes.Polishing));
        builder.RegisterScene(new SceneRegistration(WaxingSceneId.Value, _scenes.Waxing));
        builder.RegisterScene(new SceneRegistration(SettlementSceneId.Value, _scenes.Settlement));
        builder.RegisterScene(new SceneRegistration(OrderSceneId.Value, _scenes.Order));
        builder.RegisterScene(new SceneRegistration(ShopSceneId.Value, _scenes.Shop));
    }

    private IGameFlowContentCatalog CreateContentCatalog()
    {
        var locations = new List<FlowLocationDefinition>(_locationCatalog.Locations.Count);
        foreach (var item in _locationCatalog.Locations)
        {
            if (item == null) throw new InvalidOperationException("地点配置不能包含空项。");
            locations.Add(new FlowLocationDefinition(
                item.LocationId,
                item.DisplayName,
                item.Description,
                item.MaterialId,
                item.MaterialDisplayName,
                item.StaminaCost,
                item.IsUnlocked,
                item.LockReason,
                CreateDropDefinition(item.DropTable)));
        }

        var designs = new List<FlowDesignDefinition>(_designs.Count);
        foreach (var item in _designs)
        {
            if (item == null) throw new InvalidOperationException("设计配置不能包含空项。");
            var supportedRawStoneIds = item.SupportedRawStoneContentIds?
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            if (supportedRawStoneIds == null || supportedRawStoneIds.Length == 0)
                throw new InvalidOperationException($"设计 {item.DesignId} 未配置支持的原石内容 ID。");
            designs.Add(new FlowDesignDefinition(
                item.DesignId,
                item.DisplayName,
                item.Description,
                stone => Array.IndexOf(supportedRawStoneIds, stone.RawStoneContentId) >= 0));
        }

        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in _displayNames)
        {
            if (item == null) throw new InvalidOperationException("显示名配置不能包含空项。");
            if (!names.TryAdd(item.Id?.Trim(), item.DisplayName?.Trim()))
            {
                throw new InvalidOperationException($"显示名配置 ID 重复：{item.Id}");
            }
        }

        return new InMemoryGameFlowContentCatalog(locations, designs, names);
    }

    private static FlowQuarryDropDefinition CreateDropDefinition(QuarryDropTable table)
    {
        if (table == null) throw new InvalidOperationException("地点缺少 QuarryDropTable。");
        var quantities = new List<FlowWeightedQuantity>();
        foreach (var entry in table.Quantities) quantities.Add(new FlowWeightedQuantity(entry.Count, entry.Weight));
        var rawStones = new List<FlowWeightedRawStone>();
        foreach (var entry in table.RawStones) rawStones.Add(new FlowWeightedRawStone(entry.RawStoneContentId, entry.ShapeId, entry.MaterialId, entry.Weight));
        var grades = new List<FlowWeightedGrade>();
        foreach (var entry in table.Grades) grades.Add(new FlowWeightedGrade(entry.GradeId, entry.BaseScore, entry.Weight));
        return new FlowQuarryDropDefinition(quantities, rawStones, grades);
    }

    private static IReadOnlyList<FlowOrderDefinition> CreateOrderDefinitions()
    {
        return new List<FlowOrderDefinition>
        {
            new FlowOrderDefinition("order.common", "凡品委托", "需要一方得分至少 60 的端砚。",
                new InkStone.GameSystems.Order.Contracts.FinishedInkstoneFilter(minimumTotalScore: 60), 300),
            new FlowOrderDefinition("order.elegant", "雅砚委托", "需要一方得分至少 70 的端砚。",
                new InkStone.GameSystems.Order.Contracts.FinishedInkstoneFilter(minimumTotalScore: 70), 700),
            new FlowOrderDefinition("order.collector", "藏家珍品", "需要一方得分至少 90 的端砚。",
                new InkStone.GameSystems.Order.Contracts.FinishedInkstoneFilter(minimumTotalScore: 90), 1500)
        };
    }

    private void ValidateConfiguration()
    {
        if (_maximumStamina <= 0 || _initialStamina < 0 || _initialStamina > _maximumStamina)
        {
            throw new InvalidOperationException("初始体力必须处于零到体力上限之间。");
        }

        if (_initialCoins < 0) throw new InvalidOperationException("初始铜钱不能为负数。");
        if (string.IsNullOrWhiteSpace(_saveDirectoryName) || string.IsNullOrWhiteSpace(_saveSlot))
        {
            throw new InvalidOperationException("存档目录名和槽位不能为空。");
        }

        if (_autoSaveIntervalSeconds <= 0f)
        {
            throw new InvalidOperationException("自动保存间隔必须大于零。");
        }

        _scenes.Validate();
        if (_locationCatalog == null) throw new InvalidOperationException("必须配置地点汇总表。");
        var locationErrors = _locationCatalog.ValidateCatalog();
        if (locationErrors.Count > 0)
        {
            throw new InvalidOperationException("地点汇总表无效：\n- " + string.Join("\n- ", locationErrors));
        }
        if (_designs.Count == 0) throw new InvalidOperationException("至少需要配置一个设计方案。");
        var designIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var design in _designs)
        {
            if (design == null || string.IsNullOrWhiteSpace(design.DesignId) ||
                !designIds.Add(design.DesignId.Trim()))
                throw new InvalidOperationException("设计配置包含空或重复的稳定 ID。");
            if (design.SupportedRawStoneContentIds == null ||
                design.SupportedRawStoneContentIds.Count == 0 ||
                design.SupportedRawStoneContentIds.Any(string.IsNullOrWhiteSpace))
                throw new InvalidOperationException($"设计 {design.DesignId} 必须明确配置支持的原石内容 ID。");
        }
    }

    [Serializable]
    private sealed class SceneLocations
    {
        public string Home;
        public string Settings;
        public string Map;
        public string Quarry;
        public string MaterialSelection;
        public string Warehouse;
        public string Design;
        public string Carving;
        public string Polishing;
        public string Waxing;
        public string Settlement;
        public string Order;
        public string Shop;

        public void Validate()
        {
            Require(Home, nameof(Home));
            Require(Settings, nameof(Settings));
            Require(Map, nameof(Map));
            Require(Quarry, nameof(Quarry));
            Require(MaterialSelection, nameof(MaterialSelection));
            Require(Warehouse, nameof(Warehouse));
            Require(Design, nameof(Design));
            Require(Carving, nameof(Carving));
            Require(Polishing, nameof(Polishing));
            Require(Waxing, nameof(Waxing));
            Require(Settlement, nameof(Settlement));
            Require(Order, nameof(Order));
            Require(Shop, nameof(Shop));
        }

        private static void Require(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"未配置 GameFlow 场景路径：{name}");
            }
        }
    }

    [Serializable]
    private sealed class DesignContent
    {
        public string DesignId;
        public string DisplayName;
        [TextArea] public string Description;
        public List<string> SupportedRawStoneContentIds = new List<string>();
    }

    [Serializable]
    private sealed class DisplayNameContent
    {
        public string Id;
        public string DisplayName;
    }

    private sealed class UnityGameFlowSessionLifecycle : IGameFlowSessionLifecycle
    {
        private readonly GameSaveLifecycle _saveLifecycle;

        public UnityGameFlowSessionLifecycle(GameSaveLifecycle saveLifecycle)
        {
            _saveLifecycle = saveLifecycle ?? throw new ArgumentNullException(nameof(saveLifecycle));
        }

        public async Task<bool> SaveAfterMutationAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _saveLifecycle.SaveManuallyAsync(cancellationToken);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
        }

        public void Quit()
        {
            _saveLifecycle.SaveSynchronously();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            UnityEngine.Application.Quit();
#endif
        }
    }
    /// <summary>确保任何场景读取业务快照前，聚合存档已经完成恢复。</summary>
    private sealed class LoadSaveThenRunGameFlow : IGameEntryPoint
    {
        private readonly IGameSaveService _saveService;
        private readonly GameSaveLifecycle _saveLifecycle;
        private readonly float _autoSaveIntervalSeconds;
        private readonly IOrderPoolService _orderPool;
        private readonly GameFlowController _controller;

        public LoadSaveThenRunGameFlow(
            IGameSaveService saveService,
            GameSaveLifecycle saveLifecycle,
            float autoSaveIntervalSeconds,
            IOrderPoolService orderPool,
            GameFlowController controller)
        {
            _saveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
            _saveLifecycle = saveLifecycle ?? throw new ArgumentNullException(nameof(saveLifecycle));
            _autoSaveIntervalSeconds = autoSaveIntervalSeconds;
            _orderPool = orderPool ?? throw new ArgumentNullException(nameof(orderPool));
            _controller = controller ?? throw new ArgumentNullException(nameof(controller));
        }

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            // 存档全部损坏时已被改名保留；记录后以全新存档继续，避免启动流程永久卡死。
            await _saveService.LoadOrStartFreshAsync(
                exception => Debug.LogWarning(
                    "存档无法读取，已保留损坏文件并以全新存档启动：" + exception.Message),
                cancellationToken);
            _orderPool.EnsureActiveOrders();
            _saveLifecycle.Initialize(_saveService, _autoSaveIntervalSeconds);
            await _saveLifecycle.SaveManuallyAsync(cancellationToken);
            await _controller.RunAsync(cancellationToken);
        }
    }
}
}

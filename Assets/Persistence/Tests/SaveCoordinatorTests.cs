using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameSystems.Currency.Domain;
using InkStone.GameSystems.Order.Contracts;
using InkStone.GameSystems.Order.Domain;
using InkStone.GameSystems.Stamina.Domain;
using InkStone.GameSystems.Warehouse.Contracts;
using InkStone.GameSystems.Warehouse.Domain;
using InkStone.Persistence.Contracts;
using InkStone.Persistence.Participants;
using InkStone.Persistence.Runtime;
using NUnit.Framework;

namespace InkStone.Persistence.Tests
{

public sealed class SaveCoordinatorTests
{
    private string _directory;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(Path.GetTempPath(), "InkStone-Persistence-" + Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, true);
        }
    }

    [Test]
    public async Task SaveAndLoad_RoundTripsAllBusinessSystemsInOneDocument()
    {
        var source = CreatePopulatedSystems();
        using (var writer = CreateCoordinator(source))
        {
            await writer.SaveAsync();
        }

        var target = new Systems(
            new CurrencySystem(1),
            new StaminaSystem(3, 1),
            new WarehouseSystem(),
            new OrderSystem());
        using var reader = CreateCoordinator(target);

        var result = await reader.LoadAsync();

        Assert.That(result, Is.EqualTo(SaveLoadResult.LoadedPrimary));
        Assert.That(target.Currency.Coins, Is.EqualTo(125));
        Assert.That(target.Stamina.Current, Is.EqualTo(7));
        Assert.That(target.Stamina.Maximum, Is.EqualTo(12));

        var warehouse = target.Warehouse.CaptureSnapshot();
        Assert.That(warehouse.Stones.Select(item => item.StoneId), Is.EquivalentTo(new[] { "stone-loose" }));
        Assert.That(warehouse.Stones[0].RawStoneContentId, Is.EqualTo("raw-stone.duan.square.001"));
        Assert.That(warehouse.InProgressInkstones, Has.Count.EqualTo(1));
        Assert.That(warehouse.InProgressInkstones[0].CurrentStage, Is.EqualTo(ProductionStage.Polishing));
        Assert.That(warehouse.InProgressInkstones[0].ProcessScores[0].Score, Is.EqualTo(11));
        Assert.That(warehouse.FinishedInkstones, Has.Count.EqualTo(1));
        Assert.That(warehouse.FinishedInkstones[0].TotalScore, Is.EqualTo(88));

        Assert.That(target.Orders.TryGetOrder("order-1", out var order), Is.True);
        Assert.That(order.Price, Is.EqualTo(260));
        Assert.That(order.Filter.DesignId, Is.EqualTo("design.cloud"));
        Assert.That(order.Filter.MinimumTotalScore, Is.EqualTo(80));
        Assert.That(order.Filter.MaximumTotalScore, Is.EqualTo(100));
    }

    [Test]
    public void WarehouseParticipant_LoadsV1StoneWithoutContentIdUsingInstanceIdMigrationFallback()
    {
        const string v1Payload =
            "{\"stones\":[{\"stoneId\":\"legacy-stone\",\"shapeId\":\"shape.round\"," +
            "\"materialId\":\"material.duan\",\"gradeId\":\"grade.common\",\"baseScore\":10}]," +
            "\"inProgressInkstones\":[],\"finishedInkstones\":[]}";
        var warehouse = new WarehouseSystem();
        var participant = new WarehouseSaveParticipant(warehouse);

        var restore = participant.PrepareRestore(
            new SaveSection(WarehouseSaveParticipant.Key, 1, v1Payload),
            new JsonSaveCodec());
        restore.Commit();

        Assert.That(warehouse.TryGetStone("legacy-stone", out var stone), Is.True);
        Assert.That(stone.RawStoneContentId, Is.EqualTo("legacy-stone"));
    }

    [Test]
    public void WarehouseParticipant_RejectsV2StoneWithoutContentId()
    {
        const string invalidV2Payload =
            "{\"stones\":[{\"stoneId\":\"stone-1\",\"shapeId\":\"shape.round\"," +
            "\"materialId\":\"material.duan\",\"gradeId\":\"grade.common\",\"baseScore\":10}]," +
            "\"inProgressInkstones\":[],\"finishedInkstones\":[]}";
        var participant = new WarehouseSaveParticipant(new WarehouseSystem());

        Assert.That(
            () => participant.PrepareRestore(
                new SaveSection(WarehouseSaveParticipant.Key, 2, invalidV2Payload),
                new JsonSaveCodec()),
            Throws.TypeOf<SaveException>());
    }

    [Test]
    public async Task Load_WhenPrimaryIsCorrupt_RestoresPreviousBackup()
    {
        var systems = CreatePopulatedSystems();
        using (var writer = CreateCoordinator(systems))
        {
            await writer.SaveAsync();
            systems.Currency.Add(25);
            await writer.SaveAsync();
        }

        File.WriteAllText(Path.Combine(_directory, "autosave.dat"), "corrupt", Encoding.UTF8);
        var target = new Systems(
            new CurrencySystem(),
            new StaminaSystem(1),
            new WarehouseSystem(),
            new OrderSystem());
        using var reader = CreateCoordinator(target);

        var result = await reader.LoadAsync();

        Assert.That(result, Is.EqualTo(SaveLoadResult.RecoveredBackup));
        Assert.That(target.Currency.Coins, Is.EqualTo(125));
        Assert.That(target.Warehouse.CaptureSnapshot().FinishedInkstones, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Load_WhenSaveHasSectionNoLongerPresent_IgnoresExtraSection()
    {
        var codec = new JsonSaveCodec();
        var store = new MemorySaveStore(codec.EncodeDocument(CreateStateDocument(codec, ("a", 10), ("b", 20))));
        var a = 1;
        using var coordinator = new SaveCoordinator(new[] { CreateStateParticipant("a", () => a, value => a = value) }, store, codec);

        var result = await coordinator.LoadAsync();

        Assert.That(result, Is.EqualTo(SaveLoadResult.LoadedPrimary));
        Assert.That(a, Is.EqualTo(10));
    }

    [Test]
    public async Task Load_WhenSaveLacksNewSection_KeepsDefaultForMissingSystem()
    {
        var codec = new JsonSaveCodec();
        var store = new MemorySaveStore(codec.EncodeDocument(CreateStateDocument(codec, ("a", 10))));
        var a = 1;
        var b = 7;
        using var coordinator = new SaveCoordinator(
            new[]
            {
                CreateStateParticipant("a", () => a, value => a = value),
                CreateStateParticipant("b", () => b, value => b = value)
            },
            store,
            codec);

        var result = await coordinator.LoadAsync();

        Assert.That(result, Is.EqualTo(SaveLoadResult.LoadedPrimary));
        Assert.That(a, Is.EqualTo(10));
        Assert.That(b, Is.EqualTo(7));
    }

    [Test]
    public async Task Load_WhenEveryGenerationIsCorrupt_QuarantinesFilesAndAllowsFreshSave()
    {
        var systems = CreatePopulatedSystems();
        using (var writer = CreateCoordinator(systems))
        {
            await writer.SaveAsync();
            await writer.SaveAsync();
        }

        foreach (var extension in new[] { ".dat", ".tmp", ".bak" })
        {
            File.WriteAllText(Path.Combine(_directory, "autosave" + extension), "corrupt", Encoding.UTF8);
        }

        var target = new Systems(
            new CurrencySystem(),
            new StaminaSystem(1),
            new WarehouseSystem(),
            new OrderSystem());
        using var reader = CreateCoordinator(target);

        SaveCorruptionException thrown = null;
        try
        {
            await reader.LoadAsync();
        }
        catch (SaveCorruptionException exception)
        {
            thrown = exception;
        }

        Assert.That(thrown, Is.Not.Null);

        Assert.That(File.Exists(Path.Combine(_directory, "autosave.dat")), Is.False);
        Assert.That(Directory.GetFiles(_directory, "autosave.corrupt-*.dat"), Has.Length.EqualTo(1));
        Assert.That(Directory.GetFiles(_directory, "autosave.corrupt-*.bak"), Has.Length.EqualTo(1));
        Assert.That(reader.IsSavingBlocked, Is.False);

        await reader.SaveAsync();
        using var reloaded = CreateCoordinator(new Systems(
            new CurrencySystem(),
            new StaminaSystem(1),
            new WarehouseSystem(),
            new OrderSystem()));
        Assert.That(await reloaded.LoadAsync(), Is.EqualTo(SaveLoadResult.LoadedPrimary));
    }

    [Test]
    public async Task LoadOrStartFresh_WhenSaveIsUnreadable_ReportsAndReturnsNotFound()
    {
        var codec = new JsonSaveCodec();
        var store = new MemorySaveStore(Encoding.UTF8.GetBytes("corrupt"));
        using var coordinator = new SaveCoordinator(
            new[] { CreateStateParticipant("a", () => 0, _ => { }) },
            store,
            codec);
        SaveCorruptionException reported = null;

        var result = await coordinator.LoadOrStartFreshAsync(exception => reported = exception);

        Assert.That(result, Is.EqualTo(SaveLoadResult.NotFound));
        Assert.That(reported, Is.Not.Null);
    }

    [Test]
    public void LoadOrStartFresh_WhenRestoreCommitFails_DoesNotSwallowRestoreFailure()
    {
        var codec = new JsonSaveCodec();
        var store = new MemorySaveStore(codec.EncodeDocument(CreateStateDocument(codec, ("a", 10))));
        var participant = new DelegateParticipant(
            "a",
            () => throw new NotSupportedException(),
            (_, _) => new DelegatePreparedRestore(
                () => throw new InvalidOperationException("commit failed"),
                () => { }));
        using var coordinator = new SaveCoordinator(new[] { participant }, store, codec);

        Assert.That(
            async () => await coordinator.LoadOrStartFreshAsync(_ => Assert.Fail("不应当按损坏处理。")),
            Throws.TypeOf<SaveRestoreException>());
    }

    [Test]
    public async Task SaveAsync_CapturesSynchronouslyBeforeReturningTask()
    {
        var state = 10;
        var store = new BlockingSaveStore();
        var participant = new DelegateParticipant(
            "state",
            () => new CapturedSaveSection("state", 1, new IntData { Value = state }),
            (_, _) => throw new NotSupportedException());
        using var coordinator = new SaveCoordinator(
            new[] { participant },
            store,
            new JsonSaveCodec());

        var saveTask = coordinator.SaveAsync();
        state = 99;
        store.AllowWrite();
        await saveTask;

        var document = new JsonSaveCodec().DecodeDocument(store.WrittenData);
        var saved = new JsonSaveCodec().DeserializeSection<IntData>(document.Sections[0].PayloadJson);
        Assert.That(saved.Value, Is.EqualTo(10));
    }

    [Test]
    public async Task SaveAsync_WhileLoadIsPending_RejectsStaleCapture()
    {
        var store = new BlockingLoadStore();
        var participant = new DelegateParticipant(
            "state",
            () => new CapturedSaveSection("state", 1, new IntData { Value = 1 }),
            (_, _) => throw new NotSupportedException());
        using var coordinator = new SaveCoordinator(
            new[] { participant },
            store,
            new JsonSaveCodec());

        var loadTask = coordinator.LoadAsync();

        Assert.That(() => coordinator.SaveAsync(), Throws.TypeOf<SaveException>());
        store.CompleteWithNoSave();
        Assert.That(await loadTask, Is.EqualTo(SaveLoadResult.NotFound));
    }

    [Test]
    public void Load_WhenLaterCommitFails_RollsBackEarlierParticipants()
    {
        var firstState = 1;
        var secondState = 2;
        var codec = new JsonSaveCodec();
        var document = new GameSaveDocument(
            GameSaveDocument.CurrentFormatVersion,
            DateTimeOffset.UtcNow,
            new[]
            {
                new SaveSection("first", 1, codec.SerializeSection(new IntData { Value = 10 })),
                new SaveSection("second", 1, codec.SerializeSection(new IntData { Value = 20 }))
            });
        var store = new MemorySaveStore(codec.EncodeDocument(document));
        var participants = new ISaveParticipant[]
        {
            new DelegateParticipant(
                "first",
                () => throw new NotSupportedException(),
                (section, saveCodec) =>
                {
                    var before = firstState;
                    var target = saveCodec.DeserializeSection<IntData>(section.PayloadJson).Value;
                    return new DelegatePreparedRestore(
                        () => firstState = target,
                        () => firstState = before);
                }),
            new DelegateParticipant(
                "second",
                () => throw new NotSupportedException(),
                (section, saveCodec) =>
                {
                    var before = secondState;
                    return new DelegatePreparedRestore(
                        () => throw new InvalidOperationException("commit failed"),
                        () => secondState = before);
                })
        };
        using var coordinator = new SaveCoordinator(participants, store, codec);

        Assert.That(
            async () => await coordinator.LoadAsync(),
            Throws.TypeOf<SaveRestoreException>().With.Property("RollbackCompleted").True);
        Assert.That(firstState, Is.EqualTo(1));
        Assert.That(secondState, Is.EqualTo(2));
        Assert.That(coordinator.IsSavingBlocked, Is.False);
    }

    [Test]
    public void JsonCodec_WhenPayloadIsTampered_RejectsDocument()
    {
        var codec = new JsonSaveCodec();
        var document = new GameSaveDocument(
            GameSaveDocument.CurrentFormatVersion,
            DateTimeOffset.UtcNow,
            new[] { new SaveSection("state", 1, codec.SerializeSection(new IntData { Value = 5 })) });
        var encoded = Encoding.UTF8.GetString(codec.EncodeDocument(document));
        var tamperedText = encoded.Replace("\"Value\":5", "\"Value\":6");
        Assert.That(tamperedText, Is.Not.EqualTo(encoded), "测试必须确实修改信封内容。");
        var tampered = Encoding.UTF8.GetBytes(tamperedText);

        Assert.That(() => codec.DecodeDocument(tampered), Throws.TypeOf<SaveCorruptionException>());
    }

    private SaveCoordinator CreateCoordinator(Systems systems)
    {
        return new SaveCoordinator(
            new ISaveParticipant[]
            {
                new CurrencySaveParticipant(systems.Currency),
                new StaminaSaveParticipant(systems.Stamina),
                new WarehouseSaveParticipant(systems.Warehouse),
                new OrderSaveParticipant(systems.Orders)
            },
            new AtomicFileSaveStore(_directory),
            new JsonSaveCodec());
    }

    private static GameSaveDocument CreateStateDocument(JsonSaveCodec codec, params (string Key, int Value)[] sections)
    {
        var list = new List<SaveSection>();
        foreach (var (key, value) in sections)
        {
            list.Add(new SaveSection(key, 1, codec.SerializeSection(new IntData { Value = value })));
        }

        return new GameSaveDocument(GameSaveDocument.CurrentFormatVersion, DateTimeOffset.UtcNow, list);
    }

    private static ISaveParticipant CreateStateParticipant(string key, Func<int> read, Action<int> write)
    {
        return new DelegateParticipant(
            key,
            () => new CapturedSaveSection(key, 1, new IntData { Value = read() }),
            (section, codec) =>
            {
                var before = read();
                var target = codec.DeserializeSection<IntData>(section.PayloadJson).Value;
                return new DelegatePreparedRestore(() => write(target), () => write(before));
            });
    }

    private static Systems CreatePopulatedSystems()
    {
        var currency = new CurrencySystem(125);
        var stamina = new StaminaSystem(12, 7);
        var warehouse = new WarehouseSystem();
        warehouse.AddStone(new StoneData(
            "stone-loose",
            "raw-stone.duan.square.001",
            "shape.square",
            "material.duan",
            "grade.good",
            9));
        warehouse.AddInProgressInkstone(new InProgressInkstoneData(
            "production-1",
            new StoneData("stone-source-1", "shape.round", "material.duan", "grade.fine", 15),
            "design.dragon",
            ProductionStage.Polishing,
            new[] { new ProcessScore(ProductionStage.Carving, 11) }));
        warehouse.AddFinishedInkstone(new FinishedInkstoneData(
            "inkstone-1",
            new StoneData("stone-source-2", "shape.round", "material.duan", "grade.fine", 18),
            "design.cloud",
            new[]
            {
                new ProcessScore(ProductionStage.Carving, 30),
                new ProcessScore(ProductionStage.Polishing, 40)
            },
            88));

        var orders = new OrderSystem();
        orders.AddOrder(new OrderData(
            "order-1",
            new FinishedInkstoneFilter(
                shapeId: "shape.round",
                designId: "design.cloud",
                minimumTotalScore: 80,
                maximumTotalScore: 100),
            260));
        return new Systems(currency, stamina, warehouse, orders);
    }

    private sealed class Systems
    {
        public Systems(
            CurrencySystem currency,
            StaminaSystem stamina,
            WarehouseSystem warehouse,
            OrderSystem orders)
        {
            Currency = currency;
            Stamina = stamina;
            Warehouse = warehouse;
            Orders = orders;
        }

        public CurrencySystem Currency { get; }
        public StaminaSystem Stamina { get; }
        public WarehouseSystem Warehouse { get; }
        public OrderSystem Orders { get; }
    }

    private sealed class IntData
    {
        public int Value { get; set; }
    }

    private sealed class DelegateParticipant : ISaveParticipant
    {
        private readonly Func<CapturedSaveSection> _capture;
        private readonly Func<SaveSection, ISaveCodec, IPreparedSaveRestore> _prepare;

        public DelegateParticipant(
            string sectionKey,
            Func<CapturedSaveSection> capture,
            Func<SaveSection, ISaveCodec, IPreparedSaveRestore> prepare)
        {
            SectionKey = sectionKey;
            _capture = capture;
            _prepare = prepare;
        }

        public string SectionKey { get; }
        public CapturedSaveSection Capture() => _capture();
        public IPreparedSaveRestore PrepareRestore(SaveSection section, ISaveCodec codec) => _prepare(section, codec);
    }

    private sealed class DelegatePreparedRestore : IPreparedSaveRestore
    {
        private readonly Action _commit;
        private readonly Action _rollback;

        public DelegatePreparedRestore(Action commit, Action rollback)
        {
            _commit = commit;
            _rollback = rollback;
        }

        public void Commit() => _commit();
        public void Rollback() => _rollback();
    }

    private sealed class MemorySaveStore : ISaveStore
    {
        private readonly byte[] _data;

        public MemorySaveStore(byte[] data) => _data = data;

        public Task WriteAsync(string slot, byte[] data, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task<IReadOnlyList<StoredSaveCandidate>> ReadCandidatesAsync(
            string slot,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<StoredSaveCandidate>>(
                new[] { new StoredSaveCandidate(StoredSaveKind.Primary, _data) });
    }

    private sealed class BlockingSaveStore : ISaveStore
    {
        private readonly TaskCompletionSource<bool> _permission =
            new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        public byte[] WrittenData { get; private set; }

        public void AllowWrite() => _permission.TrySetResult(true);

        public async Task WriteAsync(string slot, byte[] data, CancellationToken cancellationToken)
        {
            await _permission.Task;
            cancellationToken.ThrowIfCancellationRequested();
            WrittenData = data;
        }

        public Task<IReadOnlyList<StoredSaveCandidate>> ReadCandidatesAsync(
            string slot,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<StoredSaveCandidate>>(Array.Empty<StoredSaveCandidate>());
    }

    private sealed class BlockingLoadStore : ISaveStore
    {
        private readonly TaskCompletionSource<IReadOnlyList<StoredSaveCandidate>> _result =
            new TaskCompletionSource<IReadOnlyList<StoredSaveCandidate>>(
                TaskCreationOptions.RunContinuationsAsynchronously);

        public void CompleteWithNoSave() =>
            _result.TrySetResult(Array.Empty<StoredSaveCandidate>());

        public Task WriteAsync(string slot, byte[] data, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task<IReadOnlyList<StoredSaveCandidate>> ReadCandidatesAsync(
            string slot,
            CancellationToken cancellationToken) => _result.Task;
    }
}
}

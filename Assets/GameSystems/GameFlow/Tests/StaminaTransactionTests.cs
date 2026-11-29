using System;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameSystems.Currency.Domain;
using InkStone.GameSystems.GameFlow.Application;
using InkStone.GameSystems.GameFlow.Runtime;
using InkStone.GameSystems.GameFlow.SceneModules;
using InkStone.GameSystems.GameFlow.Tests.Fakes;
using InkStone.GameSystems.Order.Domain;
using InkStone.GameSystems.Stamina.Domain;
using InkStone.GameSystems.Warehouse.Domain;
using InkStone.SceneModules.Quarry.Contracts;
using InkStone.SceneModules.Home.Contracts;
using NUnit.Framework;

namespace InkStone.GameSystems.GameFlow.Tests
{
    public sealed class StaminaTransactionTests
    {
        [Test]
        public async Task HomePurchase_SavesOnceAndNextHomeRequestContainsUpdatedResources()
        {
            var fixture = await Create();
            fixture.Navigator.Enqueue<HomeRequest, HomeResult>(HomeSceneId.Value, HomeResult.OpenMap());
            await fixture.Gateway.ShowHomeAsync(CancellationToken.None);
            var request = (HomeRequest)fixture.Navigator.LastRequest;
            Assert.That(request.Coins, Is.EqualTo(100));
            Assert.That(request.CurrentStamina, Is.EqualTo(9));

            var receipt = await request.StaminaPurchase.PurchaseAsync(CancellationToken.None);

            Assert.That(receipt.Succeeded, Is.True);
            Assert.That(fixture.Save.Calls, Is.EqualTo(1));
            fixture.Navigator.Enqueue<HomeRequest, HomeResult>(HomeSceneId.Value, HomeResult.OpenMap());
            await fixture.Gateway.ShowHomeAsync(CancellationToken.None);
            var refreshed = (HomeRequest)fixture.Navigator.LastRequest;
            Assert.That(refreshed.Coins, Is.Zero);
            Assert.That(refreshed.CurrentStamina, Is.EqualTo(10));
            Assert.That((await refreshed.StaminaPurchase.PurchaseAsync(CancellationToken.None)).Succeeded, Is.False);
            Assert.That(fixture.Save.Calls, Is.EqualTo(1));
        }

        [Test]
        public async Task Purchase_FailedOrThrowingSaveCompensatesAndCanRetry()
        {
            var fixture = await Create();
            fixture.Save.Mode = SaveMode.Throw;
            var failed = await fixture.Request.StaminaPurchase.PurchaseAsync(CancellationToken.None);
            Assert.That(failed.Succeeded, Is.False);
            Assert.That(fixture.Currency.Coins, Is.EqualTo(100));
            Assert.That(fixture.Stamina.Current, Is.EqualTo(9));
            fixture.Save.Mode = SaveMode.Fail;
            Assert.That((await fixture.Request.StaminaPurchase.PurchaseAsync(CancellationToken.None)).Succeeded, Is.False);
            Assert.That(fixture.Currency.Coins, Is.EqualTo(100));
            fixture.Save.Mode = SaveMode.Success;
            var receipt = await fixture.Request.StaminaPurchase.PurchaseAsync(CancellationToken.None);
            Assert.That(receipt.Succeeded, Is.True);
            Assert.That(fixture.Currency.Coins, Is.Zero);
            Assert.That(fixture.Stamina.Current, Is.EqualTo(10));
        }

        [Test]
        public async Task UnsavedRound_BlocksPurchaseAndNewRound_RetryDoesNotDuplicateRewards()
        {
            var fixture = await Create();
            fixture.Save.Mode = SaveMode.Fail;
            var round = await fixture.Request.RoundSubmission.SubmitAsync("round.one", CancellationToken.None);
            Assert.That(round.Rewards, Has.Count.EqualTo(1));
            Assert.That(round.Saved, Is.False);
            Assert.That(fixture.Stamina.Current, Is.EqualTo(8));
            Assert.That((await fixture.Request.StaminaPurchase.PurchaseAsync(CancellationToken.None)).Succeeded, Is.False);
            Assert.That(fixture.Currency.Coins, Is.EqualTo(100));
            Assert.That((await fixture.Request.RoundSubmission.SubmitAsync("round.two", CancellationToken.None)).Rewards, Is.Empty);
            var duplicate = await fixture.Request.RoundSubmission.SubmitAsync("round.one", CancellationToken.None);
            Assert.That(duplicate.Rewards[0].StoneId, Is.EqualTo(round.Rewards[0].StoneId));
            fixture.Save.Mode = SaveMode.Success;
            var saved = await fixture.Request.RoundSubmission.RetrySaveAsync("round.one", CancellationToken.None);
            Assert.That(saved.Saved, Is.True);
            Assert.That(fixture.Warehouse.CaptureSnapshot().Stones, Has.Count.EqualTo(1));
            Assert.That((await fixture.Request.StaminaPurchase.PurchaseAsync(CancellationToken.None)).Succeeded, Is.True);
            Assert.That(fixture.Stamina.Current, Is.EqualTo(9));
        }

        [Test]
        public async Task Purchase_WaitsForMiningSaveAndHonorsCancellationOnlyBeforeMutation()
        {
            var fixture = await Create();
            fixture.Save.Mode = SaveMode.Pending;
            var round = fixture.Request.RoundSubmission.SubmitAsync("round.concurrent", CancellationToken.None);
            var purchase = fixture.Request.StaminaPurchase.PurchaseAsync(CancellationToken.None);
            Assert.That(round.IsCompleted, Is.False);
            Assert.That(purchase.IsCompleted, Is.False);
            Assert.That(fixture.Currency.Coins, Is.EqualTo(100));
            fixture.Save.Mode = SaveMode.Success;
            fixture.Save.Pending.SetResult(true);
            Assert.That((await round).Saved, Is.True);
            Assert.That((await purchase).Succeeded, Is.True);
            Assert.That(fixture.Stamina.Current, Is.EqualTo(9));
            Assert.That(fixture.Currency.Coins, Is.Zero);
            Assert.That(fixture.Warehouse.CaptureSnapshot().Stones, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task UnsavedRound_AfterLeavingQuarry_NextRoundRetriesSaveAndUnlocks()
        {
            var fixture = await Create();
            fixture.Save.Mode = SaveMode.Fail;
            var round = await fixture.Request.RoundSubmission.SubmitAsync("round.one", CancellationToken.None);
            Assert.That(round.Saved, Is.False);

            fixture.Save.Mode = SaveMode.Success;
            fixture.Navigator.Enqueue<QuarryRequest, QuarryResult>(QuarrySceneId.Value, QuarryResult.Cancelled());
            await fixture.Gateway.ShowQuarryAsync("q", CancellationToken.None);
            var reentered = (QuarryRequest)fixture.Navigator.LastRequest;

            var next = await reentered.RoundSubmission.SubmitAsync("round.two", CancellationToken.None);

            Assert.That(next.Rewards, Has.Count.EqualTo(1));
            Assert.That(next.Saved, Is.True);
            Assert.That(fixture.Warehouse.CaptureSnapshot().Stones, Has.Count.EqualTo(2));
        }

        [Test]
        public async Task UnsavedRound_StaysLockedWhileSaveKeepsFailingAfterLeavingQuarry()
        {
            var fixture = await Create();
            fixture.Save.Mode = SaveMode.Fail;
            await fixture.Request.RoundSubmission.SubmitAsync("round.one", CancellationToken.None);

            fixture.Navigator.Enqueue<QuarryRequest, QuarryResult>(QuarrySceneId.Value, QuarryResult.Cancelled());
            await fixture.Gateway.ShowQuarryAsync("q", CancellationToken.None);
            var reentered = (QuarryRequest)fixture.Navigator.LastRequest;

            var next = await reentered.RoundSubmission.SubmitAsync("round.two", CancellationToken.None);

            Assert.That(next.Rewards, Is.Empty);
            Assert.That(next.Saved, Is.False);
            Assert.That(fixture.Warehouse.CaptureSnapshot().Stones, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task UnsavedRound_HomePurchaseRetriesSaveAfterLeavingQuarry()
        {
            var fixture = await Create();
            fixture.Save.Mode = SaveMode.Fail;
            await fixture.Request.RoundSubmission.SubmitAsync("round.one", CancellationToken.None);

            fixture.Save.Mode = SaveMode.Success;
            fixture.Navigator.Enqueue<HomeRequest, HomeResult>(HomeSceneId.Value, HomeResult.OpenMap());
            await fixture.Gateway.ShowHomeAsync(CancellationToken.None);
            var home = (HomeRequest)fixture.Navigator.LastRequest;

            var receipt = await home.StaminaPurchase.PurchaseAsync(CancellationToken.None);

            Assert.That(receipt.Succeeded, Is.True);
            Assert.That(fixture.Stamina.Current, Is.EqualTo(9));
        }

        private static async Task<Fixture> Create()
        {
            var fixture = new Fixture();
            var drops = new FlowQuarryDropDefinition(
                new[] { new FlowWeightedQuantity(1, 1) },
                new[] { new FlowWeightedRawStone("raw.m.rectangle", "shape.rectangle", "m", 1) },
                new[] { new FlowWeightedGrade("grade.common", 12, 1) });
            var content = new InMemoryGameFlowContentCatalog(
                new[] { new FlowLocationDefinition("q", "q", "q", "m", "m", 1, quarryDrops: drops) },
                new[] { new FlowDesignDefinition("d", "d", "d") });
            fixture.Currency.Add(100);
            fixture.Stamina.TryConsume(1);
            var operations = new GameFlowOperations(fixture.Currency, fixture.Stamina, fixture.Warehouse,
                new OrderSystem(), content, new Ids());
            var navigator = new FakeSceneNavigator();
            navigator.Enqueue<QuarryRequest, QuarryResult>(QuarrySceneId.Value, QuarryResult.Cancelled());
            var gateway = new SceneModuleGameFlowGateway(navigator, fixture.Currency, fixture.Stamina,
                fixture.Warehouse, new OrderSystem(), content, operations: operations, session: fixture.Save);
            fixture.Gateway = gateway;
            fixture.Navigator = navigator;
            await gateway.ShowQuarryAsync("q", CancellationToken.None);
            fixture.Request = (QuarryRequest)navigator.LastRequest;
            return fixture;
        }

        private sealed class Fixture
        {
            public readonly CurrencySystem Currency = new();
            public readonly StaminaSystem Stamina = new(10);
            public readonly WarehouseSystem Warehouse = new();
            public readonly SaveLifecycle Save = new();
            public QuarryRequest Request;
            public SceneModuleGameFlowGateway Gateway;
            public FakeSceneNavigator Navigator;
        }

        private enum SaveMode { Success, Fail, Throw, Pending }

        private sealed class SaveLifecycle : IGameFlowSessionLifecycle
        {
            public SaveMode Mode;
            public int Calls;
            public readonly TaskCompletionSource<bool> Pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public Task<bool> SaveAfterMutationAsync(CancellationToken cancellationToken)
            {
                Calls++;
                return Mode switch
                {
                    SaveMode.Throw => throw new InvalidOperationException("Save failure"),
                    SaveMode.Pending => Pending.Task,
                    _ => Task.FromResult(Mode == SaveMode.Success)
                };
            }
            public void Quit() { }
        }

        private sealed class Ids : IFlowEntityIdGenerator
        {
            private int _next;
            public string NewStoneId() => "stone." + ++_next;
            public string NewProductionId() => "production";
            public string NewFinishedInkstoneId() => "finished";
        }
    }
}

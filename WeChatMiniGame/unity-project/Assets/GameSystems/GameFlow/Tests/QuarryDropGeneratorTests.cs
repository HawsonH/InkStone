using System.Collections.Generic;
using InkStone.GameSystems.Currency.Domain;
using InkStone.GameSystems.GameFlow.Application;
using InkStone.GameSystems.GameFlow.Runtime;
using InkStone.GameSystems.Order.Domain;
using InkStone.GameSystems.Stamina.Domain;
using InkStone.GameSystems.Warehouse.Domain;
using NUnit.Framework;

namespace InkStone.GameSystems.GameFlow.Tests
{
    public sealed class QuarryDropGeneratorTests
    {
        [Test]
        public void CompleteRound_IsIdempotentAndChargesOnlyOnceForTwoDrops()
        {
            var stamina = new StaminaSystem(10);
            var warehouse = new WarehouseSystem();
            var content = new InMemoryGameFlowContentCatalog(
                new[] { new FlowLocationDefinition("q", "q", "q", "m", "m", 3, quarryDrops: Drops()) },
                new[] { new FlowDesignDefinition("d", "d", "d") });
            var operations = new GameFlowOperations(
                new CurrencySystem(), stamina, warehouse, new OrderSystem(), content,
                new TestIds(), quarryDropGenerator: new QuarryDropGenerator(), quarryDropRandom: new SequenceRandom(99, 0, 0, 0, 0));

            var first = operations.CompleteQuarryRound("q", "round-1");
            var second = operations.CompleteQuarryRound("q", "round-1");

            Assert.That(first.Succeeded, Is.True);
            Assert.That(first.Stones, Has.Count.EqualTo(2));
            Assert.That(second.Stones, Has.Count.EqualTo(2));
            Assert.That(stamina.Current, Is.EqualTo(7));
            Assert.That(warehouse.CaptureSnapshot().Stones, Has.Count.EqualTo(2));
        }

        private static FlowQuarryDropDefinition Drops() => new FlowQuarryDropDefinition(
            new[] { new FlowWeightedQuantity(1, 80), new FlowWeightedQuantity(2, 20) },
            new[] { new FlowWeightedRawStone("raw.m.rectangle", "shape.rectangle", "m", 1) },
            new[] { new FlowWeightedGrade("grade.common", 12, 1) });

        private sealed class SequenceRandom : IQuarryDropRandom
        {
            private readonly Queue<int> _values;
            public SequenceRandom(params int[] values) => _values = new Queue<int>(values);
            public int Next(int exclusiveMaximum) => _values.Count == 0 ? 0 : _values.Dequeue() % exclusiveMaximum;
        }

        private sealed class TestIds : IFlowEntityIdGenerator
        {
            private int _next;
            public string NewStoneId() => $"stone-{++_next}";
            public string NewProductionId() => "production";
            public string NewFinishedInkstoneId() => "finished";
        }
    }
}

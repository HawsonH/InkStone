using InkStone.GameSystems.GameFlow.Runtime;
using InkStone.GameSystems.Warehouse.Contracts;
using NUnit.Framework;

namespace InkStone.GameSystems.GameFlow.Tests
{
    public sealed class FlowContentCatalogTests
    {
        [Test]
        public void AvailableDesigns_AreFilteredByExactRawStoneContentId()
        {
            var catalog = new InMemoryGameFlowContentCatalog(
                new[] { new FlowLocationDefinition("q", "q", "q", "material.duan", "端石", 1) },
                new[]
                {
                    new FlowDesignDefinition(
                        "design.rectangle", "方砚", "方砚设计",
                        stone => stone.RawStoneContentId == "raw-stone.material.duan.rectangle"),
                    new FlowDesignDefinition(
                        "design.bar", "条砚", "条砚设计",
                        stone => stone.RawStoneContentId == "raw-stone.material.duan.bar")
                });

            var rectangle = new StoneData(
                "stone-rectangle", "raw-stone.material.duan.rectangle", "shape.rectangle", "material.duan", "grade.common", 12);
            var bar = new StoneData(
                "stone-bar", "raw-stone.material.duan.bar", "shape.bar", "material.duan", "grade.common", 12);

            Assert.That(catalog.GetAvailableDesigns(rectangle), Has.Count.EqualTo(1));
            Assert.That(catalog.GetAvailableDesigns(rectangle)[0].DesignId, Is.EqualTo("design.rectangle"));
            Assert.That(catalog.GetAvailableDesigns(bar), Has.Count.EqualTo(1));
            Assert.That(catalog.GetAvailableDesigns(bar)[0].DesignId, Is.EqualTo("design.bar"));
            Assert.That(catalog.IsDesignAvailable(rectangle, "design.bar"), Is.False);
            Assert.That(catalog.IsDesignAvailable(bar, "design.rectangle"), Is.False);
        }
    }
}

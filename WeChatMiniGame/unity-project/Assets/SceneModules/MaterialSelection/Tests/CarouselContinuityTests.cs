using System.Linq;
using System.Reflection;
using InkStone.SceneModules.MaterialSelection.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace InkStone.SceneModules.MaterialSelection.Tests
{
    public sealed class CarouselContinuityTests
    {
        [TestCase(2, 40.2f, 0, 40f)]
        [TestCase(5, 101.3f, 2, 102f)]
        [TestCase(5, -101.3f, 3, -102f)]
        [TestCase(20, 2001.2f, 2, 2002f)]
        public void Snap_StaysNearCurrentUnwrappedTurn(int count, float position, int selected, float target)
        {
            var owner = new GameObject("Carousel");
            try
            {
                var carousel = owner.AddComponent<EllipticalStoneCarousel>();
                carousel.Present(Enumerable.Range(0, count)
                    .Select(index => new MaterialSelectionItemSnapshot("stone." + index, "raw", "Stone", "Fine", 50)).ToArray(), 0, _ => null);
                Field("_position").SetValue(carousel, position);
                carousel.SelectFromItem(selected);
                Assert.That((float)Field("_snapTarget").GetValue(carousel), Is.EqualTo(target).Within(.001f));
                Assert.That(Mathf.Abs(target - position), Is.LessThan(count * .5f + 1f));
            }
            finally { Object.DestroyImmediate(owner); }
        }

        private static FieldInfo Field(string name) =>
            typeof(EllipticalStoneCarousel).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
    }
}

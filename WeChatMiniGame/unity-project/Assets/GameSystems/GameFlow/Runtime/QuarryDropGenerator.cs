using System;
using InkStone.GameSystems.GameFlow.Application;

namespace InkStone.GameSystems.GameFlow.Runtime
{
    public interface IQuarryDropRandom
    {
        int Next(int exclusiveMaximum);
    }

    public sealed class SystemQuarryDropRandom : IQuarryDropRandom
    {
        private readonly Random _random = new Random();
        public int Next(int exclusiveMaximum) => _random.Next(exclusiveMaximum);
    }

    public sealed class QuarryDropGenerator
    {
        public FlowQuarryReward[] Generate(FlowQuarryDropDefinition definition, Func<string> nextStoneId, IQuarryDropRandom random)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (nextStoneId == null) throw new ArgumentNullException(nameof(nextStoneId));
            if (random == null) throw new ArgumentNullException(nameof(random));
            var count = Pick(definition.Quantities, entry => entry.Weight, random).Count;
            var rewards = new FlowQuarryReward[count];
            for (var index = 0; index < count; index++)
            {
                var raw = Pick(definition.RawStones, entry => entry.Weight, random);
                var grade = Pick(definition.Grades, entry => entry.Weight, random);
                rewards[index] = new FlowQuarryReward(nextStoneId(), raw.RawStoneContentId, raw.ShapeId, raw.MaterialId, grade.GradeId, grade.BaseScore);
            }
            return rewards;
        }

        private static T Pick<T>(System.Collections.Generic.IReadOnlyList<T> entries, Func<T, int> getWeight, IQuarryDropRandom random)
        {
            var total = 0;
            foreach (var entry in entries) total += getWeight(entry);
            var roll = random.Next(total);
            foreach (var entry in entries)
            {
                roll -= getWeight(entry);
                if (roll < 0) return entry;
            }
            return entries[entries.Count - 1];
        }
    }
}

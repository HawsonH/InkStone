using System;
using System.Collections.Generic;
using InkStone.Global.Contracts.Feedback;

namespace InkStone.Feedback
{
    // One device pulse per frame; completion outranks contact and impact cues.
    public sealed class HapticArbiter
    {
        private readonly Dictionary<FeedbackCue, float> _nextTimes = new Dictionary<FeedbackCue, float>();
        private readonly List<Pending> _pending = new List<Pending>(16);
        private float _nextGlobal;

        public void Request(FeedbackCueSettings settings, float now, Func<bool> alive)
        {
            if (settings == null || settings.AndroidPreset < 0 ||
                (_nextTimes.TryGetValue(settings.Cue, out var next) && now < next)) return;
            for (var i = 0; i < _pending.Count; i++)
                if (_pending[i].Settings.Cue == settings.Cue)
                {
                    _pending[i] = new Pending(settings, alive);
                    return;
                }
            if (_pending.Count < 32) _pending.Add(new Pending(settings, alive));
        }

        public bool TryTake(float now, out FeedbackCueSettings settings, out Func<bool> alive)
        {
            settings = null;
            alive = null;
            foreach (var candidate in _pending)
            {
                if (!candidate.Alive() || (settings != null && settings.HapticPriority >= candidate.Settings.HapticPriority)) continue;
                settings = candidate.Settings;
                alive = candidate.Alive;
            }
            _pending.Clear();
            if (settings == null || (now < _nextGlobal && settings.HapticPriority < 4)) return false;
            _nextTimes[settings.Cue] = now + settings.MinimumInterval;
            _nextGlobal = now + (settings.HapticPriority >= 4 ? .18f : .04f);
            return true;
        }

        public void Clear() => _pending.Clear();

        private readonly struct Pending
        {
            public Pending(FeedbackCueSettings settings, Func<bool> alive) { Settings = settings; Alive = alive; }
            public FeedbackCueSettings Settings { get; }
            public Func<bool> Alive { get; }
        }
    }
}

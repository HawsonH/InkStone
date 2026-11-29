using System;
using System.Threading;
using InkStone.Global.Contracts.Feedback;

namespace InkStone.Feedback
{
    public sealed class SceneFeedbackHandle : ISceneFeedback
    {
        private readonly GameFeedbackController _owner;
        private readonly CancellationToken _cancellation;
        private int _disposed;
        internal readonly Func<bool> IsAliveCallback;
        internal SceneFeedbackHandle(GameFeedbackController owner, CancellationToken cancellation)
        {
            _owner = owner;
            _cancellation = cancellation;
            IsAliveCallback = () => IsAlive;
        }
        public bool IsAlive => _owner != null && Volatile.Read(ref _disposed) == 0 && !_cancellation.IsCancellationRequested;
        public void Play(FeedbackCue cue) { if (IsAlive) _owner.Play(this, cue); }
        public void ReportContact(FeedbackCue cue) { if (IsAlive) _owner.ReportContact(this, cue); }
        public void StopContact() { if (_owner != null) _owner.StopContact(this); }
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0 && _owner != null) _owner.Release(this);
        }
    }
}

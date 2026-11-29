using System;
using System.Threading;

namespace InkStone.Global.Contracts.Feedback
{
    public enum FeedbackCue
    {
        Button, Selection, MiningHit, MiningHeavyHit, MiningBreak,
        CarvingContact, PolishingContact, WaxingContact,
        StrokeComplete, LayerComplete, StageComplete
    }

    public interface ISceneFeedback : IDisposable
    {
        void Play(FeedbackCue cue);
        void ReportContact(FeedbackCue cue);
        void StopContact();
    }

    public interface ISceneFeedbackFactory
    {
        ISceneFeedback CreateFeedback(CancellationToken cancellationToken);
    }

    public interface ISceneFeedbackReceiver
    {
        void BindFeedback(ISceneFeedback feedback);
    }

    public sealed class NullSceneFeedback : ISceneFeedback
    {
        public static readonly NullSceneFeedback Instance = new NullSceneFeedback();
        private NullSceneFeedback() { }
        public void Play(FeedbackCue cue) { }
        public void ReportContact(FeedbackCue cue) { }
        public void StopContact() { }
        public void Dispose() { }
    }
}

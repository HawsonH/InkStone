using System;
using System.Collections.Generic;
using InkStone.Global.Contracts.Feedback;
using UnityEngine;

namespace InkStone.Feedback
{
    [Serializable]
    public sealed class FeedbackCueSettings
    {
        public FeedbackCue Cue;
        public AudioClip Clip;
        [Range(0f, 1f)] public float Gain = .65f;
        [Min(.02f)] public float MinimumInterval = .08f;
        public int HapticPriority;
        [Tooltip("Android HapticFeedbackConstants value; -1 disables haptics.")]
        public int AndroidPreset = -1;
    }

    [CreateAssetMenu(menuName = "InkStone/Feedback/Profile")]
    public sealed class FeedbackProfile : ScriptableObject
    {
        public AudioClip Music;
        [Range(0f, 1f)] public float MusicGain = .28f;
        [Range(0f, 1f)] public float ContactMusicGain = .65f;
        [Min(.01f)] public float MusicFadeSeconds = .8f;
        [Min(.01f)] public float ContactTimeout = .11f;
        [Min(.01f)] public float ContactFadeSeconds = .06f;
        [Range(1, 16)] public int VoiceLimit = 8;
        public List<FeedbackCueSettings> Cues = new List<FeedbackCueSettings>();

        public FeedbackCueSettings Find(FeedbackCue cue) => Cues.Find(item => item.Cue == cue);

        public static bool IsContact(FeedbackCue cue) =>
            cue == FeedbackCue.CarvingContact || cue == FeedbackCue.PolishingContact || cue == FeedbackCue.WaxingContact;
    }
}

using System;
using System.Collections.Generic;
using System.Threading;
using InkStone.Global.Contracts.Feedback;
using UnityEngine;
using UnityEngine.Audio;

namespace InkStone.Feedback
{
    [DisallowMultipleComponent]
    public sealed class GameFeedbackController : MonoBehaviour, ISceneFeedbackFactory
    {
        [SerializeField] private FeedbackProfile profile;
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioMixerGroup musicOutput;
        [SerializeField] private AudioMixerGroup effectsOutput;
        private readonly HapticArbiter _haptics = new HapticArbiter();
        private readonly List<PendingSound> _pending = new List<PendingSound>(16);
        private readonly Dictionary<FeedbackCue, float> _nextSound = new Dictionary<FeedbackCue, float>();
        private FeedbackAudioPlayer _audio;
        private bool _ready;
        private bool _focused = true;
        private bool _appPaused;
        private bool _overlay;
        private bool _hapticsEnabled = true;
        private bool _canHaptic;
        private int _epoch;
        private bool _started;
        private bool _hasSettings;
        private float _musicVolume;
        private float _effectsVolume;
        private bool Available => _ready && _focused && !_appPaused && isActiveAndEnabled;
        private bool ContactAllowed => Available && !_overlay && Time.timeScale > 0f;

        private void Awake()
        {
            EnsureAudio();
        }

        private void EnsureAudio()
        {
            if (_audio == null && profile != null) _audio = new FeedbackAudioPlayer(transform, profile, musicOutput, effectsOutput);
        }

        private void Start() { _started = true; if (_hasSettings) CommitSettings(); }

        public ISceneFeedback CreateFeedback(CancellationToken cancellationToken) => new SceneFeedbackHandle(this, cancellationToken);

        public void ApplySettings(float music, float effects, bool haptics)
        {
            EnsureAudio();
            if (profile == null || mixer == null || _audio == null)
            {
                Debug.LogError("Feedback profile or mixer is not configured.", this);
                return;
            }
            _musicVolume = Mathf.Clamp01(music);
            _effectsVolume = Mathf.Clamp01(effects);
            _hasSettings = true;
            _hapticsEnabled = haptics;
            _canHaptic = haptics && ContactAllowed;
            if (!haptics) { _haptics.Clear(); Interlocked.Increment(ref _epoch); }
            if (_started) CommitSettings();
        }

        private void CommitSettings()
        {
            mixer.SetFloat("MusicVolume", Decibels(_musicVolume));
            mixer.SetFloat("EffectsVolume", Decibels(_effectsVolume));
            _audio.SetMuted(_musicVolume <= 0f, _effectsVolume <= 0f);
            if (_ready) return;
            _ready = true;
            _audio.StartMusic();
        }

        public void SetOverlayOpen(bool open)
        {
            _overlay = open;
            _canHaptic = false;
            ClearTransientFeedback();
        }

        internal void Play(SceneFeedbackHandle owner, FeedbackCue cue)
        {
            if (!Available || !owner.IsAlive || FeedbackProfile.IsContact(cue) || (_overlay && cue != FeedbackCue.Button)) return;
            var settings = profile.Find(cue);
            if (settings != null && cue == FeedbackCue.Button)
            {
                var now = Time.unscaledTime;
                if (!_nextSound.TryGetValue(cue, out var next) || now >= next)
                {
                    _audio.Play(null, settings);
                    _nextSound[cue] = now + settings.MinimumInterval;
                }
                return;
            }
            if (settings != null && _pending.Count < 32) _pending.Add(new PendingSound(owner, settings));
        }

        internal void ReportContact(SceneFeedbackHandle owner, FeedbackCue cue)
        {
            if (!ContactAllowed || !owner.IsAlive || !FeedbackProfile.IsContact(cue)) return;
            var settings = profile.Find(cue);
            if (settings == null) return;
            var now = Time.unscaledTime;
            _audio.Contact(owner, settings, now);
            if (_hapticsEnabled) _haptics.Request(settings, now, owner.IsAliveCallback);
        }

        internal void StopContact(SceneFeedbackHandle owner) => _audio?.StopContact(owner);
        internal void Release(SceneFeedbackHandle owner) => _audio?.Release(owner);

        private void LateUpdate()
        {
            _canHaptic = _hapticsEnabled && ContactAllowed;
            if (!Available) { ClearTransientFeedback(); return; }
            var now = Time.unscaledTime;
            var highest = 0;
            foreach (var pending in _pending)
                if (pending.Owner.IsAlive) highest = Math.Max(highest, pending.Settings.HapticPriority);
            foreach (var pending in _pending)
            {
                var settings = pending.Settings;
                if (!pending.Owner.IsAlive || (highest >= 4 && settings.HapticPriority < highest)) continue;
                if (!_nextSound.TryGetValue(settings.Cue, out var next) || now >= next)
                {
                    _audio.Play(pending.Owner, settings);
                    _nextSound[settings.Cue] = now + settings.MinimumInterval;
                }
                if (_hapticsEnabled) _haptics.Request(settings, now, pending.Owner.IsAliveCallback);
            }
            _pending.Clear();
            _audio.Tick(now, Time.unscaledDeltaTime, ContactAllowed);
            if (!_hapticsEnabled || !_haptics.TryTake(now, out var pulse, out var alive)) return;
            var epoch = Volatile.Read(ref _epoch);
            AndroidHaptics.Play(pulse.AndroidPreset, () => _canHaptic && epoch == Volatile.Read(ref _epoch) && alive());
        }

        private void ClearTransientFeedback()
        {
            _pending.Clear();
            _haptics.Clear();
            _audio?.StopContact();
            Interlocked.Increment(ref _epoch);
        }

        private void OnApplicationFocus(bool focused) { _focused = focused; RefreshApplicationState(); }
        private void OnApplicationPause(bool paused) { _appPaused = paused; RefreshApplicationState(); }
        private void RefreshApplicationState()
        {
            _canHaptic = false;
            ClearTransientFeedback();
            _audio?.Suspend(!_focused || _appPaused);
        }
        private void OnDisable() { _canHaptic = false; ClearTransientFeedback(); _audio?.Suspend(true); }
        private void OnEnable() { if (_ready) _audio?.Suspend(!_focused || _appPaused); }
        public static float Decibels(float volume) => volume <= 0f ? -80f : 20f * Mathf.Log10(Mathf.Clamp01(volume));

        private readonly struct PendingSound
        {
            public PendingSound(SceneFeedbackHandle owner, FeedbackCueSettings settings) { Owner = owner; Settings = settings; }
            public SceneFeedbackHandle Owner { get; }
            public FeedbackCueSettings Settings { get; }
        }
    }
}

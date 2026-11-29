using InkStone.Global.Contracts.Feedback;
using UnityEngine;
using UnityEngine.Audio;

namespace InkStone.Feedback
{
    internal sealed class FeedbackAudioPlayer
    {
        private readonly AudioSource _music;
        private readonly AudioSource _contact;
        private readonly AudioSource[] _voices;
        private readonly SceneFeedbackHandle[] _owners;
        private readonly FeedbackProfile _profile;
        private SceneFeedbackHandle _contactOwner;
        private FeedbackCueSettings _contactCue;
        private float _contactTime = float.NegativeInfinity;
        private float _musicFade;
        private float _musicDuck = 1f;
        private int _nextVoice;

        public FeedbackAudioPlayer(Transform parent, FeedbackProfile profile, AudioMixerGroup musicGroup, AudioMixerGroup effectsGroup)
        {
            _profile = profile;
            _music = Source(parent, "Music", musicGroup, true);
            _contact = Source(parent, "ToolContact", effectsGroup, true);
            _voices = new AudioSource[profile.VoiceLimit];
            _owners = new SceneFeedbackHandle[_voices.Length];
            for (var i = 0; i < _voices.Length; i++) _voices[i] = Source(parent, "Effect" + i, effectsGroup, false);
        }

        public void StartMusic()
        {
            if (_music.isPlaying || _profile.Music == null) return;
            _music.clip = _profile.Music;
            _music.volume = 0f;
            _music.Play();
        }

        public void Play(SceneFeedbackHandle owner, FeedbackCueSettings settings)
        {
            if (settings.Clip == null) return;
            var index = _nextVoice++ % _voices.Length;
            for (var offset = 0; offset < _voices.Length; offset++)
            {
                var candidate = (index + offset) % _voices.Length;
                if (_voices[candidate].isPlaying) continue;
                index = candidate;
                break;
            }
            _owners[index] = owner;
            _voices[index].clip = settings.Clip;
            _voices[index].volume = settings.Gain;
            _voices[index].Play();
        }

        public void Contact(SceneFeedbackHandle owner, FeedbackCueSettings settings, float now)
        {
            if (settings.Clip == null) return;
            if (_contactOwner != owner || _contactCue != settings)
            {
                _contact.Stop();
                _contact.volume = 0f;
                _contact.clip = settings.Clip;
            }
            _contactOwner = owner;
            _contactCue = settings;
            _contactTime = now;
            if (!_contact.isPlaying) _contact.Play();
        }

        public void StopContact(SceneFeedbackHandle owner = null)
        {
            if (owner != null && owner != _contactOwner) return;
            if (owner != null) { _contactTime = float.NegativeInfinity; return; }
            _contact.Stop();
            _contactOwner = null;
            _contactTime = float.NegativeInfinity;
        }

        public void Tick(float now, float delta, bool canContact)
        {
            var effective = canContact && _contactOwner != null && _contactOwner.IsAlive && now - _contactTime <= _profile.ContactTimeout;
            var target = effective ? _contactCue.Gain : 0f;
            _contact.volume = Mathf.MoveTowards(_contact.volume, target, delta / _profile.ContactFadeSeconds);
            if (!effective && _contact.volume <= .001f) StopContact();
            _musicFade = Mathf.MoveTowards(_musicFade, 1f, delta / _profile.MusicFadeSeconds);
            _musicDuck = Mathf.MoveTowards(_musicDuck, effective ? _profile.ContactMusicGain : 1f, delta * 3f);
            _music.volume = _profile.MusicGain * _musicFade * _musicDuck;
            for (var i = 0; i < _voices.Length; i++)
                if (_owners[i] != null && !_owners[i].IsAlive) { _voices[i].Stop(); _owners[i] = null; }
        }

        public void Release(SceneFeedbackHandle owner)
        {
            if (_contactOwner == owner) StopContact();
            for (var i = 0; i < _voices.Length; i++)
                if (_owners[i] == owner) { _voices[i].Stop(); _owners[i] = null; }
        }

        public void Suspend(bool suspended)
        {
            StopContact();
            if (suspended)
            {
                _music.Pause();
                foreach (var voice in _voices) voice.Stop();
            }
            else _music.UnPause();
        }

        public void SetMuted(bool music, bool effects)
        {
            _music.mute = music;
            _contact.mute = effects;
            foreach (var voice in _voices) voice.mute = effects;
        }

        private static AudioSource Source(Transform parent, string name, AudioMixerGroup group, bool loop)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = loop;
            source.outputAudioMixerGroup = group;
            return source;
        }
    }
}

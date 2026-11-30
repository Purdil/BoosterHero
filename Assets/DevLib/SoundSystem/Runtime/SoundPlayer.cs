using System;
using System.Threading.Tasks;
using DevLib.ObjectPool.Runtime;
using UnityEngine;
using UnityEngine.Audio;
using Random = UnityEngine.Random;

namespace DevLib.SoundSystem.Runtime
{
    [RequireComponent(typeof(AudioSource))]
    public class SoundPlayer : PoolableMono
    {
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioMixerGroup musicGroup;
        
        private AudioSource _audioSource;
        private SoundClipSO _activeClip;
        
        public event Action<SoundPlayer> OnSoundFinished;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
        }

        private void OnEnable() => SoundVolumeSettings.ChannelsChanged += ApplyVolume;

        private void OnDisable()
        {
            SoundVolumeSettings.ChannelsChanged -= ApplyVolume;
            _activeClip = null;
        }

        public void PlaySound(SoundClipSO clipData)
        {
            if (clipData.audioType == AudioTypes.Sfx)
            {
                _audioSource.outputAudioMixerGroup = sfxGroup;
            }
            else if (clipData.audioType == AudioTypes.Music)
            {
                _audioSource.outputAudioMixerGroup = musicGroup;
            }

            _activeClip = clipData;
            ApplyVolume();
            _audioSource.pitch = clipData.pitch;
            if (clipData.randomizePitch)
            {
                _audioSource.pitch += Random.Range(-clipData.randomPitchModifier, clipData.randomPitchModifier);
            }
            _audioSource.clip = clipData.clip;
            _audioSource.loop = clipData.loop;

            float startTime = clipData.startTime;
            float endTime   = clipData.endTime > startTime ? clipData.endTime : clipData.clip.length;

            _audioSource.timeSamples = Mathf.RoundToInt(startTime * clipData.clip.frequency);
            _audioSource.Play();

            if (!clipData.loop)
            {
                float duration = (endTime - startTime) / Mathf.Abs(_audioSource.pitch);
                _ = DisableSoundTimer(duration + 0.2f);
            }
        }

        private void ApplyVolume()
        {
            if (_activeClip != null)
                _audioSource.volume = _activeClip.volume * SoundVolumeSettings.GetChannelVolume(_activeClip.audioType);
        }
        private async Task DisableSoundTimer(float time)
        {
            await Awaitable.WaitForSecondsAsync(time);
            _audioSource.Stop();
            OnSoundFinished?.Invoke(this);
        }

        public void ForceStopSound()
        {
            _audioSource.Stop();
        }

    }
}

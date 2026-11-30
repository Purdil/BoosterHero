using System;
using UnityEngine;

namespace DevLib.SoundSystem.Runtime
{
    public static class SoundVolumeSettings
    {
        private const string MasterKey = "BoosterHero.MasterVolume";
        private const string MusicKey = "BoosterHero.MusicVolume";
        private const string SfxKey = "BoosterHero.SfxVolume";

        public static float Master { get; private set; } = 1f;
        public static float Music { get; private set; } = 1f;
        public static float Sfx { get; private set; } = 1f;
        public static event Action ChannelsChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            Master = Read(MasterKey);
            Music = Read(MusicKey);
            Sfx = Read(SfxKey);
            AudioListener.volume = Master;
        }

        public static float GetChannelVolume(AudioTypes type) => type == AudioTypes.Music ? Music : Sfx;

        public static void SetMaster(float volume)
        {
            Master = Mathf.Clamp01(volume);
            AudioListener.volume = Master;
            PlayerPrefs.SetFloat(MasterKey, Master);
        }

        public static void SetChannel(AudioTypes type, float volume)
        {
            volume = Mathf.Clamp01(volume);
            if (type == AudioTypes.Music)
            {
                Music = volume;
                PlayerPrefs.SetFloat(MusicKey, Music);
            }
            else
            {
                Sfx = volume;
                PlayerPrefs.SetFloat(SfxKey, Sfx);
            }
            ChannelsChanged?.Invoke();
        }

        private static float Read(string key) => Mathf.Clamp01(PlayerPrefs.GetFloat(key, 1f));
    }
}

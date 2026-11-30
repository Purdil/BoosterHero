using System;
using DevLib.SoundSystem.Runtime;
using UnityEngine;
using UnityEngine.UIElements;

namespace _Project._Scripts.GameManager
{
    internal sealed class AudioSettingsView : IDisposable
    {
        private readonly SliderBinding _master;
        private readonly SliderBinding _music;
        private readonly SliderBinding _sfx;

        public AudioSettingsView(VisualElement root)
        {
            _master = new SliderBinding(root, "settings-master", SoundVolumeSettings.SetMaster);
            _music = new SliderBinding(root, "settings-bgm", value => SoundVolumeSettings.SetChannel(AudioTypes.Music, value));
            _sfx = new SliderBinding(root, "settings-sfx", value => SoundVolumeSettings.SetChannel(AudioTypes.Sfx, value));
        }

        public void Refresh()
        {
            _master.Refresh(SoundVolumeSettings.Master);
            _music.Refresh(SoundVolumeSettings.Music);
            _sfx.Refresh(SoundVolumeSettings.Sfx);
        }

        public void Dispose()
        {
            _master.Unbind();
            _music.Unbind();
            _sfx.Unbind();
        }

        private sealed class SliderBinding
        {
            private readonly SliderInt _slider;
            private readonly Label _label;
            private readonly Action<float> _setVolume;

            public SliderBinding(VisualElement root, string name, Action<float> setVolume)
            {
                _slider = root.Q<SliderInt>(name);
                _label = root.Q<Label>(name + "-value");
                _setVolume = setVolume;
                _slider?.RegisterValueChangedCallback(OnValueChanged);
            }

            public void Refresh(float volume)
            {
                int percent = Mathf.RoundToInt(volume * 100f);
                _slider?.SetValueWithoutNotify(percent);
                SetLabel(percent);
            }

            public void Unbind() => _slider?.UnregisterValueChangedCallback(OnValueChanged);

            private void OnValueChanged(ChangeEvent<int> evt)
            {
                _setVolume(evt.newValue / 100f);
                SetLabel(evt.newValue);
            }

            private void SetLabel(int percent)
            {
                if (_label != null) _label.text = percent + "%";
            }
        }
    }
}

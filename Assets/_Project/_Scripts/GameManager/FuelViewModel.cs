using System;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

namespace _Project._Scripts.GameManager
{
    [CreateAssetMenu(fileName = "FuelViewModel", menuName = "ViewModel/FuelViewModel", order = 0)]
    public class FuelViewModel : ScriptableObject, INotifyBindablePropertyChanged
    {
        public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

        [CreateProperty] public string CurrentFuel = "0";
        [CreateProperty] public float FuelPercent;
        [CreateProperty] public StyleLength FillHeight { get; private set; }
        [CreateProperty] public StyleColor FillColor { get; private set; }

        public void SetFuel(float current, float max)
        {
            string text = Mathf.CeilToInt(Mathf.Clamp(current, 0f, Mathf.Max(0f, max))).ToString();
            float percent = max > 0f ? Mathf.Clamp01(current / max) * 100f : 0f;
            StyleLength height = new StyleLength(Length.Percent(percent));
            StyleColor color = new StyleColor(percent < 25f
                ? new Color32(201, 83, 80, 255)
                : new Color32(230, 179, 107, 255));

            if (FillHeight != height)
            {
                FillHeight = height;
                Notify(nameof(FillHeight));
            }

            if (FillColor != color)
            {
                FillColor = color;
                Notify(nameof(FillColor));
            }

            if (CurrentFuel != text)
            {
                CurrentFuel = text;
                Notify(nameof(CurrentFuel));
            }

            if (FuelPercent != percent)
            {
                FuelPercent = percent;
                Notify(nameof(FuelPercent));
            }
        }

        private void Notify(string propName)
            => propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(propName));
    }
}

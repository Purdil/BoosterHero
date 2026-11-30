using UnityEngine;
using UnityEngine.UIElements;

namespace _Project._Scripts.GameManager
{
    internal static class UiMotion
    {
        public static float Overshoot(float progress)
        {
            float remaining = Mathf.Clamp01(progress) - 1f;
            return 1f + remaining * remaining * (2.45f * remaining + 1.45f);
        }

        public static float Punch(float elapsed, float duration)
        {
            float t = Mathf.Clamp01(elapsed / duration);
            return Mathf.Sin(t * (Mathf.PI * 2f)) * (1f - t);
        }

        public static void Pose(VisualElement element, float y, float scale, float opacity = 1f)
        {
            element.style.translate = new Translate(0f, y, 0f);
            element.style.scale = new Scale(new Vector3(scale, scale, 1f));
            element.style.opacity = opacity;
        }
    }
}

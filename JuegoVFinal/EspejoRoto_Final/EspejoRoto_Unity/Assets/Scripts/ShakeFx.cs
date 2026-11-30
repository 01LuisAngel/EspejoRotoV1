using UnityEngine;

namespace EspejoRoto
{
    /// <summary>Sacudida horizontal de la validación del nombre.</summary>
    public class ShakeFx : MonoBehaviour
    {
        public float duration = 0.45f;
        public float distance = NoirTheme.Cqw;

        private RectTransform rect;
        private Vector2 home;
        private float time = -1f;

        private void Awake()
        {
            rect = (RectTransform)transform;
            home = rect.anchoredPosition;
        }

        public void Play()
        {
            time = 0f;
        }

        private void OnDisable()
        {
            time = -1f;
            if (rect != null) rect.anchoredPosition = home;
        }

        private void Update()
        {
            if (time < 0f) return;
            time += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(time / duration);
            float offset = -Mathf.Sin(t * Mathf.PI * 4f) * distance * (t < 1f ? 1f : 0f);
            rect.anchoredPosition = home + new Vector2(offset, 0f);
            if (t >= 1f) time = -1f;
        }
    }
}

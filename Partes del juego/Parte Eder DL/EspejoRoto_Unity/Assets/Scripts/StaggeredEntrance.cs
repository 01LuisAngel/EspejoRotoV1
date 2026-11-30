using UnityEngine;

namespace EspejoRoto
{
    /// <summary>Entrada escalonada de la lista de créditos.</summary>
    public class StaggeredEntrance : MonoBehaviour
    {
        public CanvasGroup[] rows;
        public RectTransform[] contents;
        public float delayStep = 0.15f;
        public float duration = 0.6f;

        private float start;

        private void OnEnable()
        {
            start = Time.unscaledTime;
            Apply();
        }

        private void Update()
        {
            Apply();
        }

        private void Apply()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - start - i * delayStep) / duration));
                rows[i].alpha = t;
                contents[i].anchoredPosition = new Vector2(-(1f - t) * 2f * NoirTheme.Cqw, 0f);
            }
        }
    }
}

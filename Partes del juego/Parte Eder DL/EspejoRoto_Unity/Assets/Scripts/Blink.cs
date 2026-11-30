using UnityEngine;
using UnityEngine.UI;

namespace EspejoRoto
{
    /// <summary>Parpadeo del indicador de avance (animación "bl" del CSS).</summary>
    [RequireComponent(typeof(Graphic))]
    public class Blink : MonoBehaviour
    {
        public float period = 1f;
        public float minimumAlpha = 0.2f;

        private Graphic graphic;

        private void Awake()
        {
            graphic = GetComponent<Graphic>();
        }

        private void Update()
        {
            float wave = 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * Mathf.PI * 2f / period);
            graphic.canvasRenderer.SetAlpha(Mathf.Lerp(minimumAlpha, 1f, wave));
        }
    }
}

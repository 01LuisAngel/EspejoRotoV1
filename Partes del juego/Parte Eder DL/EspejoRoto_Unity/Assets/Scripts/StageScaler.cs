using UnityEngine;

namespace EspejoRoto
{
    /// <summary>Mantiene el escenario de 1920x1080 centrado en 16:9 en cualquier pantalla.</summary>
    [ExecuteAlways]
    public class StageScaler : MonoBehaviour
    {
        public RectTransform canvasRect;

        private void LateUpdate()
        {
            if (canvasRect == null) return;
            Vector2 size = canvasRect.rect.size;
            float scale = Mathf.Min(size.x / 1920f, size.y / 1080f);
            if (scale > 0f && !Mathf.Approximately(transform.localScale.x, scale))
                transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}

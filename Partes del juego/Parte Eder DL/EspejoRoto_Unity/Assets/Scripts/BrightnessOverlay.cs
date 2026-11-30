using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace EspejoRoto
{
    /// <summary>Equivale a filter:brightness() del CSS (multiplica el color de toda la pantalla).</summary>
    [RequireComponent(typeof(Image))]
    public class BrightnessOverlay : MonoBehaviour
    {
        public Shader shader;

        private Material material;

        public void SetBrightness(float value)
        {
            Image image = GetComponent<Image>();
            if (material == null)
            {
                material = new Material(shader);
                image.material = material;
            }
            bool darker = value < 1f;
            // Oscurecer: destino * v.  Aclarar: destino + destino * (v - 1).
            material.SetInt("_SrcBlend", (int)BlendMode.DstColor);
            material.SetInt("_DstBlend", (int)(darker ? BlendMode.Zero : BlendMode.One));
            float k = darker ? value : value - 1f;
            image.color = new Color(k, k, k, 1f);
            image.enabled = !Mathf.Approximately(value, 1f);
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}

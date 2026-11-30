using UnityEngine;
using UnityEngine.UI;

namespace EspejoRoto
{
    /// <summary>Asigna al Text la fuente que le corresponde al arrancar.</summary>
    [RequireComponent(typeof(Text))]
    public class ThemedText : MonoBehaviour
    {
        public FontRole role;

        private void Awake()
        {
            Font font = FontProvider.Get(role);
            if (font != null) GetComponent<Text>().font = font;
        }
    }
}

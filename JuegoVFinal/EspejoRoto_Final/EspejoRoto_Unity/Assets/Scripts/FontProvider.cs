using UnityEngine;

namespace EspejoRoto
{
    public enum FontRole
    {
        Typewriter,
        Serif
    }

    /// <summary>Usa las fuentes de Assets/Fonts si existen; si no, fuentes del sistema.</summary>
    [DefaultExecutionOrder(-100)]
    public class FontProvider : MonoBehaviour
    {
        public Font typewriterAsset;
        public Font serifAsset;

        private static Font typewriter;
        private static Font serif;

        private void Awake()
        {
            typewriter = typewriterAsset != null
                ? typewriterAsset
                : FromSystem("Special Elite", "Courier New", "Courier", "Liberation Mono", "DejaVu Sans Mono");
            serif = serifAsset != null
                ? serifAsset
                : FromSystem("Cormorant Garamond", "Georgia", "Times New Roman", "Liberation Serif", "DejaVu Serif");
        }

        private static Font FromSystem(params string[] candidates)
        {
            string[] installed = Font.GetOSInstalledFontNames();
            foreach (string candidate in candidates)
                if (System.Array.IndexOf(installed, candidate) >= 0)
                    return Font.CreateDynamicFontFromOSFont(candidate, 32);
            return null;
        }

        public static Font Get(FontRole role)
        {
            return role == FontRole.Serif ? serif : typewriter;
        }
    }
}

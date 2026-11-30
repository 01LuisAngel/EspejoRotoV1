using UnityEngine;
using UnityEngine.UI;

namespace EspejoRoto
{
    /// <summary>Capítulo, reloj, barra superior, menú de pausa y avisos.</summary>
    public class HUDController : MonoBehaviour
    {
        public GameObject hudRoot;
        public Text chapterText;
        public Text clockText;
        public GameObject pausePanel;
        public CanvasGroup toast;
        public Text toastText;
        public float toastSeconds = 1.7f;

        private float toastTimer;

        private void Awake()
        {
            toast.alpha = 0f;
        }

        public void SetVisible(bool visible)
        {
            hudRoot.SetActive(visible);
        }

        public void SetChapter(string chapter)
        {
            chapterText.text = (chapter ?? "").ToUpperInvariant();
        }

        public void SetClock(int seconds)
        {
            clockText.text = NoirTheme.FormatTime(seconds);
        }

        public void SetPauseOpen(bool open)
        {
            pausePanel.SetActive(open);
        }

        public void Flash(string message)
        {
            toastText.text = message;
            RectTransform rect = (RectTransform)toast.transform;
            rect.sizeDelta = new Vector2(toastText.preferredWidth + 84f, rect.sizeDelta.y);
            toast.alpha = 1f;
            toastTimer = toastSeconds;
        }

        private void Update()
        {
            if (toastTimer <= 0f) return;
            toastTimer -= Time.unscaledDeltaTime;
            if (toastTimer <= 0f) toast.alpha = 0f;
        }
    }
}

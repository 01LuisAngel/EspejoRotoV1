using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EspejoRoto
{
    public enum OverlayId
    {
        None,
        Name,
        Slots,
        Exit,
        Bye,
        Log,
        Options,
        Profiles,
        Credits
    }

    [Serializable]
    public class OverlayPanel
    {
        public OverlayId id;
        public GameObject root;
    }

    [Serializable]
    public class SlotView
    {
        public Button button;
        public NoirButtonFx fx;
        public Text title;
        public Text date;
        public Text info;
    }

    /// <summary>Contenido de las pantallas superpuestas (nombre, ranuras, historial, opciones, final...).</summary>
    public class OverlayScreens : MonoBehaviour
    {
        [Header("Pantallas")]
        public GameObject titleScreen;
        public GameObject endingScreen;
        public OverlayPanel[] panels;
        public Text savedLabel;

        [Header("Nombre")]
        public InputField nameInput;
        public ShakeFx nameShake;
        public ChamferGraphic nameFrame;
        public Text nameError;

        [Header("Ranuras")]
        public Text slotsTitle;
        public SlotView[] slotViews;

        [Header("Historial")]
        public ScrollRect logScroll;
        public RectTransform logContent;
        public Text logTemplate;

        [Header("Opciones")]
        public Slider brightnessSlider;
        public Slider musicSlider;
        public Slider typeSlider;
        public Text musicValue;
        public Text typeValue;
        public Text musicPauseLabel;
        public Text musicMuteLabel;
        public Text typeMuteLabel;
        public NoirButtonFx[] speedButtons;
        public Image[] swatchRings;
        public BrightnessOverlay brightnessOverlay;

        [Header("Perfiles")]
        public Image detectiveCardImage;
        public Image detectiveCardBackground;
        public Text detectiveCardName;
        public Text detectiveCardText;
        public Sprite detectiveShadow;
        public Sprite detectiveRevealed;

        [Header("Final")]
        public Text endingTitle;
        public Text endingText;
        public Text endingCaption;
        public CanvasGroup endingShadow;
        public CanvasGroup endingReveal;
        public CanvasGroup endingFlash;
        public CanvasGroup endingCaptionGroup;

        private readonly List<Text> logLines = new List<Text>();
        private float revealStart = -1f;

        public void Initialize()
        {
            logTemplate.gameObject.SetActive(false);
            Apply(GameState.Title, OverlayId.None);
        }

        public void Apply(GameState state, OverlayId overlay)
        {
            bool clear = overlay == OverlayId.None;
            titleScreen.SetActive(clear && state == GameState.Title);
            endingScreen.SetActive(clear && state == GameState.Ending);
            foreach (OverlayPanel panel in panels) panel.root.SetActive(panel.id == overlay);
        }

        public void SetSavedLabel(string text)
        {
            savedLabel.text = text;
        }

        // ------------------------------------------------------------------ nombre
        public void ResetNameInput()
        {
            nameInput.SetTextWithoutNotify("");
            ShowNameError(false);
            nameInput.Select();
            nameInput.ActivateInputField();
        }

        public void ShowNameError(bool visible)
        {
            nameError.text = visible ? "⚠ Debes ingresar tu nombre antes de comenzar la investigación." : "";
            Color border = visible ? NoirTheme.ErrorBorder : NoirTheme.Steel;
            nameFrame.SetBorder(border, border, border);
            if (!visible) return;
            nameShake.Play();
            nameInput.ActivateInputField();
        }

        // ------------------------------------------------------------------ ranuras
        public void RenderSlots(SaveData[] slots, bool saving)
        {
            slotsTitle.text = saving ? "GUARDAR PARTIDA" : "CARGAR PARTIDA";
            for (int i = 0; i < slotViews.Length; i++)
            {
                SlotView view = slotViews[i];
                SaveData slot = slots[i];
                view.title.text = "RANURA " + (i + 1);
                if (slot == null)
                {
                    view.date.text = "";
                    view.info.text = "— Vacía —";
                    view.fx.SetInteractable(saving);
                    continue;
                }
                view.date.text = DateTimeOffset.FromUnixTimeMilliseconds(slot.timestamp)
                    .LocalDateTime.ToString("dd/MM/yy, HH:mm");
                string chapter = string.IsNullOrEmpty(slot.chapter) ? "Capítulo 1" : slot.chapter;
                view.info.text = chapter + " · " + slot.playerName + " · " + NoirTheme.FormatTime(slot.playSeconds);
                view.fx.SetInteractable(true);
            }
        }

        // ------------------------------------------------------------------ historial
        // Un Text por entrada: uno solo superaría el límite de vértices de uGUI.
        public void RenderLog(List<LogEntry> log)
        {
            while (logLines.Count < log.Count)
            {
                Text line = Instantiate(logTemplate, logContent);
                logLines.Add(line);
            }
            for (int i = 0; i < logLines.Count; i++)
            {
                bool used = i < log.Count;
                logLines[i].gameObject.SetActive(used);
                if (!used) continue;
                LogEntry entry = log[i];
                logLines[i].text = string.IsNullOrEmpty(entry.who)
                    ? entry.text
                    : "<color=#f59443>" + entry.who + ":</color> " + entry.text;
            }
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(logContent);
            logScroll.verticalNormalizedPosition = 0f;
        }

        // ------------------------------------------------------------------ opciones
        public void PaintOptions(float brightness, int swatch, int speed, ProceduralAudio audioDirector, bool paused)
        {
            brightnessSlider.SetValueWithoutNotify(brightness);
            int music = Mathf.RoundToInt(audioDirector.MusicVolume * 100f);
            int typing = Mathf.RoundToInt(audioDirector.TypeVolume * 100f);
            musicSlider.SetValueWithoutNotify(music);
            typeSlider.SetValueWithoutNotify(typing);
            musicValue.text = music + "%";
            typeValue.text = typing + "%";
            musicPauseLabel.text = paused ? "Reanudar" : "Pausar";
            musicMuteLabel.text = audioDirector.MusicMuted ? "Activar" : "Silenciar";
            typeMuteLabel.text = audioDirector.TypeMuted ? "Activar" : "Silenciar";
            for (int i = 0; i < speedButtons.Length; i++) speedButtons[i].SetPressed(i == speed);
            for (int i = 0; i < swatchRings.Length; i++)
                swatchRings[i].color = i == swatch ? Color.white : new Color(1f, 1f, 1f, 0.35f);
        }

        // ------------------------------------------------------------------ perfiles y final
        public void PaintDetective(bool seen)
        {
            detectiveCardImage.sprite = seen ? detectiveRevealed : detectiveShadow;
            detectiveCardBackground.color = seen ? Color.white : NoirTheme.Hex("#2a2d33");
            detectiveCardName.text = seen ? "El Inspector" : "El Detective";
            detectiveCardText.text = seen
                ? "El inspector que guió la investigación. Ahora ya conoces su rostro."
                : "El inspector que guía la investigación: el personaje que controla el jugador.";
        }

        public void ShowEnding(string title, string text, bool bad)
        {
            endingTitle.text = title;
            endingText.text = text;
            endingCaption.text = bad
                ? "El rostro tras la sombra: el inspector que no pudo contarla."
                : "El rostro tras la sombra: el inspector que descubrió la verdad.";
            revealStart = Time.unscaledTime;
            UpdateReveal();
        }

        private void Update()
        {
            if (revealStart >= 0f && endingScreen.activeSelf) UpdateReveal();
        }

        // Se calcula por tiempo para no perderse si se abren los créditos a mitad de la animación.
        private void UpdateReveal()
        {
            float elapsed = Time.unscaledTime - revealStart - 0.9f;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 2.6f));
            endingShadow.alpha = 1f - k;
            endingReveal.alpha = k;
            endingFlash.alpha = Mathf.Sin(k * Mathf.PI) * 0.45f;
            endingCaptionGroup.alpha = Mathf.Clamp01((elapsed - 1.6f) / 1.8f) * 0.85f;
        }
    }
}

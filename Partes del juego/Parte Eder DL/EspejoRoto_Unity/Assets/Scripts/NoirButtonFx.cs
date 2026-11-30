using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EspejoRoto
{
    /// <summary>Estados normal, resaltado, pulsado y deshabilitado de los botones noir.</summary>
    public class NoirButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Button button;
        public ChamferGraphic background;
        public Image accentBar;
        public CanvasGroup group;

        private bool hovered;
        private bool pressed;

        private void OnEnable()
        {
            hovered = false;
            Paint();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            Paint();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            Paint();
        }

        public void SetPressed(bool value)
        {
            pressed = value;
            Paint();
        }

        public void SetInteractable(bool value)
        {
            button.interactable = value;
            Paint();
        }

        private void Paint()
        {
            if (background == null || button == null) return;
            bool active = button.interactable;
            if (group != null) group.alpha = active ? 1f : 0.5f;

            Color top = NoirTheme.ButtonTop;
            Color bottom = NoirTheme.ButtonBottom;
            Color border = NoirTheme.Steel;
            Color accent = NoirTheme.Gold;
            if (pressed)
            {
                top = NoirTheme.PressedTop;
                bottom = NoirTheme.PressedBottom;
                border = NoirTheme.Ice;
            }
            else if (hovered && active)
            {
                top = NoirTheme.ButtonHoverTop;
                bottom = NoirTheme.ButtonHoverBottom;
                border = NoirTheme.Ice;
                accent = NoirTheme.Gold2;
            }
            top.a = bottom.a = 0.95f;
            background.SetFill(top, bottom);
            background.SetBorder(border, border, border);
            if (accentBar != null) accentBar.color = accent;
        }
    }
}

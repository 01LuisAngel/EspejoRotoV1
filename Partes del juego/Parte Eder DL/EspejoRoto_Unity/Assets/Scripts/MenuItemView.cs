using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EspejoRoto
{
    /// <summary>Una opción de los menús de inicio o de pausa.</summary>
    public class MenuItemView : MonoBehaviour, IPointerEnterHandler
    {
        public string action;
        public MenuSelector selector;
        public Button button;
        public Text label;
        public GameObject[] selectedDecoration;
        public CanvasGroup group;

        [Header("Solo menú de pausa")]
        public ChamferGraphic frame;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button.interactable) selector.Mark(this);
        }

        public void SetSelected(bool selected)
        {
            foreach (GameObject decoration in selectedDecoration) decoration.SetActive(selected);
            if (frame == null)
            {
                label.color = NoirTheme.Hex(selected ? "#ffe6de" : "#cdd2cf");
                return;
            }
            label.color = selected ? Color.white : NoirTheme.Hex("#d3d9df");
            if (selected)
            {
                frame.SetFill(NoirTheme.PressedTop, NoirTheme.PressedBottom);
                frame.SetBorder(NoirTheme.Hex("#e0c68e"), NoirTheme.Ice, NoirTheme.Hex("#9ccbee"));
            }
            else
            {
                frame.SetFill(NoirTheme.Hex("#1b212a"), NoirTheme.Hex("#0e1217"));
                frame.SetBorder(NoirTheme.Hex("#a98355"), NoirTheme.Hex("#3d434c"), NoirTheme.Hex("#4b5159"));
            }
        }

        public void SetInteractable(bool value)
        {
            button.interactable = value;
            if (group != null) group.alpha = value ? 1f : 0.33f;
        }
    }
}

using UnityEngine;

namespace EspejoRoto
{
    /// <summary>Selección con ratón y teclado (flechas, W/S, Enter, Espacio).</summary>
    public class MenuSelector : MonoBehaviour
    {
        public MenuItemView[] items;

        private int selected = -1;

        public void Mark(MenuItemView item)
        {
            selected = System.Array.IndexOf(items, item);
            Paint();
        }

        public void PickFirst()
        {
            selected = -1;
            Step(1);
        }

        public void Step(int direction)
        {
            int count = items.Length;
            int index = selected;
            for (int tries = 0; tries < count; tries++)
            {
                index = index < 0 ? 0 : (index + direction + count) % count;
                if (!items[index].button.interactable) continue;
                selected = index;
                break;
            }
            Paint();
        }

        public void ActivateSelected()
        {
            if (selected >= 0 && selected < items.Length && items[selected].button.interactable)
                items[selected].button.onClick.Invoke();
        }

        public void ClearSelection()
        {
            selected = -1;
            Paint();
        }

        public void SetInteractable(string action, bool value)
        {
            foreach (MenuItemView item in items)
                if (item.action == action) item.SetInteractable(value);
        }

        private void Paint()
        {
            for (int i = 0; i < items.Length; i++) items[i].SetSelected(i == selected);
        }
    }
}

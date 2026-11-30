using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace EspejoRoto
{
    /// <summary>Evento al soltar un deslizador (prueba del volumen de tecleo).</summary>
    public class SliderReleaseRelay : MonoBehaviour, IPointerUpHandler
    {
        public UnityEvent released = new UnityEvent();

        public void OnPointerUp(PointerEventData eventData)
        {
            released.Invoke();
        }
    }
}

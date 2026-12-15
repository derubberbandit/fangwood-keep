using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Fangwood.UI
{
    /// <summary>Forwards uGUI pointer events (any mouse button, hover) to callbacks, for menus built in code.</summary>
    public class UiPointer : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<PointerEventData> Clicked;
        public Action Entered;
        public Action Exited;

        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke(eventData);
        public void OnPointerEnter(PointerEventData eventData) => Entered?.Invoke();
        public void OnPointerExit(PointerEventData eventData) => Exited?.Invoke();
    }
}

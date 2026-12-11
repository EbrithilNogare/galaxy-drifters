using UnityEngine;
using UnityEngine.EventSystems;

namespace GD.Features.Fit.View
{
    /// <summary>What a press, a drag or a drop on a part of the Fit screen means. Three kinds of part wear it: a drawer row (<see cref="Module"/> and <see cref="Mark"/>, no cell), a slot or module on the ship
    /// (<see cref="Cell"/>, and <see cref="Module"/> when something is fitted there). The screen decides; this only forwards the events.</summary>
    sealed class FitPointer : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public FitScreen Screen;
        public int Cell = -1, Mark;
        public string Module;

        public bool IsDrawer => Cell < 0;
        public bool IsFitted => Cell >= 0 && Module != null;

        public void OnPointerClick(PointerEventData e) => Screen.Clicked(this);
        public void OnBeginDrag(PointerEventData e) => Screen.BeginDrag(this);
        public void OnDrag(PointerEventData e) => Screen.Drag(e.position);
        public void OnEndDrag(PointerEventData e) => Screen.EndDrag();
        public void OnDrop(PointerEventData e) => Screen.Drop(this);
    }

    /// <summary>A press on something that is not a module or a slot (a tab).</summary>
    sealed class FitClick : MonoBehaviour, IPointerClickHandler
    {
        public System.Action Do;

        public void OnPointerClick(PointerEventData e) => Do?.Invoke();
    }
}

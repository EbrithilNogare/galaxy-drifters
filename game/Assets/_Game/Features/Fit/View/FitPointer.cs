using UnityEngine;
using UnityEngine.EventSystems;

namespace GD.Features.Fit.View
{
    /// <summary>A module of the list on the Fit screen (<see cref="Module"/> and <see cref="Mark"/>): a tap takes it in hand, a drag carries it over the ship. The screen decides; this only forwards the events.</summary>
    sealed class FitPointer : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public FitScreen Screen;
        public int Mark;
        public string Module;

        public void OnPointerClick(PointerEventData e) => Screen.TapList(Module, Mark);
        public void OnBeginDrag(PointerEventData e) => Screen.BeginDrag(Module, Mark, -1, e.position, e.pressEventCamera);
        public void OnDrag(PointerEventData e) => Screen.Drag(e.position, e.pressEventCamera);
        public void OnEndDrag(PointerEventData e) => Screen.EndDrag();
    }

    /// <summary>The 3D picture of the ship: a tap on a place, a drag that starts on a fitted module (it moves), and the drop of a module carried there. Where the pointer is on the model the screen finds out
    /// (<see cref="FitScreen.PlaceAt"/>: the tiles projected into the picture).</summary>
    sealed class FitStage : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public FitScreen Screen;
        bool moving;

        public void OnPointerClick(PointerEventData e) => Screen.TapPlace(Screen.PlaceAt(e.position, e.pressEventCamera));

        public void OnBeginDrag(PointerEventData e)
        {
            moving = Screen.BeginMove(Screen.PlaceAt(e.pressPosition, e.pressEventCamera), e.position, e.pressEventCamera);
        }

        public void OnDrag(PointerEventData e) { if (moving) Screen.Drag(e.position, e.pressEventCamera); }
        public void OnEndDrag(PointerEventData e) { if (moving) Screen.EndDrag(); moving = false; }
        public void OnDrop(PointerEventData e) => Screen.DropOnShip(e.position, e.pressEventCamera);
    }

    /// <summary>The module list as a place to drop on: a fitted module dragged there comes out of the ship.</summary>
    sealed class FitList : MonoBehaviour, IDropHandler
    {
        public FitScreen Screen;

        public void OnDrop(PointerEventData e) => Screen.DropOnList();
    }
}

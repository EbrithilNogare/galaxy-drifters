using UnityEngine;
using UnityEngine.EventSystems;

namespace GD.Features.Map.View
{
    /// <summary>Turns the System level round its star while dragged: by the angle the pointer goes round the star.</summary>
    sealed class MapSpin : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        MapScreen screen;
        float last;

        public void Init(MapScreen screen) => this.screen = screen;

        Vector2 Stage(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var local);
            return new Vector2(local.x - rt.rect.xMin, rt.rect.yMax - local.y);
        }

        public void OnBeginDrag(PointerEventData e) => last = screen.AngleAt(Stage(e));

        public void OnDrag(PointerEventData e)
        {
            var now = screen.AngleAt(Stage(e));
            screen.Turn(Mathf.DeltaAngle(last * Mathf.Rad2Deg, now * Mathf.Rad2Deg) * Mathf.Deg2Rad);
            last = now;
        }
    }
}

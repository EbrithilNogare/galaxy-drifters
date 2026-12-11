using UnityEngine;

namespace GD.UI
{
    /// <summary>Keeps a part in the middle of its parent at whole art pixels (a centre anchor lands on half pixels when the sizes are odd).
    /// Put it on a part that sits in the screen's art area or in a panel; it follows when either changes size.</summary>
    public sealed class Centered : MonoBehaviour
    {
        RectTransform rt, parent;
        Vector2 seenParent = new(-1, -1), seenSelf = new(-1, -1);

        void OnEnable() { rt = (RectTransform)transform; parent = rt.parent as RectTransform; seenParent = seenSelf = new Vector2(-1, -1); }

        void LateUpdate()
        {
            Vector2 p = parent.rect.size, s = rt.rect.size;
            if (p == seenParent && s == seenSelf) return;
            seenParent = p; seenSelf = s;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(Mathf.Floor((p.x - s.x) / 2f), -Mathf.Floor((p.y - s.y) / 2f));
        }
    }
}

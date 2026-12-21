using System.Collections.Generic;
using GD.Features.Map.View;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Proposals
{
    /// <summary>The label owns its space: every word, line and panel a design draws claims the rect it covers, and the map's own words under any of them (the names of stars, "You are here") are taken away,
    /// so no two texts ever print over each other. Panels are opaque (<see cref="Glass"/> is the screen's solid glass), words over the map have a dark rim.</summary>
    public static partial class SysLabelR5
    {
        /// <summary>Hides every word of the map (under <paramref name="clip"/>) that touches anything the design drew (the children of <paramref name="root"/> from <paramref name="first"/> on).</summary>
        static void OwnSpace(RectTransform root, int first, RectTransform clip)
        {
            var owned = new List<Rect>();
            for (var i = first; i < root.childCount; i++)
                foreach (var g in root.GetChild(i).GetComponentsInChildren<Graphic>())
                {
                    if (g is MapLines) continue;   // a route line may cross a name; it is drawn under the words
                    var r = g is TMP_Text t ? TextRect(root, t) : RectOf(root, (RectTransform)g.transform);
                    if (r.width <= 0 || r.width > root.rect.width * .8f) continue;
                    owned.Add(new Rect(r.x - 5, r.y - 4, r.width + 10, r.height + 8));   // a margin: words may not even touch
                }
            foreach (var t in clip.GetComponentsInChildren<TMP_Text>())
            {
                var r = TextRect(root, t);
                if (r.width <= 0) continue;
                foreach (var o in owned) if (o.Overlaps(r)) { t.gameObject.SetActive(false); break; }
            }
        }

        /// <summary>A rect in GUI units from the root's top-left corner (y down).</summary>
        static Rect Units(RectTransform root, Vector3 worldA, Vector3 worldB)
        {
            Vector3 a = root.InverseTransformPoint(worldA), b = root.InverseTransformPoint(worldB);
            var box = root.rect;
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x) - box.xMin, box.yMax - Mathf.Max(a.y, b.y), Mathf.Max(a.x, b.x) - box.xMin, box.yMax - Mathf.Min(a.y, b.y));
        }

        static Rect TextRect(RectTransform root, TMP_Text t)
        {
            t.ForceMeshUpdate();
            var b = t.textBounds;
            return string.IsNullOrEmpty(t.text) ? default : Units(root, t.transform.TransformPoint(b.min), t.transform.TransformPoint(b.max));
        }

        static Rect RectOf(RectTransform root, RectTransform r)
        {
            var c = new Vector3[4];
            r.GetWorldCorners(c);
            return Units(root, c[0], c[2]);
        }
    }
}

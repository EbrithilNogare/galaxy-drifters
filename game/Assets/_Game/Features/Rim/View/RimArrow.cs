using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Rim.View
{
    /// <summary>The two chevrons on a ring round the ship that point to the star while the asteroid storm rages (docs/design/07-ui-controls.md → The rim), drawn in the 3D scene: a world-space canvas that <see cref="RimView"/> puts on the ship every frame,
    /// turned to the camera and scaled to one size on the screen (<see cref="GD.Core.View.ShipLabels"/> gives the size), so the engine moves it with the ship and the camera and it never snaps to pixels. The words of the warning are the HUD's (<see cref="RimWarning"/>).</summary>
    public sealed class RimArrow
    {
        readonly GameObject go;
        readonly Image[] chevrons = new Image[2];

        public bool Shown => go.activeSelf;
        /// <summary>The chevrons' rotation (degrees about the canvas's z, which looks along the camera) for the tests: the chevron points down at 0.</summary>
        public float Angle => chevrons[0].rectTransform.localEulerAngles.z;
        public Vector3 Position => go.transform.position;
        public Canvas Canvas => go.GetComponent<Canvas>();

        public RimArrow(Transform parent)
        {
            go = new GameObject("To the star", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            ((RectTransform)go.transform).sizeDelta = Vector2.one;
            for (int i = 0; i < 2; i++)
            {
                var c = Kit.Icon(go.transform, "Chevron", 0, 0, 1.4f);
                c.rectTransform.pivot = new Vector2(.5f, .5f);
                var colour = (Color)Palette.Bad; colour.a = i == 0 ? 1f : 0.55f; c.color = colour;
                chevrons[i] = c;
            }
            go.SetActive(false);
        }

        /// <param name="at">The place of the ring's middle, in front of the ship on the line from the camera; <paramref name="unit"/> the world cells of one GUI unit there.</param>
        /// <param name="toStar">The way to the star on the screen (x right, y up); <paramref name="ring"/> the ring's radius in GUI units.</param>
        public void Show(Vector3 at, Quaternion facing, float unit, Vector2 toStar, float ring)
        {
            if (toStar.sqrMagnitude < 1e-6f) { Hide(); return; }
            if (!go.activeSelf) go.SetActive(true);
            var dir = toStar.normalized;
            var angle = Mathf.Atan2(dir.x, -dir.y) * Mathf.Rad2Deg;   // the chevron points down: turned this far it points along dir
            for (int i = 0; i < 2; i++)
            {
                chevrons[i].rectTransform.anchoredPosition = dir * (ring + i * 9f);
                chevrons[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
            }
            go.transform.SetPositionAndRotation(at, facing);
            go.transform.localScale = Vector3.one * unit;
        }

        public void Hide() { if (go.activeSelf) go.SetActive(false); }

        public void Destroy() { if (go) { if (Application.isPlaying) Object.Destroy(go); else Object.DestroyImmediate(go); } }
    }
}

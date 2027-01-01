using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Combat.View
{
    /// <summary>Red arrow heads near the edge of the screen that point at whoever hunts you from outside the picture (docs/design/07-ui-controls.md → Fighting). They stand on an oval and stop before the two top corners, where the panels and the keys are.
    /// Faint: it hunts you but cannot reach you; full: it can; large and beating: its heavy shot is on the way. Ships close together share one. Drawn in the 3D scene like the rim's arrow: one world-space canvas that stands in front of the camera. Pooled: a frame is <see cref="Begin"/>, <see cref="Add"/>, <see cref="End"/>.</summary>
    public sealed class ThreatArrows
    {
        /// <summary>The oval's share of half the screen, across and up.</summary>
        public const float Across = 0.88f, Up = 0.76f;
        /// <summary>The top corners kept free, as shares of the whole screen: the status panel and the order at the left, the keys and the map at the right, as large as a phone draws them.</summary>
        public const float CornerWide = 0.29f, CornerHigh = 0.35f;
        /// <summary>Two ships nearer to each other than this many degrees are one arrow.</summary>
        const float Together = 12f;
        const float BeatsPerSecond = 3f;
        /// <summary>How far in front of the camera the canvas stands, cells: before every ship.</summary>
        const float Deep = 12f;

        struct Threat { public Vector2 Way; public bool Reaches, Heavy; }

        readonly GameObject go;
        readonly List<Threat> threats = new List<Threat>();
        readonly List<(RectTransform at, Image head, Image echo)> arrows = new List<(RectTransform, Image, Image)>();

        /// <summary>Arrows on screen in the last frame.</summary>
        public int Shown { get; private set; }

        public ThreatArrows(Transform parent)
        {
            go = new GameObject("Threat arrows", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            ((RectTransform)go.transform).sizeDelta = Vector2.zero;
        }

        public void Begin() => threats.Clear();

        /// <summary>One who hunts the player; <paramref name="way"/> is where it is from the middle of the picture, right and up.</summary>
        public void Add(Vector2 way, bool reaches, bool heavy)
        {
            if (way.sqrMagnitude < 1f) return;
            way.Normalize();
            for (int i = 0; i < threats.Count; i++)
            {
                var t = threats[i];
                if (Vector2.Angle(t.Way, way) > Together) continue;
                threats[i] = new Threat { Way = heavy && !t.Heavy ? way : t.Way, Reaches = t.Reaches || reaches, Heavy = t.Heavy || heavy };
                return;
            }
            threats.Add(new Threat { Way = way, Reaches = reaches, Heavy = heavy });
        }

        /// <summary>Where the arrow for that way stands, from the middle of a screen of that size, up positive.</summary>
        public static Vector2 Place(Vector2 way, float width, float height)
        {
            float a = width * 0.5f * Across, b = height * 0.5f * Up;
            var far = a * b / Mathf.Sqrt(b * b * way.x * way.x + a * a * way.y * way.y);
            if (way.y > 1e-3f && Mathf.Abs(way.x) > 1e-3f)   // where that way enters a top corner
                far = Mathf.Min(far, Mathf.Max(width * (0.5f - CornerWide) / Mathf.Abs(way.x), height * (0.5f - CornerHigh) / way.y));
            return way * far;
        }

        /// <param name="scale">Gives the size of a GUI unit in the world.</param>
        /// <param name="clock">The Sim's seconds: the beat.</param>
        public void End(Camera cam, ShipLabels scale, Color color, float clock)
        {
            Shown = threats.Count;
            var eye = cam.transform;
            var middle = eye.position + eye.forward * Deep;
            var unit = scale.Unit(middle);
            go.transform.SetPositionAndRotation(middle, eye.rotation);
            go.transform.localScale = Vector3.one * unit;
            var high = 2f * Deep * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / unit;
            var beat = 0.5f + 0.5f * Mathf.Cos(clock * BeatsPerSecond * Mathf.PI * 2f);
            for (int i = 0; i < threats.Count; i++)
            {
                if (i == arrows.Count) arrows.Add(Make());
                var t = threats[i];
                var (at, head, echo) = arrows[i];
                if (!at.gameObject.activeSelf) at.gameObject.SetActive(true);
                var place = Place(t.Way, high * cam.aspect, high);
                place.y = Mathf.Max(place.y, (ShipLabels.FloorAt(place.x / (high * cam.aspect) + 0.5f, 0.01f) - 0.5f) * high + Icons.Size);   // on the row of keys, not behind it
                at.anchoredPosition = place;
                at.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(t.Way.y, t.Way.x) * Mathf.Rad2Deg);
                at.localScale = Vector3.one * (t.Heavy ? 1.35f + 0.15f * beat : t.Reaches ? 1f : 0.8f);
                head.color = new Color(color.r, color.g, color.b, t.Heavy || t.Reaches ? 1f : 0.45f);
                echo.color = new Color(color.r, color.g, color.b, t.Heavy ? 0.25f + 0.6f * beat : 0f);
            }
            for (int i = threats.Count; i < arrows.Count; i++) if (arrows[i].at.gameObject.activeSelf) arrows[i].at.gameObject.SetActive(false);
        }

        (RectTransform, Image, Image) Make()
        {
            const float s = Icons.Size;
            var at = Kit.Rect("Threat", go.transform, 0f, 0f, s, s);
            at.anchorMin = at.anchorMax = at.pivot = new Vector2(0.5f, 0.5f);
            return (at, Kit.Icon(at, "Threat", s * 0.5f, s * 0.5f), Kit.Icon(at, "Threat", -s * 0.2f, s * 0.5f, 0.7f));
        }
    }
}

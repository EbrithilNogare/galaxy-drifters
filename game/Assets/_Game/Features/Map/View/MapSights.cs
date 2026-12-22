using System.Collections.Generic;
using GD.Core.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>A place on the system chart whose name shows while the pointer is over its mark (desktop) or after a tap on it (a phone), until a tap elsewhere. The tap flies there like a tap anywhere on the chart.</summary>
    sealed class MapPlaceName : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        MapTap tap;
        Transform label;
        bool over, pinned;

        public void Init(MapTap tap, Transform label) { this.tap = tap; this.label = label; Show(); }

        public bool Named => label.gameObject.activeSelf;

        public void Pin(bool on) { pinned = on; Show(); }

        public void OnPointerEnter(PointerEventData e) { over = true; Show(); }

        public void OnPointerExit(PointerEventData e) { over = false; Show(); }

        public void OnPointerClick(PointerEventData e) { tap.OnPointerClick(e); Pin(true); }

        void Show()
        {
            label.gameObject.SetActive(over || pinned);
            if (label.gameObject.activeSelf) label.SetAsLastSibling();   // over the ships, the rocks and the course
        }
    }

    /// <summary>The System level's marks for places the player has come to know (Core's <see cref="Sight"/>: the Sunlighter base once it is found): a pale stone diamond with one line of light across it; before that, nothing at all.</summary>
    public sealed partial class MapScreen
    {
        readonly List<Sight> sights = new List<Sight>();
        readonly List<MapPlaceName> placeNames = new List<MapPlaceName>();
        int sightsDrawn;
        float nextSights;

        /// <summary>The places of this kind marked on the chart now.</summary>
        public int SightsShown => sightsDrawn;

        /// <summary>Shows the name of a marked place as a tap on it does (pictures, tests); false when it has no mark.</summary>
        public bool ShowPlaceName(string id)
        {
            foreach (var n in placeNames) if (n && n.name == "Sight " + id) { n.Pin(true); return true; }
            return false;
        }

        void HidePlaceNames() { foreach (var n in placeNames) if (n) n.Pin(false); }

        void AskSights()
        {
            sights.Clear();
            var sim = view.Driver.Sim;
            if (sim == null) return;
            foreach (var s in sim.Systems) if (s is ISights known) known.Sights(sim, view.Player, sights);
            nextSights = 1f;
        }

        /// <summary>Once a second: whether a place became known while the chart is open (its mission was done), so the chart is made again.</summary>
        bool SightsChanged(float dt)
        {
            nextSights -= dt;
            if (nextSights > 0f || Zooming) return false;
            AskSights();
            return sights.Count != sightsDrawn;
        }

        void Sights(MapTap tap)
        {
            placeNames.Clear();
            AskSights();
            sightsDrawn = sights.Count;
            var stone = Palette.Hex("#e6e2d4");
            foreach (var s in sights)
            {
                var p = Stage(s.At);
                var d = StationMark;
                Halo(layer, p.x, p.y, d * 2.6f, Palette.A(stone, .35f));
                Diamond(p, d, stone);
                Diamond(p, d * .55f, Palette.Hex("#0a1220"));
                var line = Centered("Light", layer, p.x, p.y, d * 1.7f, big ? 2f : 1.5f).gameObject.AddComponent<Image>();   // one cold white line of light
                line.color = Palette.White; line.raycastTarget = false;
                labels.Add(new Rect(p.x - d * .75f, p.y - d * .75f, d * 1.5f, d * 1.5f));
                var words = s.Name.ToUpperInvariant();
                var wide = UiFont.WidthUnits(words, ts) + 14f * ts;
                var right = p.x + d + wide < W - (big ? tapMin : 40) - 20;   // else it would run under the level keys
                var pill = Kit.Banner(layer, words, p.x + (right ? 1 : -1) * (d + wide / 2f), p.y - (UiFont.Cap + 8) * ts / 2f, stone, ts);
                pill.name = "Name " + s.Id;
                foreach (var g in pill.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
                var size = Mathf.Max(d * 2f, big ? tapMin : 24);
                var hit = Centered("Sight " + s.Id, layer, p.x, p.y, size, size).gameObject.AddComponent<Image>();
                hit.color = new Color32(0, 0, 0, 0); hit.raycastTarget = true;
                var place = hit.gameObject.AddComponent<MapPlaceName>();
                place.Init(tap, pill.transform);
                placeNames.Add(place);
            }
        }

        void Diamond(Vector2 p, float size, Color32 colour)
        {
            var side = size * .9f;
            var img = Centered("Diamond", layer, p.x, p.y, side, side).gameObject.AddComponent<Image>();
            img.color = colour; img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.pivot = new Vector2(.5f, .5f);
            rt.anchoredPosition += new Vector2(side / 2f, -side / 2f);
            rt.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
    }
}

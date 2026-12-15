using System.Collections.Generic;
using System.IO;
using System.Reflection;
using GD.App.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Map.Sim;
using GD.Features.Map.View;
using GD.UI;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>A system's label on the galaxy map, round 5: ten designs of what a press on a star shows, over today's Map screen (galaxy level, the Milky Way) at 1920 × 1080 → out/unity/r5/syslabel/NN-id.png, two also
    /// on a phone (NN-id-phone.png). The game's own screen is posed with Sol picked (its orange ring), its card taken away, and the label drawn in its place from data/starmap.json, zones.json, galaxies.json,
    /// systems.json and resources.json, with the ships the System level counts.</summary>
    public static partial class SysLabelR5
    {
        const string Folder = "syslabel", Pick = "sol";

        [System.Serializable] class StarJ { public string id, galaxy, name, kind, own, zone, only; public string[] ores; public float rich; }
        [System.Serializable] class ZoneJ { public string id, name, color, rule; }
        [System.Serializable] class GalJ { public string id, name; }
        [System.Serializable] class ResJ { public string id, name, color; }
        [System.Serializable] class BodyJ { public string name, station; }
        [System.Serializable] class SysJ { public string id, star; public BodyJ[] bodies; }
        [System.Serializable] class Wrap<T> { public T[] items; }
        static T[] Load<T>(string file) => JsonUtility.FromJson<Wrap<T>>("{\"items\":" + File.ReadAllText(Path.GetFullPath("../data/" + file)) + "}").items;

        /// <summary>What a label may say about the picked system.</summary>
        public sealed class Facts
        {
            public string Name, Star, Kind, Galaxy, Zone, Rule, Owner, Station; public Color32 ZoneColour; public float Rich; public int Ships; public bool Here;
            public List<(string name, Color32 colour)> Ores = new List<(string, Color32)>();
            public string RichText => "×" + Rich.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>One picture: the map screen's rect, the star, its neighbours, the size of words.</summary>
        public sealed class C
        {
            public RectTransform P; public Vector2 S; public float W, H, Ts; public bool Big; public Facts F; public int Tap;
            public List<(string name, Vector2 at)> Near = new List<(string, Vector2)>();
        }

        delegate void Build(C c);

        static readonly (string id, Build build, bool phone)[] Designs =
        {
            ("01-marker-brackets", MarkerBrackets, true), ("02-ring-readout", RingReadout, false), ("03-pinned-ticket", PinnedTicket, false), ("04-side-panel", SidePanel, true),
            ("05-hex-plate", HexPlate, false), ("06-pill-stack", PillStack, false), ("07-gauge-card", GaugeCard, false), ("08-hex-flower", HexFlower, false),
            ("09-bottom-ribbon", BottomRibbon, false), ("10-routes", Routes, false),
        };

        public static void Shots(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, false);
                foreach (var (id, build, phone) in Designs)
                {
                    Take(root, cam, hud, id, build, 1920, 1080, false);
                    if (phone) Take(root, cam, hud, id + "-phone", build, 2436, 1125, true);
                }
                hud.Close();
            });
        }

        static void Take(GameRoot root, Camera cam, HudView hud, string name, Build build, int w, int h, bool big)
        {
            try
            {
                HudShot.Take(root, cam, hud, w, h, big, "r5-sys", v => Show(v, build, big));
                R5.Keep("r5-sys", Folder, name);
            }
            catch (System.Exception e) { Debug.LogError("R5 syslabel " + name + ": " + e); }
        }

        static void Show(HudView hud, Build build, bool big)
        {
            hud.Open(MapView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<MapScreen>();
            screen.Pose(5f, "System");
            var ships = screen.ShipsHere;
            screen.Pose(5f, "Galaxy-" + Pick);
            var rt = (RectTransform)screen.transform;
            var last = rt.GetChild(rt.childCount - 1);
            if (last.name == "Card" && rt.childCount > 1) Object.DestroyImmediate(last.gameObject);   // today's card: the label takes its place
            var any = BindingFlags.NonPublic | BindingFlags.Instance;
            var plan = (MapPlan)typeof(MapScreen).GetField("plan", any).GetValue(screen);
            var where = (Vector2[])typeof(MapScreen).GetField("starWhere", any).GetValue(screen);
            var s = plan.SystemIndex(Pick);
            var c = new C { P = rt, S = where[s] + Vector2.one, W = rt.sizeDelta.x, H = rt.sizeDelta.y, Big = big, Ts = big ? 1.6f : 1f, Tap = big ? 56 : 26, F = Read(ships) };
            c.F.Here = true;
            foreach (var n in plan.Neighbours(s)) if (n >= 0) c.Near.Add((plan.Systems[n].Name, where[n] + Vector2.one));
            var clip = (RectTransform)typeof(MapScreen).GetField("clip", any).GetValue(screen);
            var first = rt.childCount;
            build(c);
            Canvas.ForceUpdateCanvases();
            OwnSpace(rt, first, clip);
            Canvas.ForceUpdateCanvases();
        }

        static Facts Read(int ships)
        {
            StarJ star = null; foreach (var x in Load<StarJ>("starmap.json")) if (x.id == Pick) star = x;
            var f = new Facts { Name = star.name, Rich = star.rich, Ships = ships, Owner = star.own == "people" ? "Earth's people" : star.own, Kind = star.kind == "core" ? "Core system" : star.kind };
            foreach (var z in Load<ZoneJ>("zones.json")) if (z.id == star.zone) { f.Zone = z.name; f.ZoneColour = Palette.Hex(z.color); f.Rule = z.rule.Substring(0, z.rule.IndexOf('.') + 1); }
            foreach (var g in Load<GalJ>("galaxies.json")) if (g.id == star.galaxy) f.Galaxy = g.name;
            var res = Load<ResJ>("resources.json");
            foreach (var o in star.ores) foreach (var r in res) if (r.id == o) f.Ores.Add((r.name, Palette.Hex(r.color)));
            f.Star = "Star unknown"; f.Station = "No station";
            foreach (var sy in Load<SysJ>("systems.json"))
                if (sy.id == Pick)
                {
                    f.Star = char.ToUpperInvariant(sy.star[0]) + sy.star.Substring(1) + " star";
                    foreach (var b in sy.bodies) if (!string.IsNullOrEmpty(b.station)) f.Station = b.name + " Station";
                }
            return f;
        }

        // ---- shared words and parts

        static string OresLine(Facts f) { var t = ""; foreach (var (n, _) in f.Ores) t += (t.Length > 0 ? ", " : "") + n; return t + "  " + f.RichText; }
        static string ShipsLine(Facts f) => f.Ships + (f.Ships == 1 ? " ship" : " ships");
        static string JumpsLine(C c) => c.F.Here ? "You are here" : "1 jump";
        static string LinksLine(C c) { var t = ""; foreach (var (n, _) in c.Near) t += (t.Length > 0 ? ", " : "") + n; return t; }

        static UiText T(C c, Transform p, string s, float x, float y, Color32 col, float k = 1, float align = 0, TextLook look = TextLook.Plain) => LabMenuR5.T(p, s, x, y, col, c.Ts * k, align, look);

        /// <summary>The ores as coloured dots with their names, from x; returns the x after them.</summary>
        static float OreDots(C c, Transform p, float x, float y, float k = 1)
        {
            foreach (var (n, col) in c.F.Ores)
            {
                LabMenuR5.Dot(p, x + 3 * c.Ts, y + 3.5f * c.Ts * k, 6 * c.Ts * k, col);
                LabMenuR5.Dot(p, x + 3 * c.Ts, y + 3.5f * c.Ts * k, 2.4f * c.Ts * k, Palette.White);
                T(c, p, n, x + 9 * c.Ts, y, Palette.Text, k);
                x += 9 * c.Ts + UiFont.WidthUnits(n, c.Ts * k) + 8 * c.Ts;
            }
            T(c, p, c.F.RichText, x, y, Palette.Gold, k);
            return x + UiFont.WidthUnits(c.F.RichText, c.Ts * k);
        }

        static UiButton Key(C c, Transform p, float x, float y, float w, string label) => Kit.Button(p, x, y, (int)w, c.Tap, label, null, c.Ts);
    }
}

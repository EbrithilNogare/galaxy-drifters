using System.Collections.Generic;
using System.IO;
using GD.App.View;
using GD.Features.Achievements.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Proposals
{
    /// <summary>Achievements, round 4: twenty designs of the screen at 1920 × 1080 → out/unity/r4/achievements/NN-id.png. 01-10 keep today's design system (docs/design-system.md), 11-20 set new rules.
    /// Each builds its own inside of the real Achievements screen (the frame, title and Close are the game's) from data/achievements.json and one fixed state of play (<see cref="Counts"/>).</summary>
    public static partial class AchR4
    {
        const string Topic = "achievements";
        public static string Only;   // "3d": the 3D designs only (a quicker check)
        static Camera game;

        [System.Serializable] public class A { public string id, kind, name, text, counter; public int goal; public string[] pic; [System.NonSerialized] public int count; public bool Got => count >= goal; public float Share => Mathf.Clamp01(count / (float)goal); }
        [System.Serializable] public class K { public string id, name, color; }
        [System.Serializable] class Res { public string id, color; }
        [System.Serializable] class Wrap<T> { public T[] items; }

        /// <summary>The state of play every picture shows: five earned, the rest on their way.</summary>
        static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["rocks"] = 340, ["minerals"] = 6, ["deaths"] = 2, ["kills"] = 37, ["bosses"] = 0, ["ships"] = 3, ["m4"] = 0, ["earned"] = 640000, ["jumps"] = 1, ["galaxies"] = 1,
            ["contracts"] = 12, ["learned"] = 3, ["paints"] = 2, ["chapters"] = 1,
        };

        public static A[] All;
        public static K[] Kinds;
        static Dictionary<string, Color32> minerals;

        static T[] Load<T>(string file) => JsonUtility.FromJson<Wrap<T>>("{\"items\":" + File.ReadAllText(Path.GetFullPath("../data/" + file)) + "}").items;

        static void Data()
        {
            All = Load<A>("achievements.json");
            foreach (var a in All) a.count = Counts.TryGetValue(a.counter, out var n) ? n : 0;
            Kinds = Load<K>("achkinds.json");
            minerals = new Dictionary<string, Color32>();
            foreach (var r in Load<Res>("resources.json")) minerals[r.id] = Palette.Hex(r.color);
        }

        public static void Shots(GameRoot root, Camera cam)
        {
            Data();
            game = cam;
            var hud = Object.FindAnyObjectByType<HudView>();
            HudShot.Crisp(() =>
            {
                Take(root, cam, hud, "01-next-up", NextUp);
                Take(root, cam, hud, "02-kind-columns", KindColumns);
                Take(root, cam, hud, "03-hex-medals", HexMedals);
                Take(root, cam, hud, "04-list-detail", ListDetail);
                Take(root, cam, hud, "05-tabs-cards", TabsCards);
                Take(root, cam, hud, "06-tier-rails", TierRails);
                Take(root, cam, hud, "07-kind-dials", KindDials);
                Take(root, cam, hud, "08-stat-rows", StatRows);
                Take(root, cam, hud, "09-hive-clusters", HiveClusters);
                Take(root, cam, hud, "10-timeline", Timeline);
                Take(root, Shelf3D(out var c1), hud, "11-medal-shelf", ShelfLabels, true); Clear3D(c1);
                Take(root, cam, hud, "12-constellations", Constellations, true);
                Take(root, cam, hud, "13-logbook", Logbook, true);
                Take(root, Plates3D(out var c2), hud, "14-hull-plates", PlateLabels, true); Clear3D(c2);
                Take(root, cam, hud, "15-patches", Patches, true);
                Take(root, Trophies3D(out var c3), hud, "16-trophy-room", TrophyLabels, true); Clear3D(c3);
                Take(root, Case3D(out var c4), hud, "17-specimen-case", CaseLabels, true); Clear3D(c4);
                Take(root, cam, hud, "18-orbits", Orbits, true);
                Take(root, Hull3D(out var c5), hud, "19-hull-art", HullLabels, true); Clear3D(c5);
                Take(root, cam, hud, "20-metro", Metro, true);
                hud.Close();
            });
        }

        delegate void Build(RectTransform content, float w, float h);

        static void Take(GameRoot root, Camera cam, HudView hud, string name, Build build, bool open = false)
        {
            if (Only == "3d" && cam == game) return;
            try { TakeOne(root, cam, hud, name, build, open); } catch (System.Exception e) { Debug.LogError("R4 achievements " + name + ": " + e); }
        }

        static void TakeOne(GameRoot root, Camera cam, HudView hud, string name, Build build, bool open)
        {
            var hidden = new List<Canvas>();
            HudShot.Take(root, cam, hud, 1920, 1080, false, "r4-ach", h =>
            {
                h.Open("Achievements");
                var screen = h.FrameRoot.GetComponentInChildren<AchievementsScreen>();
                var content = (RectTransform)screen.transform;
                Object.DestroyImmediate(screen);
                for (var i = content.childCount - 1; i >= 0; i--) Object.DestroyImmediate(content.GetChild(i).gameObject);
                if (open) foreach (var other in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) if (other.isRootCanvas && other.sortingOrder < h.FrameRoot.Canvas.sortingOrder && other.enabled) { other.enabled = false; hidden.Add(other); }   // the HUD under the screen
                if (open) Open(content);
                build(content, content.sizeDelta.x, content.sizeDelta.y);
                Canvas.ForceUpdateCanvases();
            });
            R4.Keep("r4-ach", Topic, name);
            foreach (var c in hidden) if (c) c.enabled = true;
        }

        /// <summary>The new-rules designs draw their own ground: the frame's glass panel and the dimming go, its title and Close stay.</summary>
        static void Open(RectTransform content)
        {
            var card = content.parent.GetComponent<Image>();
            if (card) card.color = new Color(1f, 1f, 1f, 0f);
            foreach (Transform t in card.transform.parent) if (t.name == "Dim" && t.GetComponent<Image>() is { } dim) dim.color = new Color(0f, 0f, 0f, 0f);
            foreach (Transform t in card.transform.parent) if (t.name == "Brackets") t.gameObject.SetActive(false);
        }

        // ---- the parts every design shares

        public static Color32 KindColour(string kind) { foreach (var k in Kinds) if (k.id == kind) return Palette.Hex(k.color); return Palette.Holo; }
        public static string KindName(string kind) { foreach (var k in Kinds) if (k.id == kind) return k.name; return kind; }
        public static List<A> Of(string kind) { var l = new List<A>(); foreach (var a in All) if (a.kind == kind) l.Add(a); return l; }

        /// <summary>The not-earned three closest to done.</summary>
        public static List<A> Near()
        {
            var l = new List<A>(); foreach (var a in All) if (!a.Got) l.Add(a);
            l.Sort((u, v) => v.Share.CompareTo(u.Share));
            return l.GetRange(0, Mathf.Min(3, l.Count));
        }

        public static string Icon(A a) => a.id switch
        {
            "rock1" or "rock1k" or "rock20k" or "ores" => "Ore", "death1" or "death10" => "Regen", "kill1" or "kill1k" => "Laser", "boss1" => "Star", "ship3" or "ship11" => "Fit",
            "m4" => "Power", "coins1m" => "Lode", "jump1" => "Engine", "galaxy4" => "Map", "contract" => "Missions", "learn5" or "learnAll" => "Lab", "paints" => "Graphics", _ => "Achievements",
        };

        /// <summary>The colour of an achievement's picture: the mineral's for the ore ones, else its kind's.</summary>
        public static Color32 Tint(A a) => a.pic != null && a.pic.Length > 1 && a.pic[0] == "resource" && minerals.TryGetValue(a.pic[1], out var c) && Icon(a) == "Ore" ? c : KindColour(a.kind);

        public static string Progress(A a) => a.Got ? "Done" : Num(a.count) + "/" + Num(a.goal);
        public static string Num(int n) => n.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", " ");

        public static Image Img(Transform parent, Sprite s, float x, float y, float w, float h, Color32 c, Image.Type type = Image.Type.Simple)
        {
            var img = Kit.Rect("Img", parent, x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = s; img.color = c; img.type = type; img.raycastTarget = false;
            return img;
        }

        public static Image Ico(Transform parent, string id, float cx, float cy, float k, Color32 c) { var i = Kit.Icon(parent, id, cx, cy, k); i.color = c; return i; }

        /// <summary>A bar in a colour: a dark track with a thin edge, the fill with a soft light (the design system's bar, any colour).</summary>
        public static void Bar(Transform parent, float x, float y, float w, float h, float share, Color32 c)
        {
            Kit.Card(parent, x, y, w, h, 2, new FrameStyle(Palette.A(c, .45f), Palette.A(Palette.Glass, .9f)));
            if (share <= 0f) return;
            var fw = Mathf.Max(h, Mathf.Round(w * share));
            Kit.Glow(parent, x, y, fw, h, 2, Palette.A(c, .35f), 3);
            Kit.Card(parent, x, y, fw, h, 2, new FrameStyle(c, Palette.A(c, .85f)));
        }

        /// <summary>A hexagon standing on a point, h high, centred: the glass, the progress as light along its edge from the top point, the picture; gold when earned.</summary>
        public static void Medal(Transform parent, A a, float cx, float cy, float h, bool name = false, bool lit = false)
        {
            var hi = Mathf.RoundToInt(h); var w = Frames.HexWidth(hi);
            var c = Tint(a);
            if (a.Got)
            {
                Img(parent, Frames.HexGlow(hi, 6, Palette.A(Palette.Gold, .5f)), cx - w / 2f - 6, cy - h / 2f - 6, w + 12, h + 12, Color.white);
                Img(parent, Frames.Hex(hi, new FrameStyle(Palette.Gold, Palette.Hex("#3a2a08f0"), Palette.GoldText)), cx - w / 2f, cy - h / 2f, w, h, Color.white);
                Ico(parent, Icon(a), cx, cy, h / 40f, Palette.GoldText);
            }
            else
            {
                Img(parent, Frames.Hex(hi, new FrameStyle(Palette.A(lit ? Palette.Chosen : Palette.Holo, lit ? 1f : .3f), Palette.Hex("#06161ee8"))), cx - w / 2f, cy - h / 2f, w, h, Color.white);
                var ring = Img(parent, Frames.HexRing(hi, 1.5f), cx - w / 2f, cy - h / 2f, w, h, c, Image.Type.Filled);
                ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = true; ring.fillAmount = Mathf.Max(.02f, a.Share);
                Ico(parent, Icon(a), cx, cy, h / 40f, Palette.A(c, a.Share > 0 ? .9f : .35f));
            }
            if (name) Kit.Text(parent, a.name, cx, cy + h / 2f + 6, a.Got ? Palette.GoldText : Palette.Normal, 1, .5f);
        }
    }
}

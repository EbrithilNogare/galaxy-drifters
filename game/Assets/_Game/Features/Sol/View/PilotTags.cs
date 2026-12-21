using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Sol.View
{
    /// <summary>The name tags over the friendly pilots (decisions 2026-12-14: the systems feel like an online game full of players; the playtest-5 note: smaller names, the rank as the player's star badge, then HP and shield, no flicker):
    /// the rank of the pilot's level as a small copy of the star of the player's badge (the UI kit's <see cref="RankStar"/>, the part the HUD's badge uses, from <see cref="HudSlots.Rank"/>; the level's number as "L12" when no feature gives ranks), the call sign
    /// in the green of an ally (Palette.Ally) beside it, and under them two thin bars, HP and shield, when a feature gives the pilot any (<see cref="HudSlots.Vitals"/>; friendly pilots are never fought: with a vitals slot but no numbers for the pilot, both bars show full).
    /// Drawn just above each friendly ship the camera sees, on its own canvas under the HUD's, so removing Sol takes them away. Placed at the exact projection of the point above the ship, after the camera and the bodies have moved this frame (Sol's View runs after both),
    /// never snapped to whole pixels: the text is a distance field and stays sharp, while a snap made the tag jump a pixel against its ship as the camera moved smoothly.</summary>
    public sealed class PilotTags
    {
        /// <summary>Cells above the ship's edge (up the screen) the tag's foot sits.</summary>
        public const float Lift = 1.2f;
        const float Side = 11f, StarHeight = 18f, StepIcon = 3f;   // the star badge's square, the badge height its star is scaled from (the HUD's is 58), a step star's least size in units (one step must read on a desktop)
        const float Size = .7f;        // the call sign's size: 18 % under the .85 it had; 6.9 real pixels of capitals on a desktop at the GUI factor .7, 9.8 on a phone (the HUD rows are .8)
        const float Gap = 2f, BarH = 2f, BarGap = 1f, BarMax = 36f, Foot = 2f;   // units: badge to name, bar height, between the two bars, the widest bar, the tag's foot above its anchor
        static readonly Color32 Track = new Color32(255, 255, 255, 36);   // the empty part of a bar: pale over space (as the fight HUD's)

        sealed class Bar
        {
            public Image Track, Fill;
            public float Share = -1f, Width;
        }

        sealed class Tag
        {
            public RectTransform Root;
            public RectTransform Badge;
            public RankStar Star;
            public UiText Level, Name;
            public Bar Hp, Shield;
            public string Shown, ShownName;
            /// <summary>The level the words were made for (-1: none yet): they are made again only when the level or the name changes.</summary>
            public int ShownLevel = -1;
            public bool Ranked, Laid, SlotSeen;
            /// <summary>Which bars show (bit 0 HP, bit 1 shield; -1: not laid out yet): the layout is made again when it changes, not every frame.</summary>
            public int Bars = -1;
            /// <summary>How far the ship reaches from its middle (cells, its widest side), so the tag clears it however it turns.</summary>
            public float Radius;
            public Transform Model;
            /// <summary>Where the tag's anchor is, in units from the corner of the whole screen (the tests read it).</summary>
            public Vector2 At;
        }

        readonly ViewContext view;
        readonly UiRoot root;
        readonly Dictionary<int, Tag> tags = new Dictionary<int, Tag>();
        readonly List<int> gone = new List<int>();

        PilotTags(ViewContext view, UiRoot root) { this.view = view; this.root = root; }

        /// <summary>How many tags show now (the tests read it).</summary>
        public int Shown { get { var n = 0; foreach (var t in tags.Values) if (t.Root.gameObject.activeSelf) n++; return n; } }

        /// <summary>What the tag over that entity hangs on, or null (the tests read it: the whole screen, not the safe area).</summary>
        public Transform ParentOf(int id) => tags.TryGetValue(id, out var t) ? t.Root.parent : null;

        /// <summary>The words of the tag over that entity ("G2 NAME": the rank's letter and step, the call sign), or null (the tests read it).</summary>
        public string TextOf(int id) => tags.TryGetValue(id, out var t) && t.Root.gameObject.activeSelf ? t.Shown : null;

        /// <summary>Where the tag's anchor (the middle of its foot) is, in units from the top-left corner of the whole screen, y down; null with no tag (the tests read it).</summary>
        public Vector2? AnchorOf(int id) => tags.TryGetValue(id, out var t) && t.Root.gameObject.activeSelf ? t.At : (Vector2?)null;

        /// <summary>The star badge of that tag (null when it shows "L12" instead, or there is no tag) and its bars: the share of each, -1 when it does not show (the tests read them).</summary>
        public RankStar BadgeOf(int id) => tags.TryGetValue(id, out var t) && t.Ranked ? t.Star : null;
        public (float hp, float shield) BarsOf(int id)
        {
            if (!tags.TryGetValue(id, out var t)) return (-1f, -1f);
            return ((t.Bars & 1) != 0 ? t.Hp.Share : -1f, (t.Bars & 2) != 0 ? t.Shield.Share : -1f);
        }

        /// <summary>The whole screen in units and the real pixels in a unit (the tests turn units into pixels).</summary>
        public Vector2 Units => new Vector2(root.FullWidth, root.FullHeight);
        public float Scale => root.Scale;

        public static PilotTags Create(ViewContext view)
        {
            return new PilotTags(view, UiRoot.Create("Pilot tags", 5));
        }

        /// <summary>Draws the canvas through a camera at this size (the editor's pictures).</summary>
        public void DrawThrough(Camera camera, int width, int height, bool big)
        {
            root.DrawThrough(camera);
            root.Apply(width, height, big);
        }

        /// <summary>One frame: a tag over every friendly pilot that has a drawn body and is on the screen.</summary>
        public void Draw(Simulation sim, Camera camera = null)
        {
            camera = camera ? camera : view.Camera.Camera;
            var world = sim.World;
            foreach (var pair in tags)
                if (!world.Alive(pair.Key) || !world.Npcs.Has(pair.Key) || !world.Npcs.Get(pair.Key).Friendly || !view.Bodies.Of(pair.Key)) gone.Add(pair.Key);
            foreach (var id in gone) { var go = tags[id].Root.gameObject; if (Application.isPlaying) Object.Destroy(go); else Object.DestroyImmediate(go); tags.Remove(id); }
            gone.Clear();
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Npcs.Has(id) || !world.Npcs.Get(id).Friendly) continue;
                var model = view.Bodies.Of(id);
                if (!model) continue;
                if (!tags.TryGetValue(id, out var tag)) tags[id] = tag = Make();
                if (tag.Model != model) { tag.Model = model; var e = ModelParts.BoundsOf(model.gameObject).extents; tag.Radius = Mathf.Max(e.x, e.z); }
                Place(tag, model.position + new Vector3(0f, 0f, tag.Radius + Lift), world.Npcs.Get(id), id, sim, camera);
            }
        }

        Tag Make()
        {
            var rt = Kit.Rect("Tag", root.Full, 0, 0, 1, 1);   // on the whole screen, not the safe area: it follows a ship
            var badge = Kit.Rect("Rank", rt, 0, 0, Side, Side);
            var tag = new Tag
            {
                Root = rt,
                Badge = badge,
                Star = RankStar.Build(badge, Side / 2f, Side / 2f, StarHeight, StepIcon, .09f),
                Level = Kit.Text(rt, "", 0, 0, Palette.Dim, Size, 0f, TextLook.Rim),
                Name = Kit.Text(rt, "", 0, 0, Palette.Ally, Size, 0f, TextLook.Rim),
                Hp = MakeBar(rt, Palette.Of(BarKind.Hp)),
                Shield = MakeBar(rt, Palette.Of(BarKind.Shield)),
            };
            return tag;
        }

        static Bar MakeBar(RectTransform parent, Color32 colour)
        {
            var bar = new Bar();
            bar.Track = Kit.Rect("Track", parent, 0, 0, 1, BarH).gameObject.AddComponent<Image>();
            bar.Track.color = Track; bar.Track.raycastTarget = false;
            bar.Fill = Kit.Rect("Fill", bar.Track.transform, 0, 0, 1, BarH).gameObject.AddComponent<Image>();
            bar.Fill.color = colour; bar.Fill.raycastTarget = false;
            return bar;
        }

        void Place(Tag tag, Vector3 at, in Npc npc, int id, Simulation sim, Camera camera)
        {
            var c = camera.WorldToViewportPoint(at);
            var on = c.z > 0f && c.x > -.05f && c.x < 1.05f && c.y > -.05f && c.y < 1.1f;
            if (tag.Root.gameObject.activeSelf != on) tag.Root.gameObject.SetActive(on);
            if (!on) return;
            var hasRank = view.Hud.Rank != null;
            var mask = 0;
            VitalsMark vitals = default;
            var slot = view.Hud.Vitals?.Invoke(sim, id);
            if (slot.HasValue) { vitals = slot.Value; mask = (vitals.HpMax > 0f ? 1 : 0) | (vitals.ShieldMax > 0f ? 2 : 0); }   // no shield: no shield bar
            else if (view.Hud.Vitals != null) { vitals = new VitalsMark(1f, 1f, 1f, 1f); mask = 3; }   // a friendly pilot (no fight numbers) while fighting is in the game: both bars, always full, look only (decisions → GUI, 2026-12-19)
            if (npc.Level != tag.ShownLevel || !ReferenceEquals(npc.Name, tag.ShownName) || hasRank != tag.SlotSeen || !tag.Laid)   // a new pilot (traffic's next trip) or level: the words are made again, never every frame
            {
                tag.ShownLevel = npc.Level; tag.ShownName = npc.Name; tag.SlotSeen = hasRank;
                tag.Name.Text = npc.Name ?? "";
                var rank = view.Hud.Rank?.Invoke(npc.Level);
                tag.Ranked = rank.HasValue;
                if (rank.HasValue) { var r = rank.Value; tag.Star.Set(r.Color, r.Size, r.Step, r.Steps); tag.Shown = r.Letter + r.Step + " " + (npc.Name ?? ""); }
                else { tag.Level.Text = "L" + npc.Level; tag.Shown = tag.Level.Text + " " + (npc.Name ?? ""); }
                tag.Badge.gameObject.SetActive(tag.Ranked);
                tag.Level.gameObject.SetActive(!tag.Ranked);
                tag.Bars = -1;
            }
            if (mask != tag.Bars) Arrange(tag, mask);
            if ((mask & 1) != 0) Fill(tag.Hp, vitals.Hp, vitals.HpMax);
            if ((mask & 2) != 0) Fill(tag.Shield, vitals.Shield, vitals.ShieldMax);
            tag.At = new Vector2(c.x * root.FullWidth, -(1f - c.y) * root.FullHeight);   // unrounded: the text is a distance field, and a whole-pixel snap jumped a pixel against the ship every frame the camera moved
            tag.Root.anchoredPosition = tag.At;
        }

        /// <summary>The parts in their places for this look of the tag (the rank or level, the name, the bars that show): from the foot up, the bars, then the badge and the name. Only when it changes.</summary>
        void Arrange(Tag tag, int mask)
        {
            tag.Bars = mask; tag.Laid = true;
            var lead = tag.Ranked ? Side : tag.Level.Width;
            var rowW = lead + Gap + tag.Name.Width;
            var rowH = tag.Ranked ? Side : UiFont.Cap * Size;
            var bars = ((mask & 1) != 0 ? BarH : 0f) + ((mask & 2) != 0 ? BarH : 0f) + (mask == 3 ? BarGap : 0f);
            var rowTop = -(Foot + bars + (bars > 0f ? BarGap : 0f) + rowH);
            var left = -rowW / 2f;
            if (tag.Ranked) tag.Badge.anchoredPosition = new Vector2(left, -rowTop);
            else tag.Level.MoveTo(left, rowTop + (rowH - UiFont.Cap * Size) / 2f);
            tag.Name.MoveTo(left + lead + Gap, rowTop + (rowH - UiFont.Cap * Size) / 2f);
            var width = Mathf.Min(rowW, BarMax);
            var y = Foot + bars;
            tag.Hp.Width = tag.Shield.Width = width;
            PlaceBar(tag.Hp, (mask & 1) != 0, -width / 2f, y); if ((mask & 1) != 0) y -= BarH + BarGap;
            PlaceBar(tag.Shield, (mask & 2) != 0, -width / 2f, y);
        }

        /// <summary>y: how far above the tag's anchor the bar's top is.</summary>
        static void PlaceBar(Bar bar, bool on, float x, float y)
        {
            bar.Track.gameObject.SetActive(on);
            bar.Share = -1f;   // the fill is measured again
            if (!on) return;
            bar.Track.rectTransform.anchoredPosition = new Vector2(x, y);
            bar.Track.rectTransform.sizeDelta = new Vector2(bar.Width, BarH);
        }

        /// <summary>The fill's width follows the share; only when the share changes (a hundredth).</summary>
        static void Fill(Bar bar, float value, float max)
        {
            var share = Mathf.Clamp01(value / max);
            if (Mathf.Abs(share - bar.Share) < .01f && !(share == 0f && bar.Share != 0f)) return;
            bar.Share = share;
            bar.Fill.rectTransform.sizeDelta = new Vector2(bar.Width * share, BarH);
        }
    }
}

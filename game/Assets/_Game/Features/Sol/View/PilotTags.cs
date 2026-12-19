using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Sol.View
{
    /// <summary>The name tags over the friendly pilots (decisions 2026-12-14: the systems feel like an online game full of players): the pilot's call sign in the green of an ally (Palette.Ally)
    /// and, before it, the rank of its level as the player's badge reads it (the star class's letter and the step, in the class's colour, from <see cref="HudSlots.Rank"/>; the level's number when no feature
    /// gives ranks). Drawn just above each friendly ship the camera sees, on its own canvas under the HUD's, so removing Sol takes them away.</summary>
    public sealed class PilotTags
    {
        const float Lift = 1.2f;   // cells above the ship's edge (up the screen) the tag's foot sits
        const float Size = .85f;

        sealed class Tag
        {
            public RectTransform Root;
            public UiText Rank, Name;
            public string Shown, ShownName;
            /// <summary>The level the words were made for (-1: none yet): they are made again only when the level or the name changes.</summary>
            public int ShownLevel = -1;
            /// <summary>How far the ship reaches from its middle (cells, its widest side), so the tag clears it however it turns.</summary>
            public float Radius;
            public Transform Model;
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

        /// <summary>The words of the tag over that entity, or null (the tests read it).</summary>
        public string TextOf(int id) => tags.TryGetValue(id, out var t) && t.Root.gameObject.activeSelf ? t.Shown : null;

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
                Place(tag, model.position + new Vector3(0f, 0f, tag.Radius), world.Npcs.Get(id), camera);
            }
        }

        Tag Make()
        {
            var rt = Kit.Rect("Tag", root.Full, 0, 0, 1, 1);   // on the whole screen, not the safe area: it follows a ship
            return new Tag
            {
                Root = rt,
                Rank = Kit.Text(rt, "", 0, 0, Palette.White, Size, 0f, TextLook.Rim),
                Name = Kit.Text(rt, "", 0, 0, Palette.Ally, Size, 0f, TextLook.Rim),
            };
        }

        void Place(Tag tag, Vector3 at, in Npc npc, Camera camera)
        {
            var c = camera.WorldToViewportPoint(at + new Vector3(0f, 0f, Lift));
            var on = c.z > 0f && c.x > -.05f && c.x < 1.05f && c.y > -.05f && c.y < 1.1f;
            if (tag.Root.gameObject.activeSelf != on) tag.Root.gameObject.SetActive(on);
            if (!on) return;
            if (npc.Level != tag.ShownLevel || !ReferenceEquals(npc.Name, tag.ShownName))   // a new pilot (traffic's next trip): the words are made again, never every frame
            {
                tag.ShownLevel = npc.Level; tag.ShownName = npc.Name;
                var rank = Rank(npc.Level, out var rankColour);
                tag.Shown = rank + " " + (npc.Name ?? "");
                tag.Rank.Text = rank; tag.Rank.Color = rankColour;
                tag.Name.Text = npc.Name ?? "";
                var gap = 4f;
                var width = tag.Rank.Width + gap + tag.Name.Width;
                tag.Rank.MoveTo(-width / 2f, 0f);
                tag.Name.MoveTo(-width / 2f + tag.Rank.Width + gap, 0f);
            }
            tag.Root.anchoredPosition = new Vector2(Pixel.Round(c.x * root.FullWidth), -Pixel.Round((1f - c.y) * root.FullHeight + UiFont.Cap * Size + 2f));
        }

        /// <summary>"G2": the star class's letter and the step in it, in the class's colour; "L12" when no feature gives ranks.</summary>
        string Rank(int level, out Color32 colour)
        {
            var mark = view.Hud.Rank?.Invoke(level);
            if (mark == null) { colour = Palette.Dim; return "L" + level; }
            colour = mark.Value.Color;
            return mark.Value.Letter + mark.Value.Step;
        }
    }
}

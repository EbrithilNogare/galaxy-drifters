using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GD.Features.Achievements.View
{
    /// <summary>What one place of the wall shows: an achievement's icon, name and colour, how far along it is (0..1), whether it is earned, and whether its whole kind is (a gold clip).</summary>
    readonly struct TagFace : IEquatable<TagFace>
    {
        public readonly string Icon, Name;
        public readonly Color32 Colour;
        public readonly float Share;
        public readonly bool Earned, Gold;

        public TagFace(string icon, string name, Color32 colour, float share, bool earned, bool gold) { Icon = icon; Name = name; Colour = colour; Share = share; Earned = earned; Gold = gold; }

        public bool Equals(TagFace o) => Icon == o.Icon && Name == o.Name && Share.Equals(o.Share) && Earned == o.Earned && Gold == o.Gold && Colour.r == o.Colour.r && Colour.g == o.Colour.g && Colour.b == o.Colour.b;
    }

    /// <summary>The 3D picture of the Achievements screen (card #492, the user's pick "Shift tags"): the wall where workers hang their tags, put together from the single pieces of place_tags.glb (art/specs/place_tags.md): a
    /// board as wide and high as the picture asks for, three rails, a hook and an empty place for every achievement, and a tag on the hook of every one earned. The words and icons are world-space canvases on the tags and
    /// in the empty places, which fill from below as the achievement comes closer. The canvases are in
    /// TagWall.Faces.cs, what moves in TagWall.Motion.cs. It says which place a press hits (<see cref="Hit"/>).</summary>
    sealed partial class TagWall : IDisposable
    {
        public const string Models = "TagModels", Model = "place_tags";
        const int Rows = 3;
        /// <summary>The camera's tilt from the floor and field of view (degrees); from this shape of the room on (width / height) the tags are the wide ones.</summary>
        const float Tilt = 7f, Fov = 30f, WideFrom = 2.55f;
        /// <summary>Metres of the model: one cell (design/gdd-data.js art.scale.cell), the board's face and where the tags hang (y), its foot over the floor, the room round the places, the beam's height, a single piece's size.</summary>
        const float CellMetres = 7.27f, BoardFace = 21.6f, HangAt = 17.6f, Foot = 12f, EdgeAcross = 4f, EdgeUp = 3.5f, BeamHigh = 4.6f, Piece = 10f, Drop = 2f;
        /// <summary>How far apart the lamps before the board are (metres), and how much stronger than a hall's.</summary>
        const float LampApart = 46f, LampGain = 2.2f;

        static ModelSet List => Resources.Load<ModelSet>(Models);

        readonly ShipPicture picture;
        readonly Transform room;
        readonly Dictionary<string, Transform> nodes = new Dictionary<string, Transform>();
        readonly Lamps lamps;
        readonly float unitsWide;
        readonly int count, across;
        readonly float cellW, cellH, tagW, tagH, wide, high;   // metres: a place with its room, a tag, the board
        readonly float stretch;   // how much wider a tag is than the model's
        readonly string shape;
        readonly Transform[] pivots;
        readonly GameObject[] tags, canvases;
        readonly TagFace[] faces;
        readonly bool[] made;
        int dirty = 2;

        public RenderTexture Texture => picture.Texture;
        public bool Wide => shape == "wide";

        /// <summary>Null when the model list is missing from the build (TagsSetup not run) or no picture layer is free. <paramref name="foot"/>: the share of the picture's height the GUI keeps at the bottom;
        /// <paramref name="unitsWide"/>: how many of the GUI's units the picture is wide; <paramref name="names"/>: what is written on the places, in their order (as many as there are).</summary>
        public static TagWall Make(ViewContext view, int pixelsW, int pixelsH, float foot, float unitsWide, string[] names)
        {
            var set = List;
            var model = set ? set.Find(Model) : null;
            if (!model) { Debug.LogError($"Achievements: Resources/{Models}.asset has no {Model}: run TagsSetup (Features/Achievements/Editor)"); return null; }
            var picture = ShipPicture.OfModel(view, model, set.parts, "Tags picture", pixelsW, pixelsH);
            return picture == null ? null : new TagWall(view, picture, foot, unitsWide, names);
        }

        TagWall(ViewContext view, ShipPicture picture, float foot, float unitsWide, string[] names)
        {
            this.picture = picture; this.unitsWide = unitsWide; count = names.Length;
            room = picture.Copy.transform;
            room.rotation = ShipPicture.RoomTurn;
            foreach (var t in room.GetComponentsInChildren<Transform>(true)) nodes[t.name] = t;
            pivots = new Transform[count]; tags = new GameObject[count]; canvases = new GameObject[count]; faces = new TagFace[count]; made = new bool[count];
            kicked = new float[count]; push = new float[count]; falling = new float[count];
            for (var i = 0; i < count; i++) falling[i] = kicked[i] = -1f;

            across = Mathf.CeilToInt(count / (float)Rows);
            var asks = picture.Aspect / Mathf.Max(.2f, 1f - foot);   // the shape of the room the board has
            shape = asks >= WideFrom ? "wide" : "tall";
            var size = nodes["tag_" + shape].GetComponentInChildren<Renderer>(true).bounds.size / Metre;
            tagW = size.x; tagH = size.y;
            cellW = tagW + (Wide ? 2f : 2.2f); cellH = tagH + Drop + (Wide ? 3.6f : 4.6f);
            float w = across * cellW + 2f * EdgeAcross, h = Rows * cellH + 2f * EdgeUp + BeamHigh;
            if (w / h < asks) cellW = Mathf.Min(cellW * 1.35f, (asks * h - 2f * EdgeAcross) / across);   // the places spread until the board has the picture's shape
            else cellH = Mathf.Min(cellH * 1.2f, (w / asks - 2f * EdgeUp - BeamHigh) / Rows);
            stretch = 1f + (cellW - tagW - (Wide ? 2f : 2.2f)) / tagW;   // and the tags take the room, so their names are larger
            tagW *= stretch;
            wide = across * cellW + 2f * EdgeAcross; high = Rows * cellH + 2f * EdgeUp;
            Build();
            Aim(foot);
            lamps = Lamps.Of(view.Data, room, room.lossyScale.x, picture.Layer);
            lamps.Gain("hall", LampGain);
            var middle = At(Column(across / 2, 1), HangAt, Hook(1) - Drop);
            face = new Vector2(Units(middle, Vector3.right, true) * tagW, Units(middle, Vector3.up, false) * tagH);
            foreach (var name in names) nameSize = Mathf.Min(nameSize, (face.x - 3f) / Mathf.Max(1f, Widest(Lines(name))));
        }

        /// <summary>A place of the room, given in the model's metres (x to the right, y away from the camera, z up).</summary>
        Vector3 At(float x, float y, float z) => room.TransformPoint(Local(x, y, z));

        static Vector3 Local(float x, float y, float z) => new Vector3(-x, z, -y) / CellMetres;

        float Metre => room.lossyScale.x / CellMetres;

        int RowOf(int i) => i / across;

        /// <summary>The middle of a column; a row that is not full stands in the middle of the board.</summary>
        float Column(int column, int row)
        {
            var filled = Mathf.Min(across, count - row * across);
            return (column - (filled - 1) / 2f) * cellW;
        }

        float Hook(int row) => Foot + high - EdgeUp - 3f - row * cellH;

        // ---- the board

        void Build()
        {
            Copy("board_panel", room, 0f, BoardFace + 1f, Foot, wide / Piece, high / Piece);
            Copy("board_beam", room, 0f, BoardFace - .4f, Foot + high, wide / Piece);
            for (var r = 0; r < Rows; r++) Copy("board_rail", room, 0f, BoardFace - .8f, Hook(r) + 1.4f, (wide - 4f) / Piece);
            for (var i = 0; i < count; i++)
            {
                float x = Column(i % across, RowOf(i)), z = Hook(RowOf(i));
                Copy("tag_hook", room, x, HangAt, z);
                Copy("slot_" + shape, room, x, HangAt, z, stretch);
                pivots[i] = new GameObject("Pivot " + i).transform;
                pivots[i].SetParent(room, false);
                pivots[i].localPosition = Local(x, HangAt, z);
            }
            for (var n = 0; n < 2; n++) if (nodes.TryGetValue("tags_side_" + n, out var side)) side.localPosition = Local((n == 0 ? -1f : 1f) * (wide / 2f + 3f), 0f, 0f);
            var hall = nodes["light_hall_0"];
            for (var n = 1; nodes.TryGetValue("light_hall_" + n, out var extra); n++) { extra.name = "spare"; Scrap.OffAndKill(extra.gameObject); }
            var lights = Mathf.Max(2, Mathf.CeilToInt(wide / LampApart));
            for (var n = 0; n < lights; n++)
            {
                var lamp = n == 0 ? hall : new GameObject("light_hall_" + n).transform;
                lamp.SetParent(room, false);
                lamp.localPosition = Local(((n + .5f) / lights - .5f) * wide, -24f, Foot + high * .8f);
            }
            foreach (var name in new[] { "board_panel", "board_beam", "board_rail", "tag_hook", "tag_clip", "tag_tall", "tag_wide", "slot_tall", "slot_wide" }) nodes[name].gameObject.SetActive(false);   // the pieces themselves lie on the floor
        }

        /// <summary>One of the model's single pieces at a place, stretched across and up.</summary>
        Transform Copy(string name, Transform parent, float x, float y, float z, float sx = 1f, float sz = 1f)
        {
            var go = UnityEngine.Object.Instantiate(nodes[name].gameObject, parent, false);
            go.name = name + " copy";
            go.SetActive(true);
            go.transform.localPosition = Local(x, y, z);
            go.transform.localScale = Vector3.Scale(nodes[name].localScale, new Vector3(sx, sz, 1f));
            return go.transform;
        }

        void Aim(float foot)
        {
            var cam = picture.Camera;
            cam.orthographic = false;
            cam.fieldOfView = Fov;
            cam.backgroundColor = Palette.Space;
            cam.nearClipPlane = .05f; cam.farClipPlane = 400f;
            if (WorldLook.Grades) cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var corners = new[] { At(-wide / 2f, BoardFace, Foot), At(wide / 2f, BoardFace, Foot), At(-wide / 2f, BoardFace, Foot + high + BeamHigh), At(wide / 2f, BoardFace, Foot + high + BeamHigh) };
            var forward = Vector3.down * Mathf.Sin(Tilt * Mathf.Deg2Rad) + Vector3.forward * Mathf.Cos(Tilt * Mathf.Deg2Rad);
            var distance = picture.Fit(corners, forward, .012f, .988f, foot, .985f);
            cam.nearClipPlane = distance * .3f; cam.farClipPlane = distance * 2f;
        }

        /// <summary>How many of the GUI's units a metre along <paramref name="way"/> takes at a place, across or up the picture.</summary>
        float Units(Vector3 at, Vector3 way, bool sideways)
        {
            var d = picture.Where(at + way * Metre) - picture.Where(at);
            return Mathf.Max(.01f, sideways ? Mathf.Abs(d.x) * unitsWide : Mathf.Abs(d.y) * unitsWide / picture.Aspect);
        }

        // ---- the tags

        /// <summary>Shows this on place <paramref name="i"/>. A tag that was not there a moment ago is hung up (it comes from above and swings) when <paramref name="fresh"/>.</summary>
        public void Put(int i, in TagFace now, bool fresh)
        {
            if (made[i] && faces[i].Equals(now)) return;
            var hung = tags[i];
            faces[i] = now; made[i] = true; dirty = 2;
            if (canvases[i]) Scrap.OffAndKill(canvases[i]);
            if (hung) Scrap.OffAndKill(hung);
            tags[i] = null;
            if (now.Earned)
            {
                pivots[i].localRotation = Quaternion.identity;
                var tag = tags[i] = new GameObject("Tag " + i) { layer = picture.Layer };
                tag.transform.SetParent(pivots[i], false);
                Copy("tag_" + shape, tag.transform, 0f, 0f, 0f, stretch);
                Copy("tag_clip", tag.transform, 0f, 0f, 0f);
                foreach (var r in tag.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
                ShipPaint.Apply(tag, new PaintColours(now.Colour, now.Gold ? Palette.Gold : Palette.Hex("#c9d2da")));
                if (fresh) Hang(i);
            }
            canvases[i] = Board(i, now);
            if (marked == i) { marked = -1; Mark(i); }
            Place();
        }

        /// <summary>Whether a tag hangs on that place.</summary>
        public bool Hangs(int i) => tags[i];

        // ---- where things are

        /// <summary>The room a place has on the board, in the picture (0..1 from the top left).</summary>
        public Rect Box(int i)
        {
            float x = Column(i % across, RowOf(i)), z = Hook(RowOf(i)) + 2f, middle = z - cellH / 2f;
            return Rect.MinMaxRect(picture.Where(At(x - cellW / 2f, BoardFace, middle)).x, picture.Where(At(x, BoardFace, z)).y, picture.Where(At(x + cellW / 2f, BoardFace, middle)).x, picture.Where(At(x, BoardFace, z - cellH)).y);
        }

        /// <summary>Which place a press at (x, y) of the picture (0..1 from the top left) hits, or -1.</summary>
        public int Hit(float x, float y)
        {
            for (var i = 0; i < count; i++) if (Box(i).Contains(new Vector2(x, y))) return i;
            return -1;
        }

        public void Draw(bool force = false)
        {
            if (dirty <= 0 && !force) return;
            if (dirty > 0) Canvas.ForceUpdateCanvases();
            dirty = Mathf.Max(0, dirty - 1);
            if (ShipPicture.CanDraw) picture.Camera.Render();
        }

        public void Dispose()
        {
            lamps.Dispose();
            picture.Dispose();
        }
    }
}

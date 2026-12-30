using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Achievements.View
{
    /// <summary>The flat things on the wall, each a world-space canvas: what is written on a tag or in an empty place, the words on the beam, the light frame round the chosen place.</summary>
    sealed partial class TagWall
    {
        Vector2 face;   // a tag's face in the GUI's units
        float nameSize = 1.3f;
        GameObject mark, sign;
        string signed;
        int marked = -1;

        /// <summary>A tag's face in the GUI's units (the tests ask whether its words can be read).</summary>
        public Vector2 FaceUnits => face;

        /// <summary>A canvas as large as a tag's face: on the tag, or in the empty place behind it. A unit of it is one of the GUI's in the picture.</summary>
        RectTransform Sheet(int i, string name, bool onTag, float inFront)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = picture.Layer };
            go.transform.SetParent(onTag ? tags[i].transform : room, false);
            go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = face;
            float x = Column(i % across, RowOf(i)), z = Hook(RowOf(i));
            rt.localPosition = onTag ? Local(0f, -.84f - inFront, -Drop - tagH / 2f) : Local(x, BoardFace - .3f - inFront, z - Drop - tagH / 2f);   // on a tag: wherever it is now
            rt.localRotation = Quaternion.Inverse(room.rotation);
            var scale = rt.parent.lossyScale.x;
            rt.localScale = new Vector3(tagW * Metre / face.x, tagH * Metre / face.y, tagW * Metre / face.x) / scale;
            return rt;
        }

        GameObject Board(int i, in TagFace f)
        {
            var rt = Sheet(i, "Face " + i, f.Earned, .06f);
            var lines = Lines(f.Name);
            float w = face.x, h = face.y, size = nameSize, line = UiFont.Cap * size + 3f, foot = 2f * line + 4f;
            if (!f.Earned && f.Share > 0f) Fill(rt, "Share", 0f, h * (1f - f.Share), w, h * f.Share, Toward(f.Colour, .36f));
            if (f.Earned) Fill(rt, "Shine", 1f, 1f, w - 2f, h - 2f, Palette.A(f.Colour, .5f));   // a tag keeps its colour wherever the lamps are
            Fill(rt, "Name plate", 0f, h - foot, w, foot, f.Earned ? Palette.A(Palette.Space, .86f) : Palette.A(Palette.Space, .55f));
            var top = f.Earned ? 6f : 0f;   // under the clip
            var side = Mathf.Min(h - foot - top - 4f, w * .62f);
            Kit.Icon(rt, f.Icon, w / 2f, top + (h - foot - top) / 2f, side / Icons.Size).color = f.Earned ? Palette.White : Toward(f.Colour, f.Share > 0f ? .8f : .5f);
            var y = h - foot + (foot - lines.Length * line) / 2f + (line - UiFont.Cap * size) / 2f;
            foreach (var l in lines) { Kit.Text(rt, l, w / 2f, y, f.Earned ? Palette.White : Palette.Label, size, .5f); y += line; }
            foreach (var t in rt.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            return rt.gameObject;
        }

        /// <summary>The size every name is written in: as large as the longest one allows.</summary>
        public float NameSize => nameSize;

        /// <summary>A name on one line when it is short, else on two, split where the wider line is narrowest.</summary>
        static string[] Lines(string name)
        {
            var best = new[] { name };
            if (name.Length <= 10) return best;
            for (var k = name.IndexOf(' '); k > 0; k = name.IndexOf(' ', k + 1))
            {
                var two = new[] { name.Substring(0, k), name.Substring(k + 1) };
                if (Widest(two) < Widest(best)) best = two;
            }
            return best;
        }

        static float Widest(string[] lines)
        {
            var most = 0f;
            foreach (var l in lines) most = Mathf.Max(most, UiFont.Width(l, 1f));
            return most;
        }

        static Color32 Toward(Color32 c, float keep) => Color32.Lerp(Palette.Space, c, keep);

        static void Fill(RectTransform on, string name, float x, float y, float w, float h, Color32 colour)
        {
            var image = Kit.Rect(name, on, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
        }

        /// <summary>The words on the beam over the board.</summary>
        public void Sign(string words)
        {
            if (signed == words) return;
            signed = words; dirty = 2;
            if (sign) Scrap.OffAndKill(sign);
            var at = At(0f, BoardFace - 2.8f, Foot + high + BeamHigh / 2f);
            float ux = Units(at, Vector3.right, true), uy = Units(at, Vector3.up, false), h = BeamHigh * uy, size = Mathf.Min(2.4f, (h - 4f) / UiFont.Cap);
            var rt = (RectTransform)(sign = new GameObject("Sign", typeof(RectTransform))).transform;
            rt.SetParent(room, false);
            sign.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            rt.sizeDelta = new Vector2(wide * ux, h);
            rt.SetPositionAndRotation(at, Quaternion.identity);
            rt.localScale = new Vector3(Metre / ux, Metre / uy, Metre / ux) / room.lossyScale.x;
            var plate = UiFont.Width(words, size) + 24f;
            Fill(rt, "Plate", (rt.sizeDelta.x - plate) / 2f, 1f, plate, h - 2f, Palette.Space);
            Kit.Text(rt, words, rt.sizeDelta.x / 2f, (h - UiFont.Cap * size) / 2f, Palette.GoldText, size, .5f);
            foreach (var t in sign.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
        }

        /// <summary>The light frame round the place the player chose (-1: none).</summary>
        public void Mark(int i)
        {
            if (marked == i && mark) return;
            marked = i; dirty = 2;
            if (mark) Scrap.OffAndKill(mark);
            mark = null;
            if (i < 0 || i >= count) return;
            var rt = Sheet(i, "Chosen", tags[i], .9f);   // over the empty place's frame
            const float line = 2f;
            Fill(rt, "Edge", -line, -line, face.x + 2f * line, line, Palette.Holo); Fill(rt, "Edge", -line, face.y, face.x + 2f * line, line, Palette.Holo);
            Fill(rt, "Edge", -line, 0f, line, face.y, Palette.Holo); Fill(rt, "Edge", face.x, 0f, line, face.y, Palette.Holo);
            foreach (var t in rt.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            mark = rt.gameObject;
        }
    }
}

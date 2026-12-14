using System.Collections.Generic;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Proposals
{
    /// <summary>Achievements 12, 13, 15, 18, 20: new rules, drawn flat (stars, a logbook, patches, orbits, a metro map).</summary>
    public static partial class AchR4
    {
        /// <summary>A ground over the whole screen, under the frame's title (the new-rules designs paint their own world).</summary>
        static Image Ground(RectTransform content, Color32 colour)
        {
            var art = content.parent.parent;
            var rt = Kit.Rect("Ground", art, 0, 0, 0, 0);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.SetSiblingIndex(1);
            var img = rt.gameObject.AddComponent<Image>(); img.color = colour; img.raycastTarget = false;
            return img;
        }

        static R4Stars Sky(Transform parent, float w, float h, int seed, int n)
        {
            var g = R4Stars.Make(parent, "Sky", 0, 0, w, h);
            g.raycastTarget = false;
            var r = new System.Random(seed);
            for (var i = 0; i < n; i++) g.Add(new Vector2((float)r.NextDouble() * w, (float)r.NextDouble() * h), .5f + (r.NextDouble() < .1 ? .5f : 0f), new Color(.7f, .8f, 1f, .2f + .5f * (float)r.NextDouble()));
            return g;
        }

        static readonly Vector2[][] Shapes =
        {
            new[] { new Vector2(-60, 30), new Vector2(-20, -10), new Vector2(25, 5), new Vector2(65, -35) },
            new[] { new Vector2(-55, -30), new Vector2(-30, 25), new Vector2(10, 40), new Vector2(45, 0), new Vector2(70, -40) },
            new[] { new Vector2(-60, 0), new Vector2(-25, -35), new Vector2(20, -25), new Vector2(55, 15), new Vector2(15, 45) },
            new[] { new Vector2(-50, 25), new Vector2(50, -25) },
            new[] { new Vector2(-50, -20), new Vector2(45, 30) },
            new[] { new Vector2(-45, 30), new Vector2(40, -30) },
        };

        /// <summary>12: each kind a constellation; an achievement is a star that lights when earned, and the lines join the lit ones.</summary>
        static void Constellations(RectTransform c, float W, float H)
        {
            Ground(c, new Color32(3, 5, 10, 255));
            Sky(c, W, H, 7, 900);
            var g = R4Stars.Make(c, "Constellations", 0, 0, W, H); g.raycastTarget = false;
            for (var k = 0; k < Kinds.Length; k++)
            {
                var col = Palette.Hex(Kinds[k].color); var list = Of(Kinds[k].id);
                var centre = new Vector2(W * (.18f + .32f * (k % 3)), H * (.27f + .43f * (k / 3)));
                var p = new List<Vector2>(); for (var i = 0; i < list.Count; i++) p.Add(centre + Shapes[k][i] * 1.5f);
                for (var i = 1; i < list.Count; i++)
                {
                    var lit = list[i].Got && list[i - 1].Got;
                    g.Line(p[i - 1], p[i], lit ? 1.5f : 1f, lit ? Palette.A(col, .9f) : new Color32(150, 170, 210, 45));
                }
                for (var i = 0; i < list.Count; i++)
                {
                    var a = list[i];
                    if (a.Got) { g.Add(p[i], 34, Palette.A(col, .9f), R4Stars.Look.Glint); g.Add(p[i], 22, Palette.A(col, .35f), R4Stars.Look.Soft); g.Add(p[i], 3, Color.white); }
                    else { g.Add(p[i], 10 + 14 * a.Share, new Color32(140, 170, 230, (byte)(40 + 80 * a.Share)), R4Stars.Look.Soft); g.Add(p[i], 2, new Color32(170, 190, 230, 150)); }
                    Kit.Text(c, a.name, p[i].x, p[i].y + 12, a.Got ? Palette.White : Palette.A(Palette.Dim, .8f), 1, .5f);
                    if (!a.Got && a.count > 0) Kit.Text(c, Progress(a), p[i].x, p[i].y + 26, Palette.A(col, .7f), 1, .5f);
                }
                Kit.Text(c, Kinds[k].name, centre.x, centre.y + 92, Palette.A(col, .75f), 1.6f, .5f);
            }
        }

        /// <summary>13: the ship's log, a real book: one line per achievement, stamped in red when it is done, pencilled while it is not.</summary>
        static void Logbook(RectTransform c, float W, float H)
        {
            Ground(c, new Color32(22, 17, 13, 255));
            Color32 paper = new Color32(232, 225, 206, 255), ink = new Color32(36, 38, 52, 255), pencil = new Color32(120, 118, 112, 255), red = new Color32(196, 52, 40, 255);
            float pw = W / 2f - 14, ph = H;
            for (var side = 0; side < 2; side++)
            {
                float x = side * (pw + 28);
                Kit.Card(c, x + 4, 4, pw, ph, 3, new FrameStyle(new Color32(0, 0, 0, 120), new Color32(0, 0, 0, 120)));
                var page = Kit.Card(c, x, 0, pw, ph, 3, new FrameStyle(new Color32(200, 190, 165, 255), paper, paper)).transform;
                Kit.Text(page, side == 0 ? "Log of the Nano  ·  page 1" : "Log of the Nano  ·  page 2", pw / 2f, 14, ink, 1, .5f);
                for (var l = 0; l < 13; l++) Kit.Card(page, 18, 44 + l * 34, pw - 36, 1, 0, new FrameStyle(new Color32(150, 170, 200, 120), new Color32(150, 170, 200, 120)));
                Kit.Card(page, 64, 30, 1, ph - 44, 0, new FrameStyle(new Color32(200, 90, 80, 140), new Color32(200, 90, 80, 140)));
                var y = 48f; var n = side * 10;
                for (var i = 0; i < 10; i++)
                {
                    var a = All[n + i];
                    Kit.Text(page, (n + i + 1).ToString("00"), 26, y + 9, pencil, 1);
                    Kit.Text(page, a.name, 76, y + 2, ink, 1.2f);
                    Kit.Text(page, a.text, 76, y + 18, pencil, 1);
                    if (a.Got)
                    {
                        var st = Kit.Rect("Stamp", page, pw - 104, y + 2, 84, 28);
                        st.localRotation = Quaternion.Euler(0, 0, (i % 3 - 1) * 6f);
                        Kit.Card(st, 0, 0, 84, 28, 3, new FrameStyle(Palette.A(red, .85f), new Color32(0, 0, 0, 0), Palette.A(red, .85f)));
                        Kit.Text(st, "Logged", 42, 5, Palette.A(red, .9f), 1.2f, .5f);
                        Kit.Text(st, KindName(a.kind), 42, 18, Palette.A(red, .7f), 1, .5f);
                    }
                    else Kit.Text(page, Progress(a), pw - 24, y + 9, pencil, 1, 1);
                    y += 40;
                }
            }
        }

        /// <summary>15: embroidered patches sewn on a flight jacket; an empty place shows only its stitching.</summary>
        static void Patches(RectTransform c, float W, float H)
        {
            var ground = Ground(c, Color.white);
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var r = new System.Random(3); var px = new Color32[64 * 64];
            for (var y = 0; y < 64; y++) for (var x = 0; x < 64; x++) { var t = ((x + y) % 4 < 2 ? 6 : 0) + r.Next(6); px[y * 64 + x] = new Color32((byte)(28 + t), (byte)(36 + t), (byte)(30 + t), 255); }
            tex.SetPixels32(px); tex.Apply();
            var go = ground.gameObject; Object.DestroyImmediate(ground);
            var raw = go.AddComponent<RawImage>(); raw.texture = tex; raw.raycastTarget = false; raw.uvRect = new Rect(0, 0, 30, 17);
            float step = W / 5f, rowH = H / 4f;
            for (var i = 0; i < All.Length; i++)
            {
                var a = All[i]; var col = KindColour(a.kind);
                float cx = step * (i % 5 + .5f), cy = rowH * (i / 5 + .5f) - 10, d = 86;
                if (a.Got)
                {
                    Img(c, Frames.Disc(), cx - d / 2f + 3, cy - d / 2f + 4, d, d, new Color32(0, 0, 0, 110));
                    Img(c, Frames.Disc(), cx - d / 2f, cy - d / 2f, d, d, Color32.Lerp(col, new Color32(255, 255, 255, 255), .25f));
                    Img(c, Frames.Disc(), cx - d / 2f + 8, cy - d / 2f + 8, d - 16, d - 16, Color32.Lerp(col, new Color32(10, 14, 22, 255), .72f));
                    Ico(c, Icon(a), cx, cy, 1.9f, Palette.Hex("#f4ecd8"));
                    Stitch(c, cx, cy, d / 2f - 4, new Color32(250, 240, 210, 200));
                    var tab = Kit.Card(c, cx - 62, cy + d / 2f - 6, 124, 20, 3, new FrameStyle(col, new Color32(24, 20, 16, 255))).transform;
                    Kit.Text(tab, a.name, 62, 6, Palette.Hex("#f4ecd8"), 1, .5f);
                }
                else
                {
                    Stitch(c, cx, cy, d / 2f - 4, new Color32(150, 160, 150, 90));
                    Kit.Text(c, a.name, cx, cy - 8, new Color32(150, 160, 150, 130), 1, .5f);
                    Kit.Text(c, Progress(a), cx, cy + 8, new Color32(150, 160, 150, 100), 1, .5f);
                }
            }
        }

        static void Stitch(Transform parent, float cx, float cy, float r, Color32 c)
        {
            var g = R4Stars.Make(parent, "Stitch", cx - r - 4, cy - r - 4, 2 * r + 8, 2 * r + 8); g.raycastTarget = false;
            var n = Mathf.RoundToInt(r * 0.9f);
            for (var i = 0; i < n; i++)
            {
                float a0 = i * 6.2832f / n, a1 = a0 + 6.2832f / n * .55f;
                g.Line(new Vector2(r + 4 + Mathf.Cos(a0) * r, r + 4 + Mathf.Sin(a0) * r), new Vector2(r + 4 + Mathf.Cos(a1) * r, r + 4 + Mathf.Sin(a1) * r), 1.6f, c);
            }
        }

        /// <summary>18: you are the star in the middle; each kind an orbit, each achievement a moon on it, lit when earned.</summary>
        static void Orbits(RectTransform c, float W, float H)
        {
            Ground(c, new Color32(4, 7, 12, 255));
            Sky(c, W, H, 11, 500);
            var centre = new Vector2(W * .4f, H * .5f);
            Img(c, Frames.Soft(), centre.x - 60, centre.y - 60, 120, 120, new Color32(255, 220, 150, 140));
            Img(c, Frames.Disc(), centre.x - 14, centre.y - 14, 28, 28, new Color32(255, 246, 225, 255));
            Kit.Text(c, "You", centre.x, centre.y + 20, Palette.Ink, 1, .5f);
            for (var k = 0; k < Kinds.Length; k++)
            {
                var col = Palette.Hex(Kinds[k].color); var list = Of(Kinds[k].id);
                float rx = 90 + k * 52, ry = rx * .5f;
                Img(c, Frames.Ring(.012f), centre.x - rx, centre.y - ry, 2 * rx, 2 * ry, Palette.A(col, .35f));
                for (var i = 0; i < list.Count; i++)
                {
                    var a = list[i]; var ang = -1.9f + k * .5f + i * 6.2832f / list.Count;
                    var p = centre + new Vector2(Mathf.Cos(ang) * rx, Mathf.Sin(ang) * ry);
                    if (a.Got) { Img(c, Frames.Soft(), p.x - 22, p.y - 22, 44, 44, Palette.A(col, .5f)); Img(c, Frames.Disc(), p.x - 11, p.y - 11, 22, 22, col); Ico(c, Icon(a), p.x, p.y, .6f, new Color32(10, 14, 20, 255)); }
                    else
                    {
                        Img(c, Frames.Disc(), p.x - 8, p.y - 8, 16, 16, new Color32(8, 12, 18, 255));
                        var arc = Img(c, Frames.Ring(.25f), p.x - 9, p.y - 9, 18, 18, col, Image.Type.Filled);
                        arc.fillMethod = Image.FillMethod.Radial360; arc.fillOrigin = 2; arc.fillAmount = Mathf.Max(.04f, a.Share);
                    }
                }
                Kit.Text(c, Kinds[k].name, centre.x + Mathf.Cos(-2.2f) * rx, centre.y + Mathf.Sin(-2.2f) * ry - 14, Palette.A(col, .85f), 1, .5f, TextLook.Rim);
            }
            var pick = Near()[0];
            var d = Kit.Card(c, W - 250, H / 2f - 90, 250, 180, 6, FrameStyle.Glass).transform;
            Medal(d, pick, 125, 48, 64);
            Kit.Text(d, pick.name, 125, 92, Palette.Ink, 1.4f, .5f);
            Kit.Text(d, pick.text, 125, 114, Palette.Dim, 1, .5f);
            Bar(d, 20, 138, 210, 8, pick.Share, KindColour(pick.kind));
            Kit.Text(d, Progress(pick), 125, 156, Palette.Text, 1, .5f);
        }

        /// <summary>20: a metro map: every kind a coloured line out of the launch station, every achievement a stop; you ride each line as far as you have got.</summary>
        static void Metro(RectTransform c, float W, float H)
        {
            Ground(c, new Color32(236, 239, 243, 255));
            var band = Kit.Rect("Band", c.parent.parent, 0, 0, 0, 44); band.anchorMin = new Vector2(0, 1); band.anchorMax = Vector2.one; band.offsetMin = new Vector2(0, -44); band.offsetMax = Vector2.zero; band.SetSiblingIndex(2);
            var bi = band.gameObject.AddComponent<Image>(); bi.color = new Color32(20, 26, 38, 255); bi.raycastTarget = false;
            Color32 dark = new Color32(28, 32, 44, 255), grey = new Color32(140, 146, 160, 255);
            var g = R4Stars.Make(c, "Lines", 0, 0, W, H); g.raycastTarget = false;
            var hub = new Vector2(70, H * .5f);
            for (var k = 0; k < Kinds.Length; k++)
            {
                var col = Palette.Hex(Kinds[k].color); var list = Of(Kinds[k].id);
                var lane = H * (.08f + k * .168f); var bend = new Vector2(hub.x + Mathf.Abs(lane - hub.y) + 40, lane);
                var start = new Vector2(hub.x + 40, lane > hub.y ? hub.y + 6 : hub.y - 6);
                var end = new Vector2(W - 40, lane);
                var stops = new List<Vector2>(); for (var i = 0; i < list.Count; i++) stops.Add(new Vector2(Mathf.Lerp(bend.x + 70, end.x - 40, list.Count == 1 ? .5f : i / (list.Count - 1f)), lane));
                var reached = bend; for (var i = 0; i < list.Count; i++) if (list[i].Got) reached = stops[i]; else { reached = Vector2.Lerp(reached, stops[i], list[i].Share); break; }
                g.Line(hub, start, 9, col); g.Line(start, bend, 9, col); g.Line(bend, end, 9, Palette.A(col, .3f)); g.Line(bend, reached, 9, col);
                for (var i = 0; i < list.Count; i++)
                {
                    var a = list[i]; var p = stops[i];
                    Img(c, Frames.Disc(), p.x - 10, p.y - 10, 20, 20, a.Got ? col : new Color32(255, 255, 255, 255));
                    Img(c, Frames.Ring(.3f), p.x - 10, p.y - 10, 20, 20, a.Got ? dark : Palette.A(col, .9f));
                    Kit.Text(c, a.name, p.x, p.y - 26, a.Got ? dark : grey, 1, .5f);
                    if (!a.Got) Kit.Text(c, Progress(a), p.x, p.y + 15, grey, 1, .5f);
                }
                if (reached != bend) { Img(c, Frames.Disc(), reached.x - 6, reached.y - 6, 12, 12, dark); }
                Kit.Text(c, Kinds[k].name + " line", bend.x - 4, lane - 26, col, 1, 1);
            }
            Img(c, Frames.Disc(), hub.x - 22, hub.y - 22, 44, 44, Color.white);
            Img(c, Frames.Ring(.25f), hub.x - 22, hub.y - 22, 44, 44, dark);
            Kit.Text(c, "Launch", hub.x, hub.y + 28, dark, 1.2f, .5f);
        }
    }
}

using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>Achievements 16, 17, 19: new rules in 3D with the game's own models (a trophy room, a specimen case, marks painted on your hull).</summary>
    public static partial class AchR4
    {
        static string ModelOf(A a) => a.id switch
        {
            "rock1" => "Rocks/ore_cubic_2", "rock1k" => "Rocks/rock_round_3", "rock20k" => "Rocks/rock_split_4", "ores" => "Rocks/piece_ore",
            "death1" => "Ships/nano", "death10" => "Loot/wreck_old", "kill1" => "Loot/wreck_fresh", "kill1k" => "Aliens/krett_warship", "boss1" => "Loot/drop_teeth",
            "ship3" => "Ships/micro", "ship11" => "Ships/maxt", "m4" => "Gear/module_generator_1x1", "coins1m" => "Gear/module_cargo_1x1",
            "jump1" => "Space/ringed_gas", "galaxy4" => "Space/planet_moon", "contract" => "Loot/salvage_crate", "learn5" => "Loot/drop_glyphs", "learnAll" => "Loot/drop_gel",
            "paints" => "Ships/maxs", _ => "Loot/drop_silk",
        };

        // ---- 16: a trophy room, one plinth per kind with the best thing you earned of it

        static readonly string[] Trophy = { "Rocks/rock_split_3", "Aliens/krett_warship", "Ships/micro", "Space/ringed_gas", "Loot/salvage_crate", "Loot/drop_glyphs" };

        static Camera Trophies3D(out Camera cam)
        {
            var root = Stage(out cam, new Color(.015f, .018f, .025f), 34f).transform;
            Box(root, PrimitiveType.Cube, new Vector3(0, -.05f, 4f), new Vector3(44, .1f, 40), Mat(new Color(.06f, .065f, .075f), .4f, .7f));
            Box(root, PrimitiveType.Cube, new Vector3(0, 4f, 6f), new Vector3(30, 8, .2f), Mat(new Color(.08f, .09f, .11f), .2f, .3f));
            var plinth = Mat(new Color(.2f, .21f, .23f), .6f, .5f); var shadow = Mat(new Color(.02f, .022f, .026f), 0f, .2f);
            for (var k = 0; k < Kinds.Length; k++)
            {
                var x = -8f + k * 3.2f; var list = Of(Kinds[k].id); var got = 0; foreach (var a in list) if (a.Got) got++;
                Box(root, PrimitiveType.Cylinder, new Vector3(x, .6f, 0), new Vector3(1.6f, .6f, 1.6f), plinth);
                Box(root, PrimitiveType.Cylinder, new Vector3(x, 1.21f, 0), new Vector3(1.45f, .02f, 1.45f), Mat(Color.black, 0, 0, (Color)KindColour(Kinds[k].id) * (got > 0 ? .9f : .2f)));
                Model(root, Trophy[k], new Vector3(x, 1.25f, 0), 2.6f, new Vector3(0, 30f + k * 20f, 0), got > 0 ? null : shadow);
                if (got > 0) Lamp(root, LightType.Spot, new Vector3(x, 6f, -1.5f), new Vector3(0, -1f, .3f), new Color(1f, .9f, .78f), 40f, 12f, 45f);
                Spots.Add((list[0], root.TransformPoint(new Vector3(x, .1f, -.9f))));
            }
            cam.transform.localPosition = new Vector3(0, 5.5f, -18.5f); Lamp(root, LightType.Point, new Vector3(0, 7f, -6f), Vector3.down, new Color(.75f, .85f, 1f), 12f, 30f);
            cam.transform.LookAt(root.TransformPoint(new Vector3(0, 1.4f, 0)));
            return cam;
        }

        static void TrophyLabels(RectTransform content, float w, float h)
        {
            var art = Art(content);
            foreach (var (first, at) in Spots)
            {
                var p = OnScreen(art, at); var list = Of(first.kind); var col = KindColour(first.kind);
                var got = 0; foreach (var a in list) if (a.Got) got++;
                Kit.Text(art, KindName(first.kind), p.x, p.y + 6, col, 1.6f, .5f, TextLook.Rim);
                Kit.Text(art, got + "/" + list.Count, p.x, p.y + 26, got > 0 ? Palette.GoldText : Palette.Dim, 1, .5f, TextLook.Rim);
                for (var i = 0; i < list.Count; i++) Kit.Text(art, list[i].name, p.x, p.y + 46 + i * 15, list[i].Got ? Palette.GoldText : Palette.A(Palette.Dim, .7f), 1, .5f, TextLook.Rim);
            }
        }

        // ---- 17: a specimen case seen from above, one box per achievement; what you have not earned is a shadow of itself

        static Camera Case3D(out Camera cam)
        {
            var root = Stage(out cam, new Color(.02f, .02f, .025f), 30f).transform;
            cam.orthographic = true; cam.orthographicSize = 5.4f;
            Box(root, PrimitiveType.Cube, new Vector3(0, -.1f, 0), new Vector3(13.4f, .2f, 9.4f), Mat(new Color(.24f, .16f, .1f), .1f, .5f));
            Box(root, PrimitiveType.Cube, new Vector3(0, .01f, 0), new Vector3(12.6f, .02f, 8.6f), Mat(new Color(.09f, .07f, .1f), 0f, .05f));
            var wood = Mat(new Color(.36f, .24f, .14f), .1f, .55f);
            for (var i = 0; i <= 5; i++) Box(root, PrimitiveType.Cube, new Vector3(-6.3f + i * 2.52f, .25f, 0), new Vector3(.12f, .5f, 8.6f), wood);
            for (var j = 0; j <= 4; j++) Box(root, PrimitiveType.Cube, new Vector3(0, .25f, 4.3f - j * 2.15f), new Vector3(12.6f, .5f, .12f), wood);
            var shadow = Mat(new Color(.035f, .03f, .04f), 0f, .1f);
            for (var i = 0; i < All.Length; i++)
            {
                var a = All[i]; float x = -5.04f + (i % 5) * 2.52f, z = 3.22f - (i / 5) * 2.15f;
                Model(root, ModelOf(a), new Vector3(x, .03f, z + .15f), 1.45f, new Vector3(0, 25f + i * 37f, 0), a.Got ? null : shadow);
                Spots.Add((a, root.TransformPoint(new Vector3(x, 0f, z - .7f))));
            }
            Lamp(root, LightType.Point, new Vector3(-3f, 7f, 2f), Vector3.down, new Color(1f, .92f, .8f), 12f, 18f);
            Lamp(root, LightType.Point, new Vector3(4f, 6f, -3f), Vector3.down, new Color(.8f, .88f, 1f), 6f, 16f);
            cam.transform.localPosition = new Vector3(0, 20f, 0);
            cam.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            return cam;
        }

        static void CaseLabels(RectTransform content, float w, float h)
        {
            var art = Art(content);
            foreach (var (a, at) in Spots)
            {
                var p = OnScreen(art, at);
                var lw = UiFont.WidthUnits(a.name, 1) + 12;
                var tag = Kit.Card(art, p.x - lw / 2f, p.y - 8, lw, 18, 2, a.Got ? new FrameStyle(new Color32(120, 90, 40, 255), new Color32(214, 196, 150, 255), new Color32(240, 225, 190, 255)) : new FrameStyle(new Color32(60, 60, 66, 255), new Color32(26, 24, 30, 240))).transform;
                if (!a.Got) Kit.Text(art, Progress(a), p.x, p.y - 22, Palette.Dim, 1, .5f, TextLook.Rim);
                Kit.Text(tag, a.name, lw / 2f, 5, a.Got ? new Color32(40, 28, 12, 255) : Palette.Dim, 1, .5f);
            }
        }

        // ---- 19: your own hull carries what you did: stencils for every achievement, tally marks for the kills

        static Camera Hull3D(out Camera cam)
        {
            var root = Stage(out cam, new Color(.02f, .025f, .035f), 30f).transform;
            var ship = Model(root, "Ships/nano", new Vector3(0, 0, 0), 9f, new Vector3(0, 90f, 0));
            Lamp(root, LightType.Directional, Vector3.zero, new Vector3(.4f, -1f, .5f), new Color(1f, .94f, .85f), 1.2f, 0f);
            Lamp(root, LightType.Point, new Vector3(-6f, 5f, -4f), Vector3.down, new Color(.6f, .8f, 1f), 10f, 20f);
            var b = ModelParts.BoundsOf(ship);
            Spots.Add((All[0], b.min)); Spots.Add((All[0], b.max));
            cam.transform.localPosition = new Vector3(1.6f, 22f, -6.5f);
            cam.transform.LookAt(root.TransformPoint(new Vector3(1.6f, 0, .3f)));
            return cam;
        }

        static void HullLabels(RectTransform content, float w, float h)
        {
            var art = Art(content);
            Vector2 lo = OnScreen(art, Spots[0].at), hi = OnScreen(art, Spots[1].at);
            float x0 = Mathf.Min(lo.x, hi.x), x1 = Mathf.Max(lo.x, hi.x), yMid = (lo.y + hi.y) / 2f;
            var paint = new Color32(240, 232, 214, 235);
            var x = x0 + (x1 - x0) * .22f;
            foreach (var a in All)
            {
                if (!a.Got) continue;
                Img(art, Frames.Hex(30, new FrameStyle(Palette.A(paint, .9f), Palette.A(KindColour(a.kind), .55f))), x - 13, yMid - 60, 26, 30, Color.white);
                Ico(art, Icon(a), x, yMid - 45, .7f, paint);
                x += 34;
            }
            var kills = 37; var kx = x0 + (x1 - x0) * .22f;
            for (var i = 0; i < kills; i++) { Kit.Card(art, kx + i * 6 + (i / 5) * 4, yMid + 34, 3, 14, 0, new FrameStyle(paint, paint)); }
            Kit.Text(art, "37", kx + kills * 6 + 40, yMid + 36, paint, 1);
            var p = Kit.Card(art, art.sizeDelta.x - 250, 70, 230, 400, 6, FrameStyle.Glass).transform;
            Kit.Text(p, "Painted on your hull", 14, 14, Palette.Label, 1);
            var y = 36f;
            foreach (var a in All) if (a.Got) { Ico(p, Icon(a), 24, y + 4, .6f, Palette.Gold); Kit.Text(p, a.name, 42, y, Palette.GoldText, 1); y += 20; }
            Kit.Rule(p, 14, y + 6, 202, .2f);
            Kit.Text(p, "Next paint, closest first", 14, y + 18, Palette.Label, 1);
            y += 40;
            foreach (var a in Near()) { Ico(p, Icon(a), 24, y + 4, .6f, Palette.A(Tint(a), .7f)); Kit.Text(p, a.name, 42, y, Palette.Normal, 1); Kit.Text(p, Progress(a), 216, y + 14, Palette.Dim, 1, 1); y += 34; }
        }
    }
}

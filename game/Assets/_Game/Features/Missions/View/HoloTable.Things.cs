using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Missions.View
{
    /// <summary>One thing of the hologram: its real model (or the gem of a hidden place, or the arrow head of the player) in its own colours, the ring of light it floats over and the thread down to it.</summary>
    sealed partial class HoloTable
    {
        Mark Make(TableScene s, int i)
        {
            var thing = s.Things[i];
            var next = i == 0 && s.Chosen != null; var you = i == s.Player;
            var mark = new Mark();
            var colour = next ? Amber : Cyan;
            var foot = On(thing.Disc, .004f);
            var size = (thing.Kind == TableKind.Station ? tuning.Station : thing.Kind == TableKind.Rock ? tuning.Rock : thing.Kind == TableKind.Jump ? tuning.Jump : thing.Model == null ? tuning.Marker : tuning.Ship) * radius;
            if (next) size *= tuning.Lead;   // the step to do now is the large one
            var lift = you || thing.Kind == TableKind.Jump ? .07f : thing.Model == null ? .17f : .06f;
            mark.At = foot + Vector3.up * (lift * radius);
            var model = thing.Model != null ? set.Find(thing.Model) : null;
            if (thing.Model != null && !model) Debug.LogError($"Missions: no model \"{thing.Model}\" in {Models}: run MissionsSetup");
            if (model) Model3D(mark, thing, model, size);
            else if (you)
            {
                var way = s.Chosen != null ? On(s.Things[0].Disc) - On(thing.Disc) : back;
                way.y = 0f;
                if (way.sqrMagnitude < 1e-8f) way = back;
                var turned = Quaternion.LookRotation(way.normalized, Vector3.up);
                var arrow = Keep(HoloShapes.Chevron(), made);
                mark.Body = Shape("You", sceneRoot, arrow, Ink(Palette.White, 1f, false, made), mark.At, turned, Vector3.one * (size * 1.5f), made, 4);
                Shape("You edge", mark.Body.transform, arrow, Ink(Palette.Space, .9f, false, made), mark.At, turned, Vector3.one, made, 3).transform.localScale = Vector3.one * 1.4f;
            }
            else mark.Body = Shape("Hidden place", sceneRoot, Keep(HoloShapes.Gem(), made), Ink(colour, 1f, false, made), mark.At, Quaternion.Euler(0f, 20f, 0f), Vector3.one * (size * .7f), made, 3);
            mark.Scale = mark.Body.transform.localScale;
            mark.Box = BoxOf(mark.Body);
            mark.Ringed = Mathf.Max(size * .48f, .09f * radius);
            mark.Ring = Shape("Foot " + thing.Name, sceneRoot, ringMesh, Ink(colour, next ? 1f : .8f, true, made), foot, Quaternion.identity, Vector3.one * mark.Ringed, made, 1);
            if (next) mark.Glow = Shape("Foot glow", sceneRoot, cardMesh, Ink(Amber, .75f, true, made, glow: true), foot, Quaternion.Euler(90f, 0f, 0f), Vector3.one * (mark.Ringed * 3.2f), made, 1);
            var turn = picture.Camera.transform.rotation;
            var height = mark.At.y - foot.y;
            mark.Tether = Shape("Tether", sceneRoot, cardMesh, Ink(colour, next ? .8f : .4f, true, made), foot + Vector3.up * (height / 2f), Quaternion.Euler(0f, turn.eulerAngles.y, 0f), new Vector3(.008f * radius, height, 1f), made, 1);
            return mark;
        }

        /// <summary>A thing's real model, finished like every model, scaled to <paramref name="size"/> across and set with its bottom at the mark's place.</summary>
        void Model3D(Mark mark, TableThing thing, GameObject model, float size)
        {
            var go = Object.Instantiate(model, room, false);
            go.name = "Thing " + thing.Name;
            made.Add(go);
            ModelParts.Fill(go, set.parts);
            if (thing.Kind != TableKind.Station && thing.Kind != TableKind.Rock && thing.Kind != TableKind.Jump) ModelParts.Mount(go, set.parts, "engine_", "part:thruster");
            ModelParts.Show(go, Side.Outside, detail: true);
            WorldLook.Finish(go);
            Dress(go, thing, tuning, made);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            var yaw = thing.Kind == TableKind.Station ? 0f : thing.Kind == TableKind.Miners ? -55f : thing.Kind == TableKind.Player ? -70f : thing.Kind == TableKind.Foe ? 125f : 25f;
            go.transform.rotation = Quaternion.LookRotation(-back, Vector3.up) * Quaternion.Euler(0f, yaw, 0f);
            var box = ModelParts.BoundsOf(go);
            var wide = Mathf.Max(box.size.x, box.size.z, 1e-4f);
            go.transform.localScale *= size / wide;
            if (thing.Kind == TableKind.Rock) Shrink(go);
            box = ModelParts.BoundsOf(go);
            go.transform.position += mark.At - new Vector3(box.center.x, box.min.y, box.center.z);
            mark.Body = go;
            mark.At = go.transform.position;
        }

        /// <summary>The ores' materials draw a pattern of a fixed size in the world (GD/Mat/*): on a rock this small one crack would cover it all, so the pattern shrinks with the rock.</summary>
        void Shrink(GameObject rock)
        {
            var small = Mathf.Max(1e-4f, rock.transform.lossyScale.x);
            foreach (var r in rock.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (var i = 0; i < mats.Length; i++)
                {
                    if (!mats[i] || !mats[i].HasProperty("_Scale")) continue;
                    mats[i] = new Material(mats[i]) { hideFlags = HideFlags.HideAndDontSave };
                    mats[i].SetFloat("_Scale", mats[i].GetFloat("_Scale") / small);
                    made.Add(mats[i]);
                }
                r.sharedMaterials = mats;
            }
        }

        /// <summary>A thing's own colours on its model: an enemy's red, the miners' and the player's paint, the ore's glowing veins, the moving star of a fuel cell. The materials made are added to <paramref name="made"/>.</summary>
        internal static void Dress(GameObject go, TableThing thing, HoloTuning tuning, List<Object> made)
        {
            if (thing.Kind == TableKind.Foe && Hex(tuning.FoeColor, out var red) && Hex(tuning.FoeAccent, out var trim)) ShipPaint.Apply(go, new PaintColours(red, trim));
            if (thing.Kind == TableKind.Jump) CellStar.Light(go);
            if ((thing.Kind == TableKind.Miners || thing.Kind == TableKind.Player) && Hex(thing.Colour, out var main) && Hex(thing.Accent, out var accent)) ShipPaint.Apply(go, new PaintColours(main, accent));
            if (thing.Kind == TableKind.Rock && Hex(thing.Colour, out var ore)) Veins(go, ore, made);
        }

        static bool Hex(string text, out Color32 colour)
        {
            var ok = ColorUtility.TryParseHtmlString(text, out var c);
            colour = c;
            return ok;
        }

        /// <summary>The ore's colour in the rock's veins, as a rock in space glows (the Mining View's rule).</summary>
        static void Veins(GameObject rock, Color ore, List<Object> made)
        {
            foreach (var pair in ModelTint.Own(rock, "vein", "vein_hot", "vein_dark"))
            {
                var dark = pair.Key == "vein_dark";
                ModelTint.Glow(pair.Value, dark ? ore * .35f : ore);
                ModelTint.Surface(pair.Value, ore * (dark ? .1f : .06f));
                made.Add(pair.Value);
            }
        }

        /// <summary>The room a body takes in the picture.</summary>
        Rect BoxOf(GameObject body)
        {
            var b = body.GetComponentInChildren<MeshFilter>() ? ModelParts.BoundsOf(body) : new Bounds(body.transform.position, Vector3.zero);
            float x0 = 2f, x1 = -1f, y0 = 2f, y1 = -1f;
            for (var i = 0; i < 8; i++)
            {
                var v = picture.Where(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z));
                x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
            }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }
    }
}

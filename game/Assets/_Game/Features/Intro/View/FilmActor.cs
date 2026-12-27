using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Intro.Sim;
using UnityEngine;

namespace GD.Features.Intro.View
{
    /// <summary>One thing on the film's stage: a pivot that moves and turns, under it the game's model made as the game makes it (library parts, thrusters, its gun, the finish) or a prop.</summary>
    sealed class FilmActor
    {
        FilmThing thing;
        FilmProp prop;
        Exhaust fire;
        Vector3 jitter;
        int index, copy;

        public string Model => thing.Model;
        public Transform Pivot { get; private set; }
        /// <summary>Its first laser slot (null: it has none).</summary>
        public Transform Laser { get; private set; }

        /// <summary>Builds the thing under <paramref name="parent"/> (which stands at the world's origin while it is built, so the model's box can be measured); null when its model is not in the sets.</summary>
        public static FilmActor Make(FilmThing thing, int index, int copy, Transform parent, Func<string, GameObject> models, GameObject parts, FilmMeshes meshes)
        {
            var isProp = thing.Model.StartsWith(IntroFeature.PropPrefix, StringComparison.Ordinal);
            var model = isProp ? null : models(thing.Model);
            if (!isProp && !model) { Debug.LogError($"Intro: no model \"{thing.Model}\": run IntroSetup (Features/Intro/Editor)"); return null; }
            var actor = new FilmActor { thing = thing, index = index, copy = copy, Pivot = new GameObject(thing.Model).transform };
            actor.Pivot.SetParent(parent, false);
            actor.jitter = new Vector3(FilmTime.Chance(index, copy, 1) - .5f, FilmTime.Chance(index, copy, 2) - .5f, FilmTime.Chance(index, copy, 3) - .5f) * thing.Scatter;
            if (isProp) actor.prop = FilmProp.Make(thing.Model, actor.Pivot, thing.Size, meshes);
            else actor.Body(model, models, parts, meshes);
            return actor;
        }

        void Body(GameObject model, Func<string, GameObject> models, GameObject parts, FilmMeshes meshes)
        {
            var body = UnityEngine.Object.Instantiate(model, Pivot, false);
            body.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ModelParts.Fill(body, parts);
            ModelParts.Mount(body, parts, "engine_", "part:thruster");
            var gun = thing.Gun != null ? models(thing.Gun) : null;
            foreach (var node in body.GetComponentsInChildren<Transform>(true))
            {
                if (!ModelParts.IsAnchor(node.name, "laser_")) continue;
                if (!Laser) Laser = node;
                if (!gun) continue;
                var made = UnityEngine.Object.Instantiate(gun, node, false);
                made.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                made.transform.localScale = Vector3.one;
                ModelParts.Fill(made, parts);
            }
            ModelParts.Show(body, thing.Inside ? Side.Inside : Side.Outside, detail: true);
            WorldLook.Finish(body);
            var tint = thing.Tint == null ? Color.white : FilmTime.Colour(thing.Tint);
            if (PlanetLook.Dress(body, thing.Model, tint, 0f, thing.Model) is { } planet) meshes.Keep(planet);
            else if (thing.Tint != null) Tint(body, tint, meshes);
            if (thing.Thrust > 0f) fire = Exhaust.Fit(body);
            var box = BoxOf(body);
            var longest = Mathf.Max(box.size.x, Mathf.Max(box.size.y, box.size.z));
            var scale = thing.Size > 0f && longest > 0f ? thing.Size / longest : 1f;
            if (thing.Count > 1) scale *= .75f + .5f * FilmTime.Chance(index, copy, 4);
            body.transform.localPosition = thing.Origin ? Vector3.zero : -box.center;
            Pivot.localScale = Vector3.one * scale;
        }

        /// <summary>The box of what is drawn of the model (its own origin counts only when it lies inside).</summary>
        static Bounds BoxOf(GameObject body)
        {
            var box = new Bounds();
            var any = false;
            foreach (var r in body.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue;
                if (any) box.Encapsulate(r.bounds); else { box = r.bounds; any = true; }
            }
            return box;
        }

        /// <summary>Gives the body its own copies of its materials, their colour and glow multiplied; of an ore rock only the ore's (the veins), as in the game.</summary>
        static void Tint(GameObject body, Color by, FilmMeshes meshes)
        {
            var copies = new Dictionary<Material, Material>();
            var ore = false;
            foreach (var r in body.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) ore |= m && m.name.StartsWith("vein", System.StringComparison.Ordinal);
            foreach (var r in body.GetComponentsInChildren<Renderer>(true))
            {
                var materials = r.sharedMaterials;
                for (var i = 0; i < materials.Length; i++)
                {
                    var from = materials[i];
                    if (!from || !from.HasProperty("baseColorFactor") || (ore && !from.name.StartsWith("vein", System.StringComparison.Ordinal))) continue;
                    if (!copies.TryGetValue(from, out var to))
                    {
                        to = copies[from] = meshes.Keep(new Material(from));
                        to.SetColor("baseColorFactor", from.GetColor("baseColorFactor") * by);
                        if (!ore && from.HasProperty("roughnessFactor")) to.SetFloat("roughnessFactor", 1f);   // a big stone this near shows the key light as a bald spot
                        if (from.HasProperty("emissiveFactor")) to.SetColor("emissiveFactor", from.GetColor("emissiveFactor") * by);
                    }
                    materials[i] = to;
                }
                r.sharedMaterials = materials;
            }
        }

        public void Pose(float seconds, float time)
        {
            var through = FilmTime.Through(thing.Move, seconds, time, copy * thing.Stagger);
            var gone = thing.Count > 1 && thing.Stagger > 0f && (through <= 0f || through >= 1f);   // a piece of a stream that has not left or has arrived
            var shown = !gone && FilmTime.Within(thing.Shown, time);
            Pivot.gameObject.SetActive(shown);
            if (!shown) return;
            var from = FilmTime.Place(thing.At) + jitter;
            var at = thing.To == null ? from : Vector3.Lerp(from, FilmTime.Place(thing.To), FilmTime.Ease(through));
            var yaw = Mathf.LerpAngle(thing.Yaw, thing.YawTo, FilmTime.Ease(FilmTime.Through(thing.Turn, seconds, time))) + thing.Spin * time;
            var tumble = thing.Count > 1 ? thing.Spin * time * (.4f + FilmTime.Chance(index, copy, 5)) : 0f;   // the pieces of a stream roll as they go
            Pivot.SetLocalPositionAndRotation(at, Quaternion.Euler(thing.Tilt + tumble, yaw + (thing.Count > 1 ? 360f * FilmTime.Chance(index, copy, 6) : 0f), 0f));
            prop?.Pose(through, time);
            if (!fire) return;
            fire.Thrust = thing.Thrust * Mathf.Clamp01((time - thing.ThrustAt) / .35f);
            fire.Refresh();
        }
    }
}

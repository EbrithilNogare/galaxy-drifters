using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Intro.Sim;
using UnityEngine;

namespace GD.Features.Intro.View
{
    /// <summary>The film's 3D picture: a stage of Core.View's <see cref="ShipPicture"/> (its own layer, camera and texture) with a star background, on which one shot at a time is built from the data
    /// (<see cref="Build"/>: its models, props, lamps and effects) and posed at a moment (<see cref="Pose"/>). A cut destroys the shot before and builds the next.</summary>
    public sealed class FilmStage : IDisposable
    {
        /// <summary>The picture shape the shots' field of view is written for: a narrower one opens the view so nothing leaves at the sides.</summary>
        const float DesignAspect = 16f / 9f;

        readonly ShipPicture picture;
        readonly Func<string, GameObject> models;
        readonly GameObject parts;
        readonly Mesh starMesh;          // the background's own: freed with the stage
        readonly Material starMaterial;
        readonly FilmMeshes meshes = new FilmMeshes();
        readonly List<FilmActor> actors = new List<FilmActor>();
        GameObject root;
        FilmShot shot;
        FilmEffects effects;

        public RenderTexture Texture => picture.Texture;
        /// <summary>How many things stand on the stage now (copies counted each).</summary>
        public int Things => actors.Count;

        FilmStage(ShipPicture picture, NebulaTuning sky, Func<string, GameObject> models, GameObject parts)
        {
            this.picture = picture; this.models = models; this.parts = parts;
            var stars = Starfield.Create(null, 11, 2600);
            picture.Put(stars.gameObject);
            starMesh = stars.GetComponent<MeshFilter>().sharedMesh;
            starMaterial = stars.GetComponent<MeshRenderer>().sharedMaterial;
            picture.Put(Nebula.Create(null, sky).gameObject);
            picture.Camera.enabled = Application.isPlaying;   // while playing it draws itself every frame; an editor picture asks (Pose)
        }

        /// <summary>A stage of that many pixels, both sides scaled down alike when the longer one is over <paramref name="longest"/>; null when every picture layer is taken.</summary>
        public static FilmStage Make(ViewContext view, int width, int height, int longest, Func<string, GameObject> models, GameObject parts)
        {
            var k = Mathf.Min(1f, (float)longest / Mathf.Max(width, height));
            var picture = ShipPicture.Stage(view, "Intro film", Mathf.RoundToInt(width * k), Mathf.RoundToInt(height * k), longest);
            return picture == null ? null : new FilmStage(picture, LightTuning.Of(view.Data).Nebula, models, parts);
        }

        /// <summary>Takes the last shot down and builds this one, at its first moment.</summary>
        public void Build(FilmShot next)
        {
            Strike();
            shot = next;
            root = new GameObject("shot " + shot.Id);
            for (var i = 0; i < shot.Things.Length; i++)
                for (var c = 0; c < shot.Things[i].Count; c++)
                    if (FilmActor.Make(shot.Things[i], i, c, root.transform, models, parts, meshes) is { } actor) actors.Add(actor);
            foreach (var l in shot.Lights)
            {
                var go = new GameObject("lamp");
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = FilmTime.Place(l.At);
                var light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = FilmTime.Colour(l.Color);
                light.intensity = l.Intensity;
                light.range = l.Range;
                light.shadows = LightShadows.None;
            }
            effects = new FilmEffects(shot, root.transform, meshes);
            picture.Put(root);
        }

        /// <summary>The shot at <paramref name="time"/> seconds: everything in its place, the camera on its way; an editor picture is drawn at once.</summary>
        public void Pose(float time)
        {
            if (shot == null) return;
            foreach (var actor in actors) actor.Pose(shot.Seconds, time);
            var c = shot.Camera;
            var origin = picture.Copy.transform.position;
            var k = FilmTime.Ease(Mathf.Clamp01(time / shot.Seconds));
            var eye = origin + Vector3.Lerp(FilmTime.Place(c.From), FilmTime.Place(c.To), k) + Shake(time);
            var look = origin + Vector3.Lerp(FilmTime.Place(c.LookFrom), FilmTime.Place(c.LookTo), k);
            var camera = picture.Camera;
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye, Vector3.up));
            var narrow = picture.Aspect < DesignAspect;
            camera.fieldOfView = narrow ? 2f * Mathf.Atan(Mathf.Tan(c.Fov * Mathf.Deg2Rad / 2f) * DesignAspect / picture.Aspect) * Mathf.Rad2Deg : c.Fov;
            effects.Draw(time, camera, origin, Muzzle);
            if (!Application.isPlaying && ShipPicture.CanDraw) camera.Render();
        }

        /// <summary>A hit shakes the camera for a moment, as much as it is big.</summary>
        Vector3 Shake(float time)
        {
            var shake = Vector3.zero;
            foreach (var b in shot.Blasts)
            {
                var age = time - b.Time;
                if (age < 0f || age > .3f || b.Size < 2f) continue;   // a module clicking in does not
                shake += new Vector3(Mathf.Sin(age * 95f), Mathf.Sin(age * 71f + 1f), 0f) * (.05f * b.Size * (1f - age / .3f));
            }
            return shake;
        }

        /// <summary>Where a beam leaves the ship of this model name: just ahead of its laser slot.</summary>
        Vector3 Muzzle(string model)
        {
            foreach (var a in actors)
                if (a.Model == model && a.Laser) return a.Laser.position + a.Pivot.TransformDirection(Vector3.back) * .55f;   // a model's nose points at -z
            return picture.Copy.transform.position;
        }

        void Strike()
        {
            actors.Clear();
            if (root) { root.SetActive(false); ModelTint.Remove(root); root = null; }
            meshes.Clear();
            effects = null;
            shot = null;
        }

        public void Dispose()
        {
            Strike();
            picture.Dispose();
            ModelTint.Remove(starMesh);
            ModelTint.Remove(starMaterial);
        }
    }
}

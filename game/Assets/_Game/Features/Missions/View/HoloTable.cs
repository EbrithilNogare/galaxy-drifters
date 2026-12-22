using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GD.Features.Missions.View
{
    /// <summary>The 3D picture of the Missions screen (the user's pick "Holo table"): the projector table table_holo.glb (art/specs/table_holo.md) from <see cref="ModelSet"/> Resources/MissionsModels.asset
    /// (Features/Missions/Editor/MissionsSetup), finished like every model, lit by its own lamps, seen from the front and above, and over its anchor "holo" the hologram of a <see cref="TableScene"/>
    /// (HoloTable.Hologram.cs, HoloTable.Course.cs). It builds itself in <see cref="HoloTuning.RebuildSeconds"/>, then is drawn only when something changes, and at most <see cref="HoloTuning.DashFps"/>
    /// times a second while the course's dashes run. It says where each thing is in the picture (<see cref="Box"/>, <see cref="Top"/>) and which one a press hits (<see cref="Hit"/>).</summary>
    sealed partial class HoloTable : IDisposable
    {
        public const string Models = "MissionsModels", Model = "table_holo";
        /// <summary>The model's metres in one cell (design/gdd-data.js art.scale.cell).</summary>
        const float CellMetres = 7.27f;

        readonly ViewContext view;
        readonly ShipPicture picture;
        readonly ModelSet set;
        readonly HoloTuning tuning;
        readonly Transform room;
        readonly Lamps lamps;
        readonly float cell, radius;
        readonly Vector3 back, right, origin, hub;   // away from the camera, to its right, the disc's middle and the table's anchor under it
        float age, sinceDrawn;
        int dirty = 2;

        public RenderTexture Texture => picture.Texture;
        public int PixelsW => picture.Texture.width;
        public int PixelsH => picture.Texture.height;

        /// <summary>How many times the picture was asked to be drawn (the tests count frames with it).</summary>
        public int Draws { get; private set; }

        /// <summary>Null when the table's model is missing from the build (MissionsSetup not run) or no picture layer is free.</summary>
        public static HoloTable Make(ViewContext view, int pixelsW, int pixelsH)
        {
            var set = Resources.Load<ModelSet>(Models);
            var model = set ? set.Find(Model) : null;
            if (!model) { Debug.LogError($"Missions: Resources/{Models}.asset has no {Model}: run MissionsSetup (Features/Missions/Editor)"); return null; }
            var fit = Mathf.Min(1f, (float)ShipPicture.MaxSide / Mathf.Max(pixelsW, pixelsH));   // both sides alike: one side cut alone would stretch the room
            var picture = ShipPicture.OfModel(view, model, set.parts, "Mission table", Mathf.RoundToInt(pixelsW * fit), Mathf.RoundToInt(pixelsH * fit));
            return picture == null ? null : new HoloTable(view, picture, set);
        }

        HoloTable(ViewContext view, ShipPicture picture, ModelSet set)
        {
            this.view = view; this.picture = picture; this.set = set;
            tuning = HoloTuning.Of(view.Data);
            room = picture.Copy.transform;
            room.rotation = Facing(LightTuning.Of(view.Data));
            Transform anchor = null;
            var racks = Vector3.zero; var n = 0;
            foreach (var t in room.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("holo", StringComparison.Ordinal)) anchor = t;
                if (t.name.StartsWith("light_hall_", StringComparison.Ordinal)) { racks += t.position; n++; }
            }
            cell = room.lossyScale.x;
            hub = anchor ? anchor.position : room.position + Vector3.up * (.2f * cell);
            var away = n > 0 ? racks / n - hub : room.rotation * Vector3.back;
            away.y = 0f;
            back = away.sqrMagnitude > 1e-8f ? away.normalized : Vector3.forward;
            right = Vector3.Cross(Vector3.up, back);
            radius = tuning.DiscMetres / CellMetres * cell;
            origin = hub + Vector3.up * (tuning.FloatMetres / CellMetres * cell);
            // no lamp over the well: it lies on the black bottom as one big pale spot under the hologram and washes the things out
            foreach (var t in room.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("light_cool", StringComparison.Ordinal)) t.name = "dark_cool";
            lamps = Lamps.Of(view.Data, room, cell, picture.Layer);
            Frame();
            BuildBase();
        }

        /// <summary>A quarter turn of the room so the game's sun (data/light.json) shines from behind the camera, as the Lab's and the hall's are turned: facing into it the floor mirrors a broad glare.</summary>
        static Quaternion Facing(LightTuning light)
        {
            var travel = Quaternion.Euler(light.SunPitch, light.SunYaw, 0f) * Vector3.forward;
            var yaw = Mathf.Atan2(-travel.x, -travel.z) * Mathf.Rad2Deg;
            return Quaternion.Euler(0f, Mathf.Round(yaw / 90f) * 90f, 0f);
        }

        /// <summary>The camera in front of the table, tilted down: the disc and what stands on it fill the picture but for room at the sides and on top for the plates; the table and the room run off its edges.</summary>
        void Frame()
        {
            var cam = picture.Camera;
            cam.orthographic = false;
            cam.fieldOfView = tuning.Fov;
            var dark = FrameStyle.Screen.Fill;
            cam.backgroundColor = new Color32(dark.r, dark.g, dark.b, 255);
            if (WorldLook.Grades) cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var tilt = tuning.Tilt * Mathf.Deg2Rad;
            var forward = Vector3.down * Mathf.Sin(tilt) + back * Mathf.Cos(tilt);
            cam.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            const int n = 24;
            var points = new Vector3[2 * n];
            for (var k = 0; k < n; k++)
            {
                var a = 2f * Mathf.PI * k / n;
                var flat = right * Mathf.Cos(a) + back * Mathf.Sin(a);
                points[k] = origin + flat * radius;
                points[n + k] = origin + flat * (radius * tuning.Edge) + Vector3.up * (radius * .24f);   // the height of what stands there
            }
            float x0 = .17f, x1 = .83f, y0 = .05f, y1 = .9f;   // y from the bottom
            var target = origin;
            var distance = radius * 8f;
            var tan = Mathf.Tan(tuning.Fov * 0.5f * Mathf.Deg2Rad);
            cam.nearClipPlane = radius * .1f; cam.farClipPlane = radius * 100f;
            for (var round = 0; round < 24; round++)
            {
                cam.transform.position = target - forward * distance;
                float lx = 1f, hx = 0f, ly = 1f, hy = 0f;
                foreach (var p in points)
                {
                    var v = picture.Where(p);   // y from the top
                    lx = Mathf.Min(lx, v.x); hx = Mathf.Max(hx, v.x); ly = Mathf.Min(ly, 1f - v.y); hy = Mathf.Max(hy, 1f - v.y);
                }
                var grow = Mathf.Max((hx - lx) / (x1 - x0), (hy - ly) / (y1 - y0));
                var across = 2f * distance * tan;
                target -= cam.transform.right * (((x0 + x1) - (lx + hx)) * 0.5f * across * cam.aspect) + cam.transform.up * (((y0 + y1) - (ly + hy)) * 0.5f * across);
                distance *= Mathf.Lerp(1f, grow, 0.8f);
            }
            cam.transform.position = target - forward * distance;
            cam.nearClipPlane = distance * .2f; cam.farClipPlane = distance * 4f;   // the room is all within: thin lit lines stay on their surfaces
        }

        /// <summary>A point of the disc (shares of its radius: x east, y north) in the world, <paramref name="lift"/> radii over it.</summary>
        Vector3 On(Vec2 disc, float lift = 0f) => origin + (right * disc.X + back * disc.Y) * radius + Vector3.up * (lift * radius);

        /// <summary>One frame: the hologram builds itself, the course's dashes run. Draws when something changed.</summary>
        public void Frame(float dt)
        {
            var building = age < tuning.RebuildSeconds;
            if (building) { age = Mathf.Min(tuning.RebuildSeconds, age + dt); Grow(); dirty = 2; }
            sinceDrawn += dt;
            if (dirty > 0 || (Running && sinceDrawn >= 1f / tuning.DashFps)) Draw();
        }

        /// <summary>Shows the hologram as it stands <paramref name="seconds"/> into its building (negative: all built), for the pictures.</summary>
        public void Pose(float seconds)
        {
            age = seconds < 0f ? tuning.RebuildSeconds : Mathf.Min(seconds, tuning.RebuildSeconds);
            Grow();
            Draw();
        }

        /// <summary>Renders the picture now.</summary>
        public void Draw()
        {
            dirty = Mathf.Max(0, dirty - 1);
            sinceDrawn = 0f;
            Draws++;
            if (ShipPicture.CanDraw) picture.Camera.Render();
        }

        /// <summary>The camera of the picture (the tests measure with it).</summary>
        public Camera Camera => picture.Camera;

        public void Dispose()
        {
            Clear();
            ClearBase();
            lamps.Dispose();
            picture.Dispose();
        }

        static void Kill(UnityEngine.Object o) { if (!o) return; if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }
    }
}

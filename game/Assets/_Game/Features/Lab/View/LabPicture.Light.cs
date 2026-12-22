using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>The Lab's own light (data/labview.json, decisions 2026-12-22: Night shift): a dark room with lamps over the machines. They shine only while the picture is taken, so nothing else in the world gets their light.</summary>
    sealed partial class LabPicture
    {
        readonly List<Light> spots = new List<Light>();

        /// <summary>Hangs the lamps over the room: called once, after the camera is set (it says which way is right).</summary>
        void Hang()
        {
            lamps.Gain("gas", look.TankLamps);
            lamps.Gain("gas", look.RoomLamps, true);
            PictureStudio.Around(picture.Camera, Lit, Unlit);
            var room = Node("lab_room");
            if (!room || !room.TryGetComponent<Renderer>(out var body) || Metre <= 0f) return;
            var box = body.bounds;
            var right = picture.Camera.transform.right;
            float wide = Mathf.Abs(Vector3.Dot(box.size, right)), deep = Mathf.Abs(Vector3.Dot(box.size, front));
            Vector3 At(float x, float y, float up) => box.center + right * ((x - .5f) * wide) + front * ((y - .5f) * deep) + Vector3.up * (up * Metre - box.extents.y);
            foreach (var s in look.Spots)
            {
                var from = At(s.X, s.Y, s.Up);
                var way = At(s.ToX, s.ToY, s.ToUp) - from;
                var light = new GameObject("lab spot") { layer = picture.Layer }.AddComponent<Light>();
                light.transform.SetParent(picture.Copy.transform, true);
                light.transform.SetPositionAndRotation(from, Quaternion.LookRotation(way, front));
                light.type = LightType.Spot;
                light.spotAngle = s.Cone; light.innerSpotAngle = s.Cone * .35f;
                light.color = ColorUtility.TryParseHtmlString(s.Colour, out var c) ? c : Color.white;
                light.range = way.magnitude * 3f;
                light.intensity = s.Light * way.sqrMagnitude;   // the light falls with the square of the way: the data says what arrives
                light.shadows = LightShadows.None;
                light.enabled = false;
                spots.Add(light);
            }
        }

        void Lit()
        {
            WorldLook.Dim(look.Ambient, look.Sun, look.Reflect);
            Shine(true);
        }

        void Unlit()
        {
            Shine(false);
            WorldLook.Undim();
        }

        void Shine(bool on) { foreach (var s in spots) if (s) s.enabled = on; }

        /// <summary>The lamps over the machines (the tests read them).</summary>
        public IReadOnlyList<Light> Spots => spots;
    }
}

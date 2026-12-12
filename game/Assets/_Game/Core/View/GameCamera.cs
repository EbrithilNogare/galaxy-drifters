using GD.Core.Sim;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>The game camera (docs/design/06-art-style.md → Camera and light): perspective, above and a little behind
    /// (south of) the point it looks at, about 24° from straight down, north up, a fixed height that the player's zoom scales (<see cref="Zoom"/>); space black behind
    /// the starfield. Following the ship is the flight feature's: its View calls <see cref="LookAt"/> every frame.</summary>
    public sealed class GameCamera : MonoBehaviour
    {
        // art.camera in design/gdd-data.js, in grid cells (1 world unit = 1 cell): atan(30 / 68) = 23.8°. Into data/ with the art topic.
        public const float Fov = 40f, Height = 68f, Back = 30f;
        static readonly Color Space = new Color32(0x07, 0x08, 0x0b, 0xff);

        public Camera Camera { get; private set; }
        /// <summary>The point on the play plane the camera looks at (Unity world space).</summary>
        public Vector3 Focus { get; private set; }

        public static GameCamera Create(Transform parent = null)
        {
            var go = new GameObject("Camera");
            go.transform.SetParent(parent, false);
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Space;
            cam.fieldOfView = Fov;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 1000f;
            go.tag = "MainCamera";
            var self = go.AddComponent<GameCamera>();
            self.Camera = cam;
            self.LookAt(Vector3.zero);
            self.Zoomer = go.AddComponent<CameraZoom>();
            Starfield.Create(go.transform);
            return self;
        }

        /// <summary>How far the camera is from the plane, as a share of its normal distance (the angle stays): 1 = the start, the player's wheel and pinch change it
        /// (<see cref="CameraZoom"/>) between <see cref="ZoomMin"/> and <see cref="ZoomMax"/>, data/camera.json.</summary>
        public float Zoom { get; private set; } = 1f;
        public float ZoomMin { get; private set; } = 1f;
        public float ZoomMax { get; private set; } = 1f;
        public float WheelStep { get; private set; } = 0.12f;
        public CameraZoom Zoomer { get; private set; }

        /// <summary>The limits of the zoom, from the data; a camera that was not given any stays at 1.</summary>
        public void UseTuning(CameraTuning t)
        {
            ZoomMin = t.ZoomMin; ZoomMax = t.ZoomMax; WheelStep = t.WheelStep;
            SetZoom(Zoom);
        }

        /// <summary>Zooms to this, kept inside the limits; returns what it became. Takes effect at the next <see cref="LookAt"/>.</summary>
        public float SetZoom(float zoom)
        {
            Zoom = Mathf.Clamp(zoom, ZoomMin, ZoomMax);
            LookAt(Focus);
            return Zoom;
        }

        public void LookAt(Vector3 focus)
        {
            focus.y = 0f;   // it looks at the play plane, whatever height the thing it follows is drawn at
            Focus = focus;
            transform.position = focus + new Vector3(0f, Height, -Back) * Zoom;
            transform.rotation = Quaternion.LookRotation(focus - transform.position, Vector3.up);
        }

        /// <summary>Where a screen point (pixels) lands on the flat plane <paramref name="height"/> cells above the play plane, in Sim units: a thing drawn that high is
        /// under the pointer where the pointer meets its own plane (data/heights.json). False when the ray misses it.</summary>
        public bool ToPlane(Vector2 screen, out Vec2 point, float height = 0f)
        {
            var ray = Camera.ScreenPointToRay(screen);
            point = default;
            if (ray.direction.y > -1e-4f) return false;
            var at = ray.origin + ray.direction * ((height - ray.origin.y) / ray.direction.y);
            point = SimSpace.ToSim(at);
            return true;
        }
    }

    /// <summary>The Sim's flat plane in Unity's world: Sim x → Unity x, Sim y (up the screen, north) → Unity z, height 0.</summary>
    public static class SimSpace
    {
        public static Vector3 ToWorld(Vec2 p) => new Vector3(p.X, 0f, p.Y);
        public static Vec2 ToSim(Vector3 p) => new Vec2(p.x, p.z);

        /// <summary>The models' nose points along -Z in Unity (glTFast turns the Blender kit's export round), so a heading of north needs half a turn.</summary>
        public const float ModelYaw = 180f;

        /// <summary>The rotation of a ship model whose nose points at <paramref name="heading"/> (radians from east toward north, the Sim's).</summary>
        public static Quaternion Facing(float heading) => Quaternion.Euler(0f, 90f - heading * Mathf.Rad2Deg + ModelYaw, 0f);

        /// <summary>A body where the View draws it: between its last two ticks.</summary>
        public static Vector3 Drawn(in Body b, float alpha) => ToWorld(b.Prev + (b.Pos - b.Prev) * alpha);
    }
}

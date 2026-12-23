using GD.Core.Sim;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>The game camera (docs/design/06-art-style.md → Camera and light): perspective, above and a little behind
    /// (south of) the point it looks at, about 24° from straight down, north up, a fixed height that the player's zoom scales (<see cref="Zoom"/>); space black behind
    /// the starfield. Following the ship is the flight feature's: its View calls <see cref="LookAt"/> every frame.</summary>
    public sealed class GameCamera : MonoBehaviour
    {
        // art.camera in design/gdd-data.js, in grid cells (1 world unit = 1 cell): atan(30 / 68) = 23.8°. The numbers are Core's CameraRig.
        public const float Fov = CameraRig.Fov, Height = CameraRig.Height, Back = CameraRig.Back;
        static readonly Color Space = new Color32(0x07, 0x08, 0x0b, 0xff);

        public Camera Camera { get; private set; }
        /// <summary>The point on the play plane the camera looks at (Unity world space).</summary>
        public Vector3 Focus { get; private set; }
        /// <summary>The focus and the camera's place that the sky (planets, suns) is laid out for: the camera's own, except while it has risen (<see cref="Rise"/>): then the sky stays with the system and falls behind.</summary>
        public Vector3 SkyFocus { get; private set; }
        public Vector3 SkyEye { get; private set; }

        public static GameCamera Create(Transform parent = null)
        {
            var go = new GameObject("Camera");
            go.transform.SetParent(parent, false);
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Space;
            cam.fieldOfView = Fov;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = CameraRig.Far;   // the planets and the sun lie far down (data/layers.json push)
            go.tag = "MainCamera";
            var self = go.AddComponent<GameCamera>();
            self.Camera = cam;
            self.LookAt(Vector3.zero);
            self.Zoomer = go.AddComponent<CameraZoom>();
            Starfield.Create(go.transform);
            return self;
        }

        /// <summary>How far the camera is from the plane, as a share of its normal distance (the angle stays): 1 = the normal height, the game starts at <see cref="ZoomMax"/>
        /// (data/camera.json) and the player's wheel and pinch change it (<see cref="CameraZoom"/>) down to <see cref="ZoomMin"/>, which follows the flown ship (<see cref="FitShip"/>).</summary>
        public float Zoom { get; private set; } = 1f;
        public float ZoomMin { get; private set; } = 1f;
        public float ZoomMax { get; private set; } = 1f;
        /// <summary>The zoom's data (data/camera.json); null for a camera that was not given any.</summary>
        public CameraTuning Tuning => tuning;
        public CameraZoom Zoomer { get; private set; }

        CameraTuning tuning;
        float lift;   // how high the flown ship is drawn above the plane (FitShip)

        /// <summary>The furthest zoom and the wheel's numbers, from the data, and the start: fully zoomed out. A camera that was not given any stays at 1.</summary>
        public void UseTuning(CameraTuning t)
        {
            tuning = t; ZoomMax = t.ZoomMax;
            SetZoom(ZoomMax);
        }

        /// <summary>The closest zoom for the ship that is flown: its length (data/ships.json) fills <see cref="CameraTuning.Fill"/> of the screen's height, the ship drawn
        /// <paramref name="drawnHeight"/> above the plane. The zoom now is kept inside the new range. Called whenever the flown ship changes.</summary>
        public void FitShip(float length, float drawnHeight)
        {
            if (tuning == null) return;
            lift = drawnHeight;
            ZoomMin = Mathf.Min(tuning.ZoomMinFor(length, drawnHeight, Fov, Height, Back), ZoomMax);
            SetZoom(Zoom);
        }

        /// <summary>How many cells of the play plane this many pixels of a 1920 wide screen cover, sideways from the ship, when zoomed out all the way: how far a short sight (<see cref="Conditions.View"/>) reaches at most.</summary>
        public float Cells(float pixels) =>
            pixels / 1920f * 2f * Mathf.Tan(Fov * Mathf.Deg2Rad / 2f) * Camera.aspect * Mathf.Sqrt(Height * Height + Back * Back) * ZoomMax;

        /// <summary>Whether the player's ship sees a point of the plane: always, except beyond the short sight of a dark system. The maps show no ship and no rock that it does not see.</summary>
        public bool Sees(World world, int player, Vec2 point)
        {
            var view = world.Conditions.Has(player) ? world.Conditions.Get(player).View : 0f;
            return view <= 0f || !world.Bodies.Has(player) || (point - world.Bodies.Get(player).Pos).Length <= Cells(view);
        }

        /// <summary>Zooms to this, kept inside the limits; returns what it became. Takes effect at the next <see cref="LookAt"/>.</summary>
        public float SetZoom(float zoom)
        {
            Zoom = Mathf.Clamp(zoom, ZoomMin, ZoomMax);
            LookAt(Focus);
            return Zoom;
        }

        Vector3? held;

        /// <summary>True while the camera stays at one place whatever follows the ship (<see cref="Hold"/>).</summary>
        public bool Holding => held.HasValue;

        /// <summary>Keeps the camera on this point of the plane: every <see cref="LookAt"/> after it looks here instead (the flight feature's follow does not know, and need not), until <see cref="Release"/>. The ship's loss uses it to stay at the place.</summary>
        public void Hold(Vector3 at)
        {
            at.y = 0f;
            held = at;
            LookAt(at);
        }

        /// <summary>Lets <see cref="LookAt"/> follow again; the caller looks at the ship (nothing else moves the camera).</summary>
        public void Release() => held = null;

        public void LookAt(Vector3 focus)
        {
            if (held.HasValue) focus = held.Value;
            focus.y = 0f;   // it looks at the play plane, whatever height the thing it follows is drawn at
            Focus = focus;
            // The ship is drawn `lift` cells above the plane the camera looks at, so it shows above the middle of the screen, far above it when zoomed in. Moving the camera
            // north by lift·Back/Height (same angle) puts the ship's middle on the middle of the screen at every zoom; Focus stays the point of the plane under the ship.
            transform.position = focus + new Vector3(0f, Height, -Back) * Zoom + new Vector3(0f, 0f, CameraRig.Lift(lift));
            transform.rotation = Quaternion.LookRotation(new Vector3(0f, -Height, Back), Vector3.up);
            SkyFocus = focus; SkyEye = transform.position;
        }

        /// <summary>Looks at this point from any height, past the limits of the zoom and over a <see cref="Hold"/> (the flight between two systems rises far above the ship); <see cref="Zoom"/> stays, so the next <see cref="LookAt"/> is back where it was.</summary>
        public void Rise(Vector3 focus, float zoom)
        {
            focus.y = 0f;
            Focus = focus;
            transform.position = focus + new Vector3(0f, Height, -Back) * zoom + new Vector3(0f, 0f, CameraRig.Lift(lift));
            transform.rotation = Quaternion.LookRotation(new Vector3(0f, -Height, Back), Vector3.up);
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

        /// <summary>The same for the nose drawn between two ticks (<see cref="Heading.Blend"/>): the one place the View turns a ship's heading into its model.</summary>
        public static Quaternion Facing(float previous, float heading, float alpha) => Facing(Heading.Blend(previous, heading, alpha));

        /// <summary>A body where the View draws it: between its last two ticks.</summary>
        public static Vector3 Drawn(in Body b, float alpha) => ToWorld(b.Prev + (b.Pos - b.Prev) * alpha);
    }
}

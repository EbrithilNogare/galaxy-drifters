using GD.Core.Sim;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>The game camera (docs/design/06-art-style.md → Camera and light): perspective, above and a little behind
    /// (south of) the point it looks at, about 24° from straight down, fixed height, north up, no zoom; space black behind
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
            Starfield.Create(go.transform);
            return self;
        }

        public void LookAt(Vector3 focus)
        {
            Focus = focus;
            transform.position = focus + new Vector3(0f, Height, -Back);
            transform.rotation = Quaternion.LookRotation(focus - transform.position, Vector3.up);
        }

        /// <summary>Where a screen point (pixels) lands on the play plane, in Sim units; false when the ray misses it.</summary>
        public bool ToPlane(Vector2 screen, out Vec2 point)
        {
            var ray = Camera.ScreenPointToRay(screen);
            point = default;
            if (ray.direction.y > -1e-4f) return false;
            var at = ray.origin + ray.direction * (-ray.origin.y / ray.direction.y);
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

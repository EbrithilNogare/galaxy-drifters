using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Jump.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Jump.View
{
    /// <summary>The flight between two systems (docs/design/05-energy-flight.md → Jumps; the user's pick "Seen from far away", 10 s): the clock stands, the HUD is gone, the ship races off, the camera rises until the ship is a point with a long
    /// trail and whole suns pass below, and comes down again on the next system, where the ship brakes. It moves only what is drawn: the ship's model and the camera, after the features that put them on the ship (Flight, 110) and before those that
    /// follow the camera (Sol, 115; the dust, 120). The old game flies the first half out of the real system, the next one the second half into its own (<see cref="JumpArrival"/>); both draw <see cref="JumpPath"/>, so the picture goes on.</summary>
    [DefaultExecutionOrder(112)]
    public sealed class JumpFlight : MonoBehaviour
    {
        /// <summary>Its name in data/jump.json (<c>lookJump</c>).</summary>
        public const string Look = "flight";
        /// <summary>How far away the camera is at the top (times the normal height), and how far ahead the ship runs, in its own lengths.</summary>
        const float Top = 8f, Ahead = 1f;
        /// <summary>A frame counts as at most this long: a slow one (the next system being built) skips nothing.</summary>
        public const float LongestFrame = .1f;
        /// <summary>Seconds the ship takes to turn into the way it flies.</summary>
        const float Turning = .8f;

        ViewContext view;
        JumpPath path;
        JumpLights lights;
        Vector3 dir;
        float t, length;
        int frames;
        bool arriving, froze;
        readonly List<Canvas> hidden = new List<Canvas>();
        readonly List<Renderer> sky = new List<Renderer>();
        Dust[] dust;

        /// <summary>Where the flight is, in seconds.</summary>
        public float Time => t;
        public bool Arriving => arriving;
        /// <summary>True once it is over: the ship stands in the new system, or no system followed and the old game goes on.</summary>
        public bool Over { get; private set; }

        /// <param name="heading">The way it flies, in radians (east 0, north up).</param>
        /// <param name="from">0: out of this system; else the second of the flight at which this system's game was built, to fly into it.</param>
        public static JumpFlight Begin(ViewContext view, in JumpPath path, float heading, float length, float from = 0f)
        {
            var self = new GameObject("Jump flight").AddComponent<JumpFlight>();
            self.view = view; self.path = path; self.length = length; self.t = from; self.arriving = from > 0f;
            self.dir = new Vector3(Mathf.Cos(heading), 0f, Mathf.Sin(heading));
            self.lights = new JumpLights(self.transform, path);
            if (self.arriving && !view.Driver.Frozen) { view.Driver.Freeze(); self.froze = true; }   // nothing hunts a ship that is not there yet
            foreach (var s in FindObjectsByType<Starfield>(FindObjectsSortMode.None)) self.sky.AddRange(s.GetComponentsInChildren<Renderer>());
            self.dust = FindObjectsByType<Dust>(FindObjectsSortMode.None);
            view.Pointer?.LetGo();
            return self;
        }

        void LateUpdate() => Fly(Mathf.Min(UnityEngine.Time.unscaledDeltaTime, LongestFrame));

        /// <summary>One frame of it (tests and pictures call it).</summary>
        public void Fly(float dt)
        {
            if (Over) return;
            t += dt;
            // out: the next system is built at the half (App); when none comes the clock runs again and this game goes on. In: it ends standing.
            if (arriving ? t >= path.Seconds : !view.Driver.Frozen || t > path.Brake) { End(); return; }
            Draw();
        }

        void Draw()
        {
            Hide();
            var ship = view.Bodies.Of(view.Player);
            if (!ship) return;
            float v = path.Speed(t), up = path.Rise(t), zoom = view.Camera.Zoom;
            var at = ship.position;   // the features drew it where the Sim has it
            view.Camera.LookAt(at);   // the sky is laid out for the ship at its place
            var aim = new Vector3(at.x, 0f, at.z) + dir * (arriving ? path.Way(t) - path.Length : path.Way(t));
            ship.position = new Vector3(aim.x, at.y, aim.z) + dir * (path.Lean(t) * length * Ahead * (1f + 3f * up));
            var turned = JumpPath.Smooth(Mathf.Min(t, path.Seconds - t) / Turning);
            ship.rotation = Quaternion.Slerp(ship.rotation, SimSpace.Facing(Mathf.Atan2(dir.z, dir.x)), turned);
            if (ship.TryGetComponent<Exhaust>(out var fire)) fire.Thrust = t < path.Brake ? Mathf.Clamp01(t / .5f) : Mathf.Lerp(1f, .1f, (t - path.Brake) / .5f);
            var height = zoom * Mathf.Pow(Top / zoom, up);
            view.Camera.Rise(aim, height);
            view.Camera.Camera.farClipPlane = CameraFar * Mathf.Max(1f, height / 2f);
            lights.Set(path, t, aim, ship.position, length / 2f, dir, height * new Vector2(GameCamera.Height, GameCamera.Back).magnitude);
            view.Rushing = t < path.Brake;
        }

        static float CameraFar => GD.Core.Sim.CameraRig.Far;

        /// <summary>The HUD, the sky's fixed stars and the dust go while it flies: canvases made meanwhile (a new game's) too.</summary>
        void Hide()
        {
            if (frames++ < 10 || frames % 15 == 0) foreach (var root in FindObjectsByType<UiRoot>(FindObjectsSortMode.None))
                if (root.Canvas && root.Canvas.enabled) { root.Canvas.enabled = false; hidden.Add(root.Canvas); }
            var moving = Mathf.Min(t, path.Seconds - t) > .5f;   // by then the flight's own stars are there
            foreach (var s in sky) if (s) s.enabled = !moving;
            foreach (var d in dust)
            {
                if (!d || d.enabled != moving) continue;
                d.enabled = !moving;   // it would write its meshes again in every frame of this speed
                foreach (var r in d.GetComponentsInChildren<Renderer>()) r.enabled = !moving;
            }
        }

        void End()
        {
            Over = true;
            foreach (var c in hidden) if (c) c.enabled = true;
            hidden.Clear();
            foreach (var s in sky) if (s) s.enabled = true;
            foreach (var d in dust) if (d) { d.enabled = true; foreach (var r in d.GetComponentsInChildren<Renderer>()) r.enabled = true; }
            view.Rushing = false;
            view.Camera.Camera.farClipPlane = CameraFar;
            view.Camera.LookAt(view.Bodies.Of(view.Player) ? view.Bodies.Of(view.Player).position : view.Camera.Focus);
            if (froze) view.Driver.Thaw();
            froze = false;
            if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
        }

        /// <summary>Stops it now (a picture is taken, a test is done).</summary>
        public void Stop() { if (!Over) End(); }

        void OnDestroy() => lights?.Destroy();
    }
}

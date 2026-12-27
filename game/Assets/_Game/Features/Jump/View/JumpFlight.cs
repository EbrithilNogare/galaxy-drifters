using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Jump.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Jump.View
{
    /// <summary>The flight between two systems (docs/design/05-energy-flight.md → Jumps; the user's pick "Seen from far away", 10 s): the clock stands, the HUD is gone, the ship races off, the camera rises until the ship is a point with a long
    /// trail and whole suns pass below, and comes down again on the next system, where the ship brakes. The old system goes black behind it and the next one comes out of the black (<see cref="JumpDark"/>). It moves only what is drawn:
    /// the ship's model and the camera, after the features that put them on the ship (Flight, 110) and before those that follow the camera (Sol, 115; the dust, 120). The old game flies the first half out of the real system, the next one
    /// the second half into its own (<see cref="JumpArrival"/>); both draw <see cref="JumpPath"/>, so the picture goes on.</summary>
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
        JumpDark dark;
        Vector3 dir;
        float t, length;
        int frames;
        bool arriving, froze, built;
        readonly List<Canvas> hidden = new List<Canvas>();
        readonly List<Renderer> sky = new List<Renderer>(), specks = new List<Renderer>();
        readonly List<Dust> dust = new List<Dust>();

        /// <summary>Where the flight is, in seconds.</summary>
        public float Time => t;
        public bool Arriving => arriving;
        /// <summary>True once it is over: the ship stands in the new system, or no system followed and the old game goes on.</summary>
        public bool Over { get; private set; }
        /// <summary>How dark the system under the ship is drawn now, 0 to 1.</summary>
        public float Dark => dark.Dark;

        /// <param name="heading">The way it flies, in radians (east 0, north up).</param>
        /// <param name="from">0: out of this system; else the second of the flight at which this system's game was built, to fly into it.</param>
        public static JumpFlight Begin(ViewContext view, in JumpPath path, float heading, float length, float from = 0f)
        {
            var self = new GameObject("Jump flight").AddComponent<JumpFlight>();
            self.view = view; self.path = path; self.length = length; self.t = from; self.arriving = from > 0f;
            self.dir = new Vector3(Mathf.Cos(heading), 0f, Mathf.Sin(heading));
            self.lights = new JumpLights(self.transform, path);
            self.dark = new JumpDark(self.transform);
            self.dark.Set(path.Dark(from));   // a system just built is covered from its very first frame
            if (self.arriving && !view.Driver.Frozen) { view.Driver.Freeze(); self.froze = true; }   // nothing hunts a ship that is not there yet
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
            Find();
            dark.Set(path.Dark(t));
            var ship = view.Bodies.Of(view.Player);
            if (!ship) { Hide(); return; }
            dark.Lift(ship);
            float v = path.Speed(t), up = path.Rise(t), zoom = view.Camera.Zoom;
            var at = ship.position;   // the features drew it where the Sim has it
            view.Camera.LookAt(at);   // the sky is laid out for the ship at its place
            if (arriving && !built)
            {
                built = true;
                foreach (var d in dust) d.Draw();   // the dust of the new system lies where the flight ends, not where the camera starts
            }
            Hide();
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

        /// <summary>What the flight hides or covers, looked for in its first frames and now and then after: what a new game makes meanwhile counts too.</summary>
        void Find()
        {
            if (frames++ >= 10 && frames % 15 != 0) return;
            foreach (var root in FindObjectsByType<UiRoot>(FindObjectsSortMode.None))
                if (root.Canvas && root.Canvas.enabled) { root.Canvas.enabled = false; hidden.Add(root.Canvas); }
            foreach (var s in FindObjectsByType<Starfield>(FindObjectsSortMode.None)) Add(s, sky);
            foreach (var n in FindObjectsByType<Nebula>(FindObjectsSortMode.None)) Add(n, sky);
            foreach (var d in FindObjectsByType<Dust>(FindObjectsSortMode.None))
            {
                if (!dust.Contains(d)) dust.Add(d);
                Add(d, specks);
            }

            void Add(Component of, List<Renderer> into)
            {
                foreach (var r in of.GetComponentsInChildren<Renderer>()) if (!into.Contains(r)) into.Add(r);
            }
        }

        /// <summary>Under the whole dark the sky and the dust are not drawn at all. The dust also stops being written while the camera moves: it would write its meshes again in every frame of this speed, so what is there is left behind.</summary>
        void Hide()
        {
            var seen = dark.Dark < 1f;
            foreach (var s in sky) if (s) s.enabled = seen;
            foreach (var s in specks) if (s) s.enabled = seen;
            var moving = Mathf.Min(t, path.Seconds - t) > .5f;
            foreach (var d in dust) if (d) d.enabled = !moving;
        }

        void End()
        {
            Over = true;
            foreach (var c in hidden) if (c) c.enabled = true;
            hidden.Clear();
            foreach (var s in sky) if (s) s.enabled = true;
            foreach (var s in specks) if (s) s.enabled = true;
            foreach (var d in dust) if (d) d.enabled = true;
            dark.Destroy();
            view.Rushing = false;
            view.Camera.Camera.farClipPlane = CameraFar;
            view.Camera.LookAt(view.Bodies.Of(view.Player) ? view.Bodies.Of(view.Player).position : view.Camera.Focus);
            if (froze) view.Driver.Thaw();
            froze = false;
            Scrap.Kill(gameObject);
        }

        /// <summary>Stops it now (a picture is taken, a test is done).</summary>
        public void Stop() { if (!Over) End(); }

        void OnDestroy() { lights?.Destroy(); dark?.Destroy(); }   // the old system's flight ends with its scene
    }
}

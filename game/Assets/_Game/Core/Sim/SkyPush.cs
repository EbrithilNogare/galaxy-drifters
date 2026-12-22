using System;
using System.Collections.Generic;

namespace GD.Core.Sim
{
    /// <summary>Puts a sky picture (a planet, the sun) far below the play plane without changing how it looks at the start zoom: it is scaled about the camera's eye, so its place and size
    /// on the screen stay, while zooming and flying (which move the camera) hardly change them. The data's numbers are the picture as drawn at its own depth; the factor is <c>push</c> of the
    /// sky's layer (data/layers.json). Drawn it is shrunk toward the eye again (<see cref="Squeeze"/>, <see cref="Drawn"/>), which no camera can tell: so a planet can be any distance away
    /// while the far plane stays near.</summary>
    public readonly struct SkyPlace
    {
        /// <summary>Where it sits, on the plane's grid, when the camera looks at the start (cells).</summary>
        public readonly Vec2 At;
        /// <summary>Cells below the play plane, cells across, and its drift (share of the play plane's speed on the screen's own grid).</summary>
        public readonly float Depth, Size, Parallax;

        public SkyPlace(Vec2 at, float depth, float size, float parallax) { At = at; Depth = depth; Size = size; Parallax = parallax; }

        /// <summary>Where the picture's middle is when the camera looks at (<paramref name="focusX"/>, <paramref name="focusZ"/>): Unity's x and z, at -<see cref="Depth"/>.</summary>
        public (float x, float z) Position(float focusX, float focusZ) => (At.X + (1f - Parallax) * focusX, At.Y + (1f - Parallax) * focusZ);

        /// <summary><paramref name="zoom"/> is the start zoom (camera.zoomMax), <paramref name="drawnHeight"/> the flown ship's fly height (the camera stands north of it, <see cref="CameraRig.Lift"/>).</summary>
        public SkyPlace Pushed(float push, float zoom, float drawnHeight)
        {
            var eye = CameraRig.Height * zoom;
            var depth = Depth * push;
            var k = (depth + eye) / (Depth + eye);
            // the eye stands south of what it looks at: scaling about it moves the picture north by the difference
            var south = CameraRig.Back * zoom - CameraRig.Lift(drawnHeight);
            var at = new Vec2(k * At.X, k * At.Y + (k - 1f) * south);
            return new SkyPlace(at, depth, k * Size, k * Parallax);
        }

        /// <summary>The share of their distance and size at which the pictures of one layer are drawn, so that the nearest point of them is about <paramref name="nearest"/> cells below the eye
        /// (one share for all: what is in front stays in front); 1 when they are nearer anyway or the layer asks for nothing (0).</summary>
        public static float Squeeze(IEnumerable<SkyPlace> layer, float nearest)
        {
            if (nearest <= 0f) return 1f;
            var least = float.MaxValue;
            foreach (var p in layer) least = Math.Min(least, p.Depth - p.Size / 2f);
            return least > nearest ? nearest / least : 1f;
        }

        /// <summary>Where the middle is drawn for a camera at <paramref name="eye"/> that looks at (<paramref name="focusX"/>, <paramref name="focusZ"/>), its size times <paramref name="squeeze"/>:
        /// on the line from the eye to its real place, so the picture is the same.</summary>
        public (float x, float y, float z) Drawn(float focusX, float focusZ, (float x, float y, float z) eye, float squeeze)
        {
            var (x, z) = Position(focusX, focusZ);
            if (squeeze == 1f) return (x, -Depth, z);
            return (eye.x + (x - eye.x) * squeeze, eye.y + (-Depth - eye.y) * squeeze, eye.z + (z - eye.z) * squeeze);
        }
    }
}

using System;

namespace GD.Core.Sim
{
    /// <summary>Puts a sky picture (a planet, the sun) further below the play plane without changing how it looks at the start zoom: it is scaled about the camera's eye,
    /// so its place, size and drift on the screen stay, while zooming (which moves the camera) changes them far less. The data's numbers are the picture as drawn at its own depth;
    /// the factor is <c>push</c> of the sky's layer (data/layers.json), and no picture ends up nearer than <c>nearest</c> cells (behind the dust).</summary>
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
        public SkyPlace Pushed(float push, float nearest, float zoom, float drawnHeight)
        {
            var eye = CameraRig.Height * zoom;
            var depth = Math.Max(Depth * push, nearest);
            var k = (depth + eye) / (Depth + eye);
            // the eye stands south of what it looks at: scaling about it moves the picture north by the difference
            var south = CameraRig.Back * zoom - CameraRig.Lift(drawnHeight);
            var at = new Vec2(k * At.X, k * At.Y + (k - 1f) * south);
            return new SkyPlace(at, depth, k * Size, k * Parallax);
        }
    }
}

using System;

namespace GD.Core.Sim
{
    /// <summary>The shape of the game camera (docs/design/06-art-style.md → Camera and light) as plain numbers, so what it sees can be worked out without Unity:
    /// <see cref="Height"/> cells above the point it looks at and <see cref="Back"/> south of it, both times the zoom, looking at it (about 24° from straight down),
    /// north up, a vertical field of view of <see cref="Fov"/> degrees. Core.View's GameCamera is built from these.</summary>
    public static class CameraRig
    {
        public const float Fov = 40f, Height = 68f, Back = 30f;
        /// <summary>The far plane (cells from the camera): past the furthest sky picture.</summary>
        public const float Far = 4000f;

        /// <summary>The camera is moved this far north so a ship drawn <paramref name="drawnHeight"/> above the plane is on the middle of the screen.</summary>
        public static float Lift(float drawnHeight) => drawnHeight * Back / Height;

        /// <summary>Where the camera is when it looks at (<paramref name="focusX"/>, <paramref name="focusZ"/>) of the play plane (Unity's x and z, y up).</summary>
        public static (float x, float y, float z) Eye(float focusX, float focusZ, float zoom, float lift) => (focusX, Height * zoom, focusZ - Back * zoom + lift);

        /// <summary>Where a point shows on the screen of a camera at <paramref name="eye"/>: right and up from the middle in half screen heights, and how far in front of the camera it is (cells).</summary>
        public static (float x, float y, float depth) Project((float x, float y, float z) eye, float x, float y, float z)
        {
            var n = Math.Sqrt(Height * Height + Back * Back);
            double dx = x - eye.x, dy = y - eye.y, dz = z - eye.z;
            var depth = (-Height * dy + Back * dz) / n;
            var up = (Back * dy + Height * dz) / n;
            var t = Math.Tan(Fov * Math.PI / 360.0);
            return ((float)(dx / depth / t), (float)(up / depth / t), (float)depth);
        }

        /// <summary>Where the ray through a screen corner (<paramref name="sx"/>, <paramref name="sy"/> are -1 or 1) of a screen of that aspect meets the plane <paramref name="depth"/> cells below the play plane.</summary>
        public static (float x, float z) Hit((float x, float y, float z) eye, float aspect, int sx, int sy, float depth)
        {
            var n = Math.Sqrt(Height * Height + Back * Back);
            var t = Math.Tan(Fov * Math.PI / 360.0);
            var dirX = t * aspect * sx;
            var dirY = -Height / n + Back / n * t * sy;
            var dirZ = Back / n + Height / n * t * sy;
            var along = (-depth - eye.y) / dirY;
            return ((float)(eye.x + dirX * along), (float)(eye.z + dirZ * along));
        }

        /// <summary>The area (square cells) of the plane <paramref name="depth"/> cells below the play plane that the camera sees at <paramref name="zoom"/> on a screen of that aspect.</summary>
        public static float Footprint(float depth, float zoom, float aspect)
        {
            var eye = Eye(0f, 0f, zoom, 0f);
            float area = 0f, firstX = 0f, firstZ = 0f, px = 0f, pz = 0f;
            for (int k = 0; k < 4; k++)
            {
                var (x, z) = Hit(eye, aspect, k == 1 || k == 2 ? 1 : -1, k >= 2 ? 1 : -1, depth);
                if (k == 0) { firstX = x; firstZ = z; }
                else area += px * z - pz * x;
                px = x; pz = z;
            }
            area += px * firstZ - pz * firstX;
            return Math.Abs(area) * 0.5f;
        }
    }
}

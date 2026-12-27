using GD.Core.Sim;

namespace GD.Features.Flight.Sim
{
    /// <summary>Keyboard flying on a desktop (decisions 2026-12-15: WASD in screen directions, W up the screen, A left, S down, D right; docs/design/07-ui-controls.md): it turns the pressed keys into the one command point
    /// to move already has, <see cref="Commands.MoveTo"/>, so Flight and everything that reacts to a move (a pickup walk-up stops, a tap's target is replaced) needs to know nothing about keys. While a direction is held the
    /// destination is a point <see cref="FlightTuning.KeysReach"/> cells ahead of the ship that way (the ship stays at full speed and its nose follows); when every key is let go the destination becomes the point where the ship's
    /// own speed fades out at the pace of the approach (the ship brakes smoothly, as it does coming to a tapped spot, instead of stopping dead or turning back to where it was). Plain C# so the View only reads the keys
    /// and sends what <see cref="Step"/> says (the Sim has no input and no clock of its own for this).</summary>
    public sealed class KeySteer
    {
        readonly float reach, approach;
        bool active;
        Vec2 sentDir, sentFrom;

        public KeySteer(FlightTuning tuning) { reach = tuning.KeysReach; approach = tuning.Approach; }

        /// <summary>True from the first key pressed until everything is let go.</summary>
        public bool Active => active;

        /// <summary>Nothing is pressed as far as it knows: what was sent came to nothing (the ship's helm was taken), so a key still down sends again at the next look, and letting go brakes nothing.</summary>
        public void Forget() => active = false;

        /// <summary>The direction of the keys as a unit vector (zero for none, or for two opposite keys); diagonals are as long as the straight ones. x: -1 left (A), 1 right (D); y: -1 down (S), 1 up (W).</summary>
        public static Vec2 Direction(int x, int y)
        {
            x = x < 0 ? -1 : x > 0 ? 1 : 0; y = y < 0 ? -1 : y > 0 ? 1 : 0;
            if (x == 0 && y == 0) return Vec2.Zero;
            var v = new Vec2(x, y);
            return v * (1f / v.Length);
        }

        /// <summary>One look at the keys (<paramref name="x"/>, <paramref name="y"/> as in <see cref="Direction"/>) with the ship at <paramref name="pos"/> moving at <paramref name="vel"/>: false when nothing needs to be sent; true with the
        /// point to send as a move command. It asks for a command when the direction changes, when the destination has fallen behind (the ship came a third of the way to it) and once when the keys are let go.</summary>
        public bool Step(int x, int y, Vec2 pos, Vec2 vel, out Vec2 point)
        {
            var dir = Direction(x, y);
            if (dir.Length > 0f)
            {
                if (!active || dir.X != sentDir.X || dir.Y != sentDir.Y || (pos - sentFrom).Length > reach / 3f)
                {
                    active = true; sentDir = dir; sentFrom = pos;
                    point = pos + dir * reach;
                    return true;
                }
                point = default;
                return false;
            }
            if (active)
            {
                active = false;
                point = pos + vel * (1f / approach);   // the wanted speed is the distance × approach: at this distance it equals the speed now and fades as the ship goes on
                return true;
            }
            point = default;
            return false;
        }
    }
}

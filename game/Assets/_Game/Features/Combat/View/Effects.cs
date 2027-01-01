using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Combat.View
{
    /// <summary>The short-lived pictures of a fight, timed by the Sim's ticks (so a stopped clock stops them): the laser beams (<see cref="Beams"/>), what a beam does where it lands (<see cref="Sparks"/>: sparks, flares,
    /// rings, debris) and the patch of hexagons on a shield ball. A beam that lands on a shield rings it (a patch of cells and the bubble's outline, a small cyan flare, sparks; no spreading ring: drifting toward the shooter it read as a dark disc); one that lands on the hull burns it
    /// (orange sparks, a pale flash now and then, chips of debris). Which of the two is the target's own `HitShield` (the shield still had points at the last tick of the beam). Every number is data/beam.json
    /// (<see cref="BeamLook"/>). Not entities: nothing in the Sim reads them.</summary>
    public sealed partial class Effects
    {
        /// <summary>How long a patch lasts (0.75 s, docs/design/04-combat-death.md → Damage).</summary>
        public const int PatchTicks = 22;
        static readonly int ColorId = Shader.PropertyToID("_Color"), DirId = Shader.PropertyToID("_Dir"), CapId = Shader.PropertyToID("_Cap"), CellId = Shader.PropertyToID("_Cell"), FadeId = Shader.PropertyToID("_Fade"), FillId = Shader.PropertyToID("_Fill"), RimId = Shader.PropertyToID("_Rim");

        /// <summary>A patch (a ball with its own material): made once, then lent out again and again, so a hit allocates nothing once enough have been made.</summary>
        sealed class Piece { public Transform Body; public Material Material; }
        struct Patch { public Piece Piece; public int Target, Start; }

        /// <summary>What one shooter's beam has left to do between frames: when it last put something at the impact and the shares of a spark not yet born.</summary>
        sealed class Trail { public float Last = -1f, Sparks, Chips, NextPatch, NextFlash; }

        readonly Transform parent;
        readonly BeamLook look;
        readonly Shader patch;
        readonly Mesh ball;
        readonly Beams beams;
        readonly Sparks bits;
        readonly Explosions explosions;
        readonly Color shieldColor, hullColor, flashColor, debrisColor;
        readonly List<Patch> patches = new List<Patch>();
        readonly Stack<Piece> freePatches = new Stack<Piece>();
        readonly Dictionary<int, Trail> trails = new Dictionary<int, Trail>();
        uint seed = 2463534242u;

        public int Patches => patches.Count;
        /// <summary>Beams drawn in the last frame, and the sparks, flares and chips alive now.</summary>
        public int BeamsLit => beams.Lit;
        public int Bits => bits.Alive;
        /// <summary>Bursting ships seen now.</summary>
        public int Bursting => explosions.Alive;

        /// <summary>The colour of what covers that ship when it is no shield (silk, gel; null: a shield or nothing): a hit tears pieces of that colour off, no bubble shows.</summary>
        public System.Func<int, Color?> Cover;

        /// <summary>Pieces that were torn off the cover: they fly off and fade.</summary>
        public void Tear(Vector3 at, float radius, int threads, float now, Color colour) => Fling(threads * 5, 3f, 9f, .5f, 1.1f, .3f, Sparks.Shape.Streak, at + Vector3.up * radius * .3f, now / Simulation.TickRate, colour);

        public Effects(Transform parent, BeamLook look)
        {
            this.parent = parent; this.look = look;
            var line = Resources.Load<Shader>("BeamLine");
            var spark = Resources.Load<Shader>("Spark");
            patch = Resources.Load<Shader>("ShieldPatch");
            var burst = Resources.Load<Shader>("Explosion");
            if (!line || !spark || !patch || !burst) Debug.LogError("Combat: BeamLine, Spark, ShieldPatch or Explosion shader missing");
            beams = new Beams(parent, line, look);
            bits = new Sparks(parent, spark);
            explosions = new Explosions(parent, burst);
            ball = Ball(0.5f, 24, 14);
            ColorUtility.TryParseHtmlString(look.Shield, out shieldColor);
            ColorUtility.TryParseHtmlString(look.Hull, out hullColor);
            ColorUtility.TryParseHtmlString(look.HullFlash, out flashColor);
            ColorUtility.TryParseHtmlString(look.Debris, out debrisColor);
        }

        // ---- a frame of beams

        public void BeginFrame() { beams.Begin(); bubbled = 0; }

        /// <summary>One gun's beam this frame (see <see cref="Beams.Draw"/>); <paramref name="now"/> in ticks.</summary>
        public void Beam(Vector3 from, Vector3 to, Color color, float now, float ageSeconds, int salt, bool onTop = false, bool horn = false, float wide = 1f, BeamShape shape = BeamShape.Line) => beams.Draw(from, to, color, now / Simulation.TickRate, ageSeconds, salt, onTop, horn, wide, shape);

        /// <summary>A line of its own width this frame (<see cref="Beams.Line"/>).</summary>
        public void Line(Vector3 from, Vector3 to, Color color, float width, float core, float light) => beams.Line(from, to, color, width, core, light);

        public void EndFrame() { beams.End(); HideBubbles(); }

        /// <summary>What a beam does where it lands this frame: <paramref name="at"/> is the point on the target's edge, <paramref name="outward"/> a unit vector on the plane away from the target's middle,
        /// <paramref name="onShield"/> says whether it burns the shield or the hull. <paramref name="now"/> is the Sim's tick plus the share of the frame.</summary>
        public void Impact(int shooter, int target, Vector3 at, Vector3 outward, float radius, bool onShield, float now)
        {
            var t = now / Simulation.TickRate;
            if (!trails.TryGetValue(shooter, out var trail)) trails[shooter] = trail = new Trail();
            var dt = trail.Last < 0f ? 1f / Simulation.TickRate : Mathf.Clamp(t - trail.Last, 0f, 0.1f);
            if (t < trail.Last) { trail.NextPatch = trail.NextFlash = 0f; dt = 0f; }   // the clock went back (a picture): start over
            trail.Last = t;
            var flick = beams.Flicker(t, shooter);
            var perp = new Vector3(-outward.z, 0f, outward.x);
            if (onShield && Cover?.Invoke(target) is { } cover)
            {
                bits.Emit(Sparks.Shape.Dot, at, Vector3.zero, t, 0.07f, look.ShieldFlare * 0.7f, 0f, cover * 0.6f);
                Scatter(ref trail.Sparks, look.ShieldSparks, dt, at, outward, perp, 1.4f, Sparks.Shape.Streak, cover, t);
            }
            else if (onShield)
            {
                bits.Emit(Sparks.Shape.Dot, at, Vector3.zero, t, 0.07f, look.ShieldFlare * (0.8f + 0.3f * flick), 0f, shieldColor * 0.7f);
                Scatter(ref trail.Sparks, look.ShieldSparks, dt, at, outward, perp, 1.0f, Sparks.Shape.Streak, Color.Lerp(shieldColor, Color.white, 0.45f), t);
                if (t >= trail.NextPatch) { Shield(target, outward, radius, shieldColor * look.ShieldPatch, Mathf.RoundToInt(now)); trail.NextPatch = t + look.ShieldRefreshSeconds; }
            }
            else
            {
                bits.Emit(Sparks.Shape.Dot, at, Vector3.zero, t, 0.07f, look.HullFlare * (0.8f + 0.3f * flick), 0f, hullColor * 0.75f);
                if (t >= trail.NextFlash) { bits.Emit(Sparks.Shape.Dot, at, Vector3.zero, t, 0.12f, look.HullFlare * 1.5f, 0f, flashColor); trail.NextFlash = t + look.HullFlashSeconds * (0.6f + 0.8f * Rand()); }
                Scatter(ref trail.Sparks, look.HullSparks, dt, at, outward, perp, 1.4f, Sparks.Shape.Streak, Color.Lerp(hullColor, flashColor, Rand() * 0.6f), t);
                Scatter(ref trail.Chips, look.DebrisBits, dt, at, outward, perp, 1.0f, Sparks.Shape.Chip, debrisColor, t);
            }
        }

        /// <summary>A ship bursting (<see cref="ShipBreakup"/>), about <paramref name="radius"/> cells round, at <paramref name="at"/> from <paramref name="born"/> (seconds of Sim time): the flash, the shock disc and the ember cloud
        /// (<see cref="Explosions"/>), and glowing chips flung out of it.</summary>
        public void Explode(Vector3 at, float radius, float born)
        {
            explosions.Add(at, radius, born);
            Fling(26, radius * 0.5f, radius * 1.8f, 0.8f, 1.8f, 0.22f, Sparks.Shape.Streak, at, born, Color.Lerp(hullColor, flashColor, 0.5f));
            Fling(20, radius * 0.3f, radius * 1.1f, 1.1f, 2.2f, 0.3f, Sparks.Shape.Chip, at, born, hullColor);
        }

        /// <summary>A blast that reached <paramref name="radius"/> cells round <paramref name="at"/> (a mine): the flash and the fireball fill it, and the ring stands exactly at its edge from the first moment, so what is seen is what was hit.</summary>
        public void Blast(Vector3 at, float radius, float born)
        {
            const float ringAt = 0.94f;   // where in its square the ring of GD/Spark ends for the eye
            bits.Emit(Sparks.Shape.Dot, at, Vector3.zero, born, 0.3f, radius * 1.2f, 0.1f, flashColor);
            bits.Emit(Sparks.Shape.Dot, at, Vector3.zero, born, 0.9f, radius * 1.1f, 0.2f, hullColor);
            bits.Emit(Sparks.Shape.Ring, at, Vector3.zero, born, 0.6f, radius / ringAt, 0f, hullColor * 0.5f);
            Fling(28, radius * 0.9f, radius * 2.2f, 0.35f, 0.6f, 0.42f, Sparks.Shape.Streak, at, born, Color.Lerp(hullColor, flashColor, 0.5f));
            Fling(12, radius * 0.4f, radius * 1.1f, 0.7f, 1.2f, 0.5f, Sparks.Shape.Chip, at, born, debrisColor);
        }

        /// <summary>A hit on the shield of <paramref name="target"/> from <paramref name="toward"/> that is no beam: the patch of cells, at the tick.</summary>
        public void ShieldHit(int target, Vector3 toward, float radius, int tick) => Shield(target, toward, radius, shieldColor * look.ShieldPatch, tick);

        /// <summary>A smaller burst inside a bursting ship (a tank going up): a short flash and a few sparks at <paramref name="at"/>.</summary>
        public void Pop(Vector3 at, float radius, float born)
        {
            bits.Emit(Sparks.Shape.Dot, at, Vector3.zero, born, 0.35f, radius * 1.2f, 0.5f, flashColor);
            Fling(10, 5f, 13f, 0.4f, 0.9f, 0.25f, Sparks.Shape.Streak, at, born, Color.Lerp(hullColor, flashColor, 0.6f));
        }

        /// <summary>Throws <paramref name="count"/> bits out of <paramref name="at"/> in every direction on the plane, each with its own speed, life and size inside the ranges.</summary>
        void Fling(int count, float speedMin, float speedMax, float lifeMin, float lifeMax, float size, Sparks.Shape shape, Vector3 at, float born, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                var a = Rand() * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var speed = Mathf.Lerp(speedMin, speedMax, Rand());
                var life = Mathf.Lerp(lifeMin, lifeMax, Rand());
                var s = size * (0.7f + 0.6f * Rand());
                if (shape == Sparks.Shape.Chip) bits.Emit(shape, at, dir * speed, born, life, s, -0.4f, color, (Rand() * 2f - 1f) * 9f);
                else bits.Emit(shape, at, dir * speed, born, life, s, -0.6f, color);
            }
        }

        float Rand()
        {
            seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
            return (seed & 0xFFFFFF) / 16777216f;
        }

        /// <summary>Lets the share <paramref name="owed"/> of a stream's bits be born this frame, each flying out from <paramref name="at"/> within a cone round <paramref name="outward"/> (<paramref name="spread"/> 1 = about 60° each way).</summary>
        void Scatter(ref float owed, BeamLook.Burst burst, float dt, Vector3 at, Vector3 outward, Vector3 perp, float spread, Sparks.Shape shape, Color color, float t)
        {
            owed += burst.Rate * dt;
            for (; owed >= 1f; owed -= 1f)
            {
                var side = (Rand() * 2f - 1f) * spread;
                var dir = (outward * Mathf.Cos(side) + perp * Mathf.Sin(side)).normalized;
                var speed = burst.Speed * (0.5f + Rand());
                var life = burst.Life * (0.6f + 0.6f * Rand());
                var size = burst.Size * (0.7f + 0.6f * Rand());
                var born = t - Rand() * dt;   // spread through the frame
                if (shape == Sparks.Shape.Chip) bits.Emit(shape, at, dir * speed, born, life, size, -0.4f, color, (Rand() * 2f - 1f) * 9f);
                else bits.Emit(shape, at, dir * speed, born, life, size, -0.6f, color);
            }
        }

        /// <summary>A patch on the ball of <paramref name="radius"/> round <paramref name="target"/>, facing <paramref name="toward"/> (a unit vector on the plane).</summary>
        public void Shield(int target, Vector3 toward, float radius, Color color, int tick)
        {
            var piece = freePatches.Count > 0 ? freePatches.Pop() : NewPatch();
            var material = piece.Material;
            material.SetColor(ColorId, color);
            material.SetVector(DirId, toward);
            material.SetFloat(CapId, look.ShieldCap);
            material.SetFloat(FillId, look.ShieldFill);
            material.SetFloat(RimId, look.ShieldRim);
            material.SetFloat(CellId, Mathf.Max(0.6f, radius * 0.45f));
            material.SetFloat(FadeId, 1f);
            piece.Body.localScale = Vector3.one * radius * 2f;
            piece.Body.gameObject.SetActive(true);
            patches.Add(new Patch { Piece = piece, Target = target, Start = tick });
        }

        Piece NewPatch()
        {
            var go = new GameObject("Shield patch");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ball;
            var r = go.AddComponent<MeshRenderer>();
            var material = new Material(patch);
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return new Piece { Body = go.transform, Material = material };
        }

        /// <summary>Moves and ends the effects at <paramref name="now"/> (the Sim's tick plus the share of the frame); <paramref name="where"/> says where a ship is drawn (null: gone), <paramref name="shielded"/> whether its shield has points (none: its patches go at once).</summary>
        public void Update(float now, System.Func<int, Transform> where, System.Func<int, bool> shielded = null)
        {
            for (int i = patches.Count - 1; i >= 0; i--)
            {
                var p = patches[i];
                var s = (now - p.Start) / PatchTicks;
                var at = where(p.Target);
                if (s >= 1f || s < 0f || !at || (shielded != null && !shielded(p.Target))) { Park(p.Piece, freePatches); patches.RemoveAt(i); continue; }   // a shield that is down shows no bubble
                p.Piece.Body.position = at.position;
                p.Piece.Material.SetFloat(FadeId, (1f - s) * (1f - s));
            }
            bits.Update(now / Simulation.TickRate);
            explosions.Update(now / Simulation.TickRate);
        }

        /// <summary>A ball of <paramref name="radius"/> made by hand: a primitive needs a collider component, which the web build does not have (no physics).</summary>
        static Mesh Ball(float radius, int around, int rings)
        {
            var v = new Vector3[(around + 1) * (rings + 1)];
            var n = new Vector3[v.Length];
            for (int r = 0; r <= rings; r++)
                for (int a = 0; a <= around; a++)
                {
                    var polar = Mathf.PI * r / rings; var az = 2f * Mathf.PI * a / around;
                    var d = new Vector3(Mathf.Sin(polar) * Mathf.Cos(az), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(az));
                    v[r * (around + 1) + a] = d * radius; n[r * (around + 1) + a] = d;
                }
            var t = new System.Collections.Generic.List<int>();
            for (int r = 0; r < rings; r++)
                for (int a = 0; a < around; a++)
                {
                    int i = r * (around + 1) + a, j = i + around + 1;
                    t.AddRange(new[] { i, i + 1, j, i + 1, j + 1, j });
                }
            var mesh = new Mesh { name = "Shield ball" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Park(Piece piece, Stack<Piece> free)
        {
            piece.Body.gameObject.SetActive(false);
            free.Push(piece);
        }

        /// <summary>Takes everything away: the beams, the bits, the patches flying and the spare ones, and their materials.</summary>
        public void Clear()
        {
            beams.Clear();
            bits.Clear();
            bits.Destroy();
            explosions.Clear();
            foreach (var p in patches) Destroy(p.Piece);
            foreach (var p in freePatches) Destroy(p);
            foreach (var p in bubbles) Destroy(p);
            bubbles.Clear();
            patches.Clear(); freePatches.Clear(); trails.Clear();
        }

        static void Destroy(Piece piece)
        {
            if (piece.Body) ModelTint.Remove(piece.Body.gameObject);
            ModelTint.Remove(piece.Material);
        }
    }
}

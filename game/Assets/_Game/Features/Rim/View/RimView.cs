using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Rim.Sim;
using UnityEngine;

namespace GD.Features.Rim.View
{
    /// <summary>The Rim's View (docs/design/03-universe-zones.md → The rim): the asteroids that fall on the ship beyond the rim read as rocks, not as a laser. Every rock in the Sim's <see cref="Storm"/> is a stone (the models
    /// stone_a, stone_b, stone_c) that streaks in from outside the system toward the ship along a short bright line and, when the Sim lands it, bursts on the shield (a cyan flash and ring) or on the hull (an orange flash and chips of rock);
    /// the Sim's own tick says when, so a stopped clock stops the rocks. Beyond the rim a faint field of drifting stones (<see cref="RimField"/>), a pill at the edge of the system and a red pulsing one outside, with chevrons round the ship
    /// pointing to the star (<see cref="RimWarning"/>). Pooled: at most <see cref="RimTuning.MaxRocks"/> falling rocks, <see cref="RimLook.FieldPool"/> field stones, <see cref="RimBits.Capacity"/> bits of a burst.
    /// Reads the Sim afresh every frame; draws nothing for a ship with no storm component (a game with no Place).</summary>
    [DefaultExecutionOrder(130)]
    public sealed class RimView : MonoBehaviour
    {
        public const string Models = "RimModels";
        static readonly string[] Stones = { "stone_a", "stone_b", "stone_c" };

        ViewContext view;
        RimTuning tuning;
        RimBits bits;
        RimField field;
        RimWarning warning;
        RimArrow arrow;
        ShipLabels scale;   // the size of a GUI unit in the world, for the arrow
        Transform[] falling = System.Array.Empty<Transform>();
        float[] fallingWidth = System.Array.Empty<float>();
        float height, halfLength, now;
        Transform measured;
        int landed = -1;
        Color shieldColour, hullColour, rockColour;

        /// <summary>Rocks in the air in the last frame, field stones and bits of bursts shown (for the tests).</summary>
        public int Falling { get; private set; }
        public int FieldShown => field?.Shown ?? 0;
        public int BitsAlive => bits?.Alive ?? 0;
        public int StreaksShown => bits?.Streaks ?? 0;
        public RimWarning Warning => warning;
        public RimArrow Arrow => arrow;
        /// <summary>Sizes the arrow for a picture of this many pixels, phone or not (the tests); otherwise the screen the camera draws to decides.</summary>
        public void Use(int width, int height, bool phone) => scale.Use(width, height, phone);
        /// <summary>A clock for the pulse and the drift of the field: real time unless a picture or a test sets it.</summary>
        public float? PoseTime { get; set; }

        public static RimView Start(ViewContext view)
        {
            var self = new GameObject("Rim").AddComponent<RimView>();
            self.view = view;
            self.tuning = RimTuning.Of(view.Data);
            var look = self.tuning.Look;
            ColorUtility.TryParseHtmlString(look.Shield, out self.shieldColour);
            ColorUtility.TryParseHtmlString(look.Hull, out self.hullColour);
            ColorUtility.TryParseHtmlString(look.Rock, out self.rockColour);
            self.height = HeightTuning.Of(view.Data).Player;
            var shader = Resources.Load<Shader>("RimBits");
            if (!shader) Debug.LogError("Rim: Resources/RimBits.shader is missing");
            else self.bits = new RimBits(self.transform, shader);
            var set = Resources.Load<ModelSet>(Models);
            var stones = new System.Collections.Generic.List<GameObject>();
            if (set) foreach (var id in Stones) { var m = set.Find(id); if (m) stones.Add(m); }
            if (stones.Count == 0) Debug.LogError($"Rim: Resources/{Models}.asset is missing or has no stones: run RimSetup (Features/Rim/Editor)");
            else
            {
                self.field = new RimField(self.transform, look, stones.ToArray());
                self.falling = new Transform[self.tuning.MaxRocks];
                self.fallingWidth = new float[self.falling.Length];
                for (int i = 0; i < self.falling.Length; i++)
                {
                    var t = Instantiate(stones[i % stones.Count], self.transform, false).transform;
                    WorldLook.Finish(t.gameObject);
                    self.fallingWidth[i] = RimField.Width(t.gameObject);
                    t.localScale = Vector3.one * (look.RockSize / self.fallingWidth[i]);
                    t.gameObject.SetActive(false);
                    self.falling[i] = t;
                }
            }
            self.warning = RimWarning.Create(view.Hud, self.transform);
            self.arrow = new RimArrow(self.transform);
            self.scale = ShipLabels.Create(self.transform);
            return self;
        }

        void LateUpdate() => Draw();

        void OnDestroy()
        {
            bits?.Destroy();
            field?.Destroy();
            warning?.Destroy();
            arrow?.Destroy();
        }

        /// <summary>One frame of drawing (the editmode tests and the pictures call it: Unity runs no LateUpdate there).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            if (sim == null) return;
            var clock = PoseTime ?? Time.unscaledTime;
            now = (sim.Tick + view.Driver.Alpha) / Simulation.TickRate;
            var world = sim.World;
            var storms = world.Find<Storm>();
            var places = world.Find<Place>();
            var ship = view.Bodies.Of(view.Player);
            bool has = storms != null && storms.Has(view.Player) && places != null && places.Has(view.Player) && world.Bodies.Has(view.Player) && ship;
            bits?.Begin();
            if (!has) { Hide(); bits?.Update(now); return; }
            var storm = storms.Get(view.Player);
            var place = places.Get(view.Player);
            var pos = world.Bodies.Get(view.Player);
            var here = SimSpace.Drawn(pos, view.Driver.Alpha); here.y = ship.position.y > 0f ? ship.position.y : height;
            if (measured != ship) { measured = ship; halfLength = Mathf.Max(1f, ModelParts.BoundsOf(ship.gameObject).extents.z); }   // another class boarded: measured again
            field?.Draw(new Vec2(here.x, here.z), place.Radius > 0f ? place : (Place?)null, 0f, clock);
            Rocks(storm, here);
            Burst(sim, storm, here);
            bits?.Update(now);
            Warn(storm, place, new Vec2(here.x, here.z), here, clock);
        }

        void Hide()
        {
            Falling = 0;
            foreach (var t in falling) if (t && t.gameObject.activeSelf) t.gameObject.SetActive(false);
            field?.Draw(Vec2.Zero, null, 0f, 0f);
            warning?.Show(RimWarning.Mode.None, 0f);
            arrow?.Hide();
            landed = -1;
        }

        /// <summary>The rocks in the air: each from <see cref="RimLook.Launch"/> cells out, on the way it has come (the angle the Sim chose), toward the ship, with a streak behind it.</summary>
        void Rocks(in Storm storm, Vector3 here)
        {
            var look = tuning.Look;
            int n = 0;
            for (int i = 0; i < falling.Length; i++)
            {
                var show = storm.Rocks != null && i < storm.Rocks.Length && storm.Rocks[i].Left > 0;
                if (falling[i] && falling[i].gameObject.activeSelf != show) falling[i].gameObject.SetActive(show);
                if (!show || !falling[i]) continue;
                n++;
                ref var r = ref storm.Rocks[i];
                var u = Mathf.Clamp01((r.Total - r.Left + view.Driver.Alpha) / r.Total);
                var dir = new Vector3(Mathf.Cos(r.Angle), 0f, Mathf.Sin(r.Angle));
                var at = here + dir * Mathf.Lerp(look.Launch, halfLength * 0.8f, u);
                falling[i].position = at;
                falling[i].rotation = Quaternion.Euler(now * 220f + i * 40f, now * 150f + i * 70f, i * 25f);
                var c = new Color(rockColour.r, rockColour.g, rockColour.b, 1f);
                bits?.Streak(at + dir * look.Trail * Mathf.Min(1f, u * 3f + 0.15f), at, look.RockSize * 0.7f, c);
            }
            Falling = n;
        }

        /// <summary>A rock landed (the Sim counted one more): a flash where it struck, with a ring when the shield took it, and chips of rock thrown out.</summary>
        void Burst(Simulation sim, in Storm storm, Vector3 here)
        {
            if (landed < 0 || storm.Landed < landed) { landed = storm.Landed; return; }   // the first look, or the Sim was replaced
            if (storm.Landed == landed) return;
            landed = storm.Landed;
            if (bits == null) return;
            var look = tuning.Look;
            var shield = view.Hud.ReadStat(HudSlots.Shield, sim, view.Player);
            var onShield = shield.HasValue && shield.Value.value > 0.5f;
            var colour = onShield ? shieldColour : hullColour;
            var dir = new Vector3(Mathf.Cos(storm.LastAngle), 0f, Mathf.Sin(storm.LastAngle));
            var at = here + dir * (halfLength * (onShield ? 0.95f : 0.7f));
            bits.Emit(RimBits.Shape.Dot, at, Vector3.zero, now, look.BurstSeconds * 0.6f, halfLength * 0.55f, -0.3f, colour);
            if (onShield) bits.Emit(RimBits.Shape.Ring, at, Vector3.zero, now, look.BurstSeconds, halfLength * 0.3f, 3.2f, colour);
            var seed = (uint)(landed * 2654435761u);
            for (int i = 0; i < look.Chips; i++)
            {
                seed = seed * 1664525u + 1013904223u;
                var spread = ((seed >> 8) / 16777216f - 0.5f) * 2.2f;
                seed = seed * 1664525u + 1013904223u;
                var speed = 6f + 10f * ((seed >> 8) / 16777216f);
                var way = Quaternion.Euler(0f, spread * Mathf.Rad2Deg, 0f) * dir;
                var chip = onShield ? Color.Lerp(shieldColour, Color.white, 0.2f) : Color.Lerp(hullColour, rockColour, 0.5f);
                bits.Emit(RimBits.Shape.Chip, at, way * speed, now, look.BurstSeconds, 0.1f + 0.04f * (i % 3), -0.7f, chip);
            }
        }

        void Warn(in Storm storm, in Place place, Vec2 pos, Vector3 here, float clock)
        {
            if (warning == null) return;
            var mode = RimWarning.Mode.None;
            if (storm.Beyond > 0f) mode = RimWarning.Mode.Storm;
            else if (place.Radius > 0f && (pos - place.Middle).Length >= place.Radius - tuning.WarnCells) mode = RimWarning.Mode.Near;
            warning.Show(mode, clock);
            var cam = view.Camera.Camera;
            if (!cam || mode != RimWarning.Mode.Storm) { arrow.Hide(); return; }
            scale.Begin(cam);
            var way = SimSpace.ToWorld(place.Middle - pos).normalized;
            var at = scale.Front(here, halfLength + ShipLabels.Push);   // in front of the ship on the line from the camera: it never moves against the ship
            arrow.Show(at, cam.transform.rotation, scale.Unit(at), new Vector2(Vector3.Dot(way, cam.transform.right), Vector3.Dot(way, cam.transform.up)), halfLength / scale.Unit(here) + 24f);   // half the ship's length on the screen, and a margin
        }
    }
}

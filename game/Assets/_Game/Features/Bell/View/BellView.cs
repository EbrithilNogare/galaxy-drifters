using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Bell.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GD.Features.Bell.View
{
    /// <summary>The Bell's View: a hexagon key in the row at the bottom right while a Bell is fitted (B on a keyboard); while it rests, the seconds left and a ring that fills up again. When it rings, one wave of sound runs
    /// out from the ship to its reach, and small waves close round every ship whose engines are dead.</summary>
    [DefaultExecutionOrder(151)]
    public sealed class BellView : MonoBehaviour
    {
        /// <summary>With the other panels over the world, under the screens (50).</summary>
        const int Order = 45;
        const string Corner = "bell";
        const float RunSeconds = .6f, FadeSeconds = .5f, Gap = 2f;   // cells between a stopped ship and the wave round it
        const int Most = 12;

        ViewContext view;
        BellTuning tuning;
        UiRoot root;
        Image ring;
        SoundWaves wave;
        readonly List<SoundWaves> caught = new List<SoundWaves>();
        readonly Dictionary<int, float> wide = new Dictionary<int, float>();   // how far the wave round each stopped ship lies from its middle, measured once a ring
        Simulation heard;
        long shown = -1, rung = -1;

        public UiButton Key { get; private set; }
        public UiRoot Root => root;
        /// <summary>The wave of the last ring runs, and the waves round ships without engines (the tests).</summary>
        public bool Runs => wave.Shown;
        public int Caught { get; private set; }

        public static BellView Start(ViewContext view)
        {
            var self = new GameObject("Bell").AddComponent<BellView>();
            self.view = view;
            view.Hud.Corner(Corner, 0f);   // its place in the row of keys, before any is shown
            self.tuning = BellTuning.Of(view.Data);
            self.root = UiRoot.Create("Bell", Order, self.transform);
            self.root.Resized += () => self.shown = -1;
            self.wave = new SoundWaves("Bell wave", self.transform);
            view.Driver.Ticked += self.Tick;
            return self;
        }

        void OnDestroy()
        {
            if (view?.Driver) view.Driver.Ticked -= Tick;
            wave?.Destroy();
            foreach (var c in caught) c.Destroy();
        }

        void Tick(Simulation sim)
        {
            foreach (var e in sim.Events.Items) if (e.Entity == view.Player && e.Type == BellFeature.Rung) { rung = sim.Tick; heard = sim; wide.Clear(); }
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (Key && keys != null && keys.bKey.wasPressedThisFrame && view.Hud.HeaderBand == null) Press();
        }

        void Press() => view.Driver.Sim?.Send(new Command(BellFeature.Ring, view.Player));

        void LateUpdate() => Draw();

        /// <summary>One frame (tests and pictures call it; they have none).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            if (sim == null) return;
            var world = sim.World;
            var has = BellFeature.Has(world, view.Player);
            int rests = has ? BellFeature.Rests(world, view.Player) : 0, seconds = (rests + Simulation.TickRate - 1) / Simulation.TickRate;
            var key = !has ? 0L : 1L + 8L * view.Hud.CornerPlace(Corner) + 64L * seconds;
            if (key != shown) Build(key, has, seconds);
            if (ring) ring.fillAmount = 1f - rests / (float)Mathf.Max(1, Simulation.Ticks(tuning.Rest));
            Sound(sim);
        }

        void Sound(Simulation sim)
        {
            var world = sim.World;
            float now = (sim.Tick + view.Driver.Alpha) / Simulation.TickRate, since = heard == sim && rung >= 0 ? now - rung / (float)Simulation.TickRate : float.MaxValue;
            var ship = since < RunSeconds + FadeSeconds ? view.Bodies.Of(view.Player) : null;
            if (ship && world.Stats.Has(view.Player))
            {
                var far = Mathf.Clamp01(since / RunSeconds);
                wave.Draw(ship.position + Vector3.down * .5f, Mathf.Max(1f, world.Stats.Get(view.Player).Bell * (1f - (1f - far) * (1f - far))), SoundWaves.Pale * Mathf.Clamp01((RunSeconds + FadeSeconds - since) / FadeSeconds), now, 0f, 40f);
            }
            else wave.Hide();
            Caught = 0;
            var dead = world.Find<DeadEngine>();
            for (int id = 1; dead != null && Caught < Mathf.Min(Most, dead.Count) && id < world.NextId; id++)
            {
                if (!dead.Has(id) || Cloaked.Is(world, id) || world.Npcs.Has(id) && world.Npcs.Get(id).Apart > 0) continue;   // one that hides is stopped too, but nothing gives it away
                if (view.Bodies.Of(id) is not { } other || !other) continue;
                if (!wide.TryGetValue(id, out var close)) wide[id] = close = Round(other);
                if (caught.Count == Caught) caught.Add(new SoundWaves("Dead engine", transform));
                caught[Caught++].Draw(other.position + Vector3.down * .4f, close, SoundWaves.Pale, now, close * .4f, -5f);   // inward: it closes round the ship
            }
            for (int i = Caught; i < caught.Count; i++) caught[i].Hide();
        }

        /// <summary>A circle round the whole ship, and a gap.</summary>
        static float Round(Transform ship)
        {
            float far = 0f;
            foreach (var r in ship.GetComponentsInChildren<Renderer>()) far = Mathf.Max(far, new Vector2(r.bounds.extents.x + Mathf.Abs(r.bounds.center.x - ship.position.x), r.bounds.extents.z + Mathf.Abs(r.bounds.center.z - ship.position.z)).magnitude * .8f);
            return Mathf.Max(4f, far) + Gap;
        }

        void Build(long key, bool has, int seconds)
        {
            shown = key;
            for (var i = root.Art.childCount - 1; i >= 0; i--) ModelTint.Remove(root.Art.GetChild(i).gameObject);
            Key = null; ring = null;
            if (!has) { view.Hud.Corner(Corner, 0f); return; }
            var big = root.Big;
            var (x, y, w, h) = CornerSpot.Take(view.Hud, root, Corner);
            Key = Kit.HexButton(root.Art, x, y, h, seconds > 0 ? seconds + " s" : "Bell", Press, big ? 1.5f : 1f, "Bell", big ? 1.1f : .9f);
            Key.name = "Bell key";
            if (seconds == 0) return;
            foreach (var g in Key.GetComponentsInChildren<Graphic>()) if (g.gameObject != Key.gameObject) g.color = Palette.Dim;
            ring = Kit.Rect("Rest", root.Art, x, y, w, h).gameObject.AddComponent<Image>();
            ring.sprite = Frames.HexRing(h, 2f); ring.color = Palette.Holo; ring.raycastTarget = false;
            ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = true;
        }

        public void DrawThrough(Camera camera, int width, int height, bool big)
        {
            root.DrawThrough(camera);
            root.Apply(width, height, big);
            shown = -1;
            Draw();
        }
    }
}

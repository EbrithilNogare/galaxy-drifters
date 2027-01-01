using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Cloak.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GD.Features.Cloak.View
{
    /// <summary>The cloak's View: a hexagon key at the bottom right, above the web page's fullscreen key, while a cloak is fitted (its icon and the xenon one use burns; while it is on, the seconds left and a ring that runs down; the key C does the same),
    /// a line at the top when it cannot go on, and the player's ship as an outline only (Resources/Cloak.shader) for as long as nobody sees it.</summary>
    [DefaultExecutionOrder(150)]
    public sealed class CloakView : MonoBehaviour
    {
        /// <summary>With the other panels over the world, under the screens (50).</summary>
        const int Order = 45;
        const string Corner = "cloak";
        const int LineTop = 140, LineRank = 4;
        const float LineSeconds = 3f;

        ViewContext view;
        CloakTuning tuning;
        UiRoot root;
        TopLine line;
        Image ring;
        Veil veil;
        long shown = -1;
        float lineUntil;
        string why;
        Color32 colour;

        public UiButton Key { get; private set; }
        public UiRoot Root => root;
        public bool LineShown => line.Shown;
        /// <summary>The ship is drawn as an outline now.</summary>
        public bool Ghost => veil.Ship;

        public static CloakView Start(ViewContext view)
        {
            var self = new GameObject("Cloak").AddComponent<CloakView>();
            self.view = view;
            view.Hud.Corner(Corner, 0f);   // its place in the row of keys, before any is shown
            self.tuning = CloakTuning.Of(view.Data);
            self.root = UiRoot.Create("Cloak", Order, self.transform);
            self.root.Resized += () => self.shown = -1;
            self.line = new TopLine(view.Hud, self.root, "Line", LineTop, LineRank);
            self.veil = new Veil();
            view.Driver.Ticked += self.Tick;
            return self;
        }

        void OnDestroy()
        {
            if (view?.Driver) view.Driver.Ticked -= Tick;
            veil?.Destroy();
        }

        void Tick(Simulation sim)
        {
            foreach (var e in sim.Events.Items)
                if (e.Entity == view.Player && e.Type == CloakFeature.Refused) { why = CloakFeature.WhyNot(tuning, sim.World, view.Player); colour = Palette.Amber; lineUntil = Time.unscaledTime + LineSeconds; }
                else if (e.Entity == view.Player && e.Type == CloakFeature.Adrift) { why = "Adrift: nobody sees you"; colour = Palette.Holo; lineUntil = Time.unscaledTime + LineSeconds; }
                else if (e.Entity == view.Player && e.Type == CloakFeature.Off && why != null && colour.Equals(Palette.Holo)) why = null;
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (Key && keys != null && keys.cKey.wasPressedThisFrame && view.Hud.HeaderBand == null) Press();
        }

        void Press() => view.Driver.Sim?.Send(new Command(CloakFeature.Switch, view.Player));

        void LateUpdate() => Draw(Time.deltaTime);

        /// <summary>One frame (tests and pictures call it; they have none).</summary>
        public void Draw(float dt)
        {
            var sim = view.Driver.Sim;
            if (sim == null) return;
            var world = sim.World;
            var on = Cloaked.Is(world, view.Player);
            var bare = veil.Wear(on ? view.Bodies.Of(view.Player) : null, dt);
            on = on && !world.Cloaks.Get(view.Player).Adrift;   // the key and its ring are the cloak's
            if (bare) Repaint(bare.gameObject);
            if (why != null && Time.unscaledTime < lineUntil) line.Show(why, colour); else line.Hide();
            int left = on ? world.Cloaks.Get(view.Player).Left : 0, seconds = (left + Simulation.TickRate - 1) / Simulation.TickRate;
            var has = CloakFeature.Has(world, view.Player);
            var enough = Xenon.FreeOf(world, view.Player) >= tuning.Xenon;
            var key = !has ? 0L : 1L + (on ? 2L : 0L) + (enough ? 4L : 0L) + 8L * view.Hud.CornerPlace(Corner) + 64L * seconds;
            if (key != shown) Build(key, has, on, enough, seconds);
            if (ring) ring.fillAmount = left / (float)Mathf.Max(1, CloakFeature.Ticks(world, view.Player));
        }

        void Build(long key, bool has, bool on, bool enough, int seconds)
        {
            shown = key;
            for (var i = root.Art.childCount - 1; i >= 0; i--)
                if (root.Art.GetChild(i) != line.Holder) ModelTint.Remove(root.Art.GetChild(i).gameObject);
            Key = null; ring = null;
            if (!has) { view.Hud.Corner(Corner, 0f); return; }
            var big = root.Big;
            var (x, y, w, h) = CornerSpot.Take(view.Hud, root, Corner);
            Key = Kit.HexButton(root.Art, x, y, h, on ? seconds + " s" : tuning.Xenon + " Xe", Press, big ? 1.5f : 1f, "Cloak", big ? 1.1f : .9f);
            Key.name = "Cloak key";
            Key.SetOn(on);
            if (!on && !enough) foreach (var g in Key.GetComponentsInChildren<Graphic>()) if (g.gameObject != Key.gameObject) g.color = Palette.Dim;   // it still answers a press: it says what is missing
            if (!on) return;
            ring = Kit.Rect("Time left", root.Art, x, y, w, h).gameObject.AddComponent<Image>();
            ring.sprite = Frames.HexRing(h, 2f); ring.color = Palette.Chosen; ring.raycastTarget = false;
            ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = false;
        }

        /// <summary>A paint put on meanwhile found no paint channel on the outline: it goes on now.</summary>
        void Repaint(GameObject ship)
        {
            var sim = view.Driver.Sim;
            if (sim != null && sim.World.Ships.Has(view.Player)) ShipPaint.Apply(ship, view.Paint.Of(sim, view.Player, sim.World.Ships.Get(view.Player).Class));
        }

        public void DrawThrough(Camera camera, int width, int height, bool big)
        {
            root.DrawThrough(camera);
            root.Apply(width, height, big);
            shown = -1;
            Draw(0f);
        }
    }
}

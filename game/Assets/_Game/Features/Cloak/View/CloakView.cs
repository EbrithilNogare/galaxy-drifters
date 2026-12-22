using System.Collections.Generic;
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
        const int LineTop = 140, LineRank = 4;
        const float LineSeconds = 3f, FlashSeconds = .45f;

        ViewContext view;
        CloakTuning tuning;
        UiRoot root;
        TopLine line;
        Image ring;
        Material ghost;
        Transform hidden;
        readonly List<(Renderer r, Material[] own)> worn = new List<(Renderer, Material[])>();
        long shown = -1;
        float lineUntil, since;
        string why;

        public UiButton Key { get; private set; }
        public UiRoot Root => root;
        public bool LineShown => line.Shown;
        /// <summary>The ship is drawn as an outline now.</summary>
        public bool Ghost => hidden;

        public static CloakView Start(ViewContext view)
        {
            var self = new GameObject("Cloak").AddComponent<CloakView>();
            self.view = view;
            self.tuning = CloakTuning.Of(view.Data);
            self.root = UiRoot.Create("Cloak", Order, self.transform);
            self.root.Resized += () => self.shown = -1;
            self.line = new TopLine(view.Hud, self.root, "Line", LineTop, LineRank);
            var shader = Resources.Load<Shader>("Cloak");
            if (shader) self.ghost = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            else Debug.LogError("Cloak: Resources/Cloak.shader is missing");
            view.Driver.Ticked += self.Tick;
            return self;
        }

        void OnDestroy()
        {
            if (view?.Driver) view.Driver.Ticked -= Tick;
            ModelTint.Remove(ghost);
        }

        void Tick(Simulation sim)
        {
            foreach (var e in sim.Events.Items)
                if (e.Entity == view.Player && e.Type == CloakFeature.Refused) { why = CloakFeature.WhyNot(tuning, sim.World, view.Player); lineUntil = Time.unscaledTime + LineSeconds; }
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
            Wear(on ? view.Bodies.Of(view.Player) : null, dt);
            if (why != null && Time.unscaledTime < lineUntil) line.Show(why, Palette.Amber); else line.Hide();
            int left = on ? world.Cloaks.Get(view.Player).Left : 0, seconds = (left + Simulation.TickRate - 1) / Simulation.TickRate;
            var has = CloakFeature.Has(world, view.Player);
            var enough = Xenon.FreeOf(world, view.Player) >= tuning.Xenon;
            var key = !has ? 0L : 1L + (on ? 2L : 0L) + (enough ? 4L : 0L) + 8L * seconds;
            if (key != shown) Build(key, has, on, enough, seconds);
            if (ring) ring.fillAmount = left / (float)Mathf.Max(1, CloakFeature.Ticks(world, view.Player));
        }

        void Build(long key, bool has, bool on, bool enough, int seconds)
        {
            shown = key;
            for (var i = root.Art.childCount - 1; i >= 0; i--)
                if (root.Art.GetChild(i) != line.Holder) ModelTint.Remove(root.Art.GetChild(i).gameObject);
            Key = null; ring = null; view.Hud.CornerTop = 0f;
            if (!has) return;
            var big = root.Big;
            int h = big ? view.Hud.TapMin + 12 : 52, pad = big ? 14 : 12, page = big ? 72 : 44;   // page: the corner the web page's fullscreen key takes
            var w = Mathf.CeilToInt(Frames.HexWidth(h));
            float x = root.Width - pad - w, y = root.Height - page - h;
            view.Hud.CornerTop = page + h;
            Key = Kit.HexButton(root.Art, x, y, h, on ? seconds + " s" : tuning.Xenon + " Xe", Press, big ? 1.5f : 1f, "Cloak", big ? 1.1f : .9f);
            Key.name = "Cloak key";
            Key.SetOn(on);
            if (!on && !enough) foreach (var g in Key.GetComponentsInChildren<Graphic>()) if (g.gameObject != Key.gameObject) g.color = Palette.Dim;   // it still answers a press: it says what is missing
            if (!on) return;
            ring = Kit.Rect("Time left", root.Art, x, y, w, h).gameObject.AddComponent<Image>();
            ring.sprite = Frames.HexRing(h, 2f); ring.color = Palette.Chosen; ring.raycastTarget = false;
            ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = false;
        }

        /// <summary>Puts the outline on that ship, takes it off when there is none (or the ship drawn is another one: a refit).</summary>
        void Wear(Transform ship, float dt)
        {
            if (hidden != ship || (worn.Count > 0 && !worn[0].r))
            {
                foreach (var (r, own) in worn) if (r) r.sharedMaterials = own;
                worn.Clear();
                if (hidden) Repaint(hidden.gameObject);
                hidden = ship;
                since = 0f;
                if (!ship || !ghost) return;
                foreach (var r in ship.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var own = r.sharedMaterials;
                    worn.Add((r, own));
                    var all = new Material[own.Length];
                    for (int i = 0; i < all.Length; i++) all[i] = ghost;
                    r.sharedMaterials = all;
                }
            }
            if (!hidden) return;
            since += dt;
            ghost.SetFloat("_Clock", since);
            ghost.SetFloat("_Flash", Mathf.Clamp01(1f - since / FlashSeconds));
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

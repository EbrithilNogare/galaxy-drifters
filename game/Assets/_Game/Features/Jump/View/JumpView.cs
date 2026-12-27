using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Jump.Sim;
using GD.Features.Jump.View.Looks;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Jump.View
{
    /// <summary>The jump drive's View (docs/design/05-energy-flight.md → Jumps between systems): while the player's ship is in an arc of the jump ring the panel (<see cref="JumpPanel"/>) shows the neighbour and the Jump key, which sends
    /// <see cref="JumpFeature.Charge"/>; while it charges the key says Stop, the strip fills and the seconds count down (JumpView.Charge.cs, with the light in the world). A press that did nothing or a charge that stopped says why in an amber line at the top (data/jump.json, for <c>noticeSeconds</c>),
    /// as the other refusals do. When a jump is done the ship flies off (<see cref="JumpFlight"/>); the game is saved and built again in the next system by App, half way.
    /// Near a black hole, while the Sim asks (<see cref="JumpDrive.Asking"/>), the panel is the hole's question instead (<see cref="JumpAskPanel"/>): its keys send <see cref="JumpFeature.Confirm"/> and <see cref="JumpFeature.NotNow"/>.
    /// It tells the Map why a jump cannot be made, where to fly for it and where the ring's arcs are (<see cref="HudSlots.JumpNote"/>, <see cref="HudSlots.JumpCourse"/>, <see cref="HudSlots.JumpArcs"/>; JumpView.Hud.cs, with the keyboard's J). Own canvas under the screens; reads the Sim afresh every frame and builds the panel again only when what it shows changes.</summary>
    [DefaultExecutionOrder(150)]
    public sealed partial class JumpView : MonoBehaviour, IPointerClaim
    {
        /// <summary>The panel's canvas: under the HUD's screens (50), so an open screen covers it and takes the presses.</summary>
        public const int Order = 45;
        /// <summary>The flash over everything (the popups are 60).</summary>
        public const int FlashOrder = 90;
        const int LineTop = 116;   // its own row: the rim's warning is at 40, the weapons-locked line at 64, no engine at 90
        const int LineRank = 3;   // the answer to a press: in a screen's header before the standing warnings
        /// <summary>Its name among the panels at the bottom centre (HudSlots.Bottom).</summary>
        const string Bottom = "jump";

        ViewContext view;
        JumpTuning tuning;
        UiRoot root, flashRoot;
        RectTransform panel;
        TopLine line;
        Image flash;
        long shownKey = long.MinValue;
        int seenNotices = -1, seenJumps = -1, lineNotice;
        float lineUntil, flashFrom = -1f;
        bool crossing;
        JumpLookHost looks;
        float lookP, lookDoneAt = -1f, lookStrength;
        JumpFlight flight;
        string lookDone, arrivalLook;
        float arrivalAge, arrivalStrength, arrivalHeading;

        /// <summary>The Jump key while the panel shows, else null.</summary>
        public UiButton Key { get; private set; }
        public RectTransform Card { get; private set; }
        /// <summary>The keys of the black hole's question ("Hole ahead") while it shows, else null: Cross arms the crossing, Not now closes the question.</summary>
        public UiButton Cross { get; private set; }
        public UiButton NotNow { get; private set; }
        /// <summary>The key of the hole's way on, or null (the hole has one way, or the pilot does not know the other).</summary>
        public UiButton CrossOn { get; private set; }
        public bool Asking => Cross != null;
        public UiRoot Root => root;
        /// <summary>Whether the amber line shows, and the reason it gives (<see cref="JumpFeature.NoDrive"/> ...).</summary>
        public bool LineShown => line != null && line.Shown;
        public int LineNotice => lineNotice;
        /// <summary>The canvas of the jump's look (made on first use; data/jump.json <c>lookJump</c>, <c>lookCross</c>), for tests and pictures.</summary>
        public JumpLookHost Looks => looks ??= new JumpLookHost(transform, FlashOrder);

        public static JumpView Start(ViewContext view)
        {
            var self = new GameObject("Jump").AddComponent<JumpView>();
            self.view = view;
            self.tuning = JumpTuning.Of(view.Data);
            self.root = UiRoot.Create("Jump", Order, self.transform);
            self.root.Resized += () => self.shownKey = long.MinValue;
            view.Pointer?.AddClaim(self);
            self.Arrive();
            self.tollWord = JumpArrival.TakeWord();
            self.panel = Kit.Rect("Panel", self.root.Art, 0, 0, 0, 0);
            self.line = new TopLine(view.Hud, self.root, "Line", LineTop, LineRank);
            view.Hud.Bottom(Bottom, 0f);
            self.Tell(view.Hud);
            return self;
        }

        /// <summary>While the ship flies between two systems a press steers nothing: the order would wait for the clock.</summary>
        public bool Claim(Vector2 screen, Vec2 plane, int taps) => Flight != null;

        /// <summary>The flight between two systems while it lasts, else null.</summary>
        public JumpFlight Flight => flight ? flight : null;

        /// <summary>The game was built by a jump that covered the screen (<see cref="JumpArrival"/>): the same look covers it from this first frame and clears over <c>flashSeconds</c>. False when no jump led here.</summary>
        public bool Arrive()
        {
            if (!JumpArrival.Take(out var name, out var strength, out var heading)) return false;
            if (name == JumpFlight.Look) { Begin(heading, strength); return true; }
            if (!JumpLooks.Has(name)) return false;
            arrivalLook = name; arrivalAge = 0f; arrivalStrength = strength; arrivalHeading = heading;
            Looks.Show(name, 1f, 0f, strength, true, heading);
            return true;
        }

        /// <summary>One look at the Sim: the panel, the line, the flash (tests and pictures call it; they have no frames). <paramref name="dt"/>: the frame's time, below 0 for the clock's.</summary>
        public void Refresh(float dt = -1f)
        {
            var sim = view.Driver.Sim;
            var jumps = sim != null ? JumpFeature.Of(sim) : null;
            if (jumps == null) { Show(0L, default); charge?.Hide(); return; }
            var world = sim.World;
            var state = JumpFeature.StateOf(world, view.Player) ?? default;
            var gate = state.Charging ? state.Gate : jumps.GateOf(world, view.Player);
            if (state.Charging && state.Holing) Show(0L, default);   // a crossing has no panel and no key: it cannot be stopped
            else if (state.Asking && jumps.Hole.Exists) AskHole(jumps, world);   // the hole's question comes before an arc's panel
            else if (state.Charging && state.Far) Panel(6, jumps.Far.NameOf(jumps.FarTarget(world, view.Player)), 0f, jumps.FarToll(world, view.Player));   // a system has six arcs at most: 0 to 5
            else if (gate < 0 || gate >= jumps.Gates.Length) Show(0L, default);
            else Panel(gate, jumps.Gates[gate].Name, jumps.Gates[gate].Degrees, jumps.Gates[gate].Toll);

            void Panel(int id, string name, float degrees, int toll)
            {
                int lit = state.Charging ? Mathf.Clamp(Mathf.CeilToInt(JumpPanel.Segments * (state.Charge + 1f) / jumps.ChargeTicksOf(view.Driver.Sim.World, view.Player)), 1, JumpPanel.Segments) : 0;
                int left = state.Charging ? Mathf.CeilToInt((jumps.ChargeTicksOf(view.Driver.Sim.World, view.Player) - state.Charge) / (float)Simulation.TickRate) : 0;
                var cells = Perks.Has(world, view.Player, BigPerk.FreeJumps) ? JumpLook.Free : Mathf.Min(jumps.CellsOf(world, view.Player), 9999);
                var pays = jumps.PaysOf(world, view.Player, toll);
                Show(1L + id + 8L * (cells + 1 + 20000L * (lit + 16L * left)) + 200000000L * pays, new JumpLook(name, degrees, cells, lit, left, toll, pays));
            }
            Notice(state);
            if (dt < 0f) dt = Time.unscaledDeltaTime;
            CountDown(state, jumps, dt);
            if (!Look(state, jumps, dt)) Flash(state, jumps.Tuning.CrossTicks);
        }

        /// <summary>The key of the question's panel among the panels' keys (the others are never negative).</summary>
        const long AskKey = -2L;

        void Show(long key, JumpLook look, string ask = null, bool free = false, string on = null, bool onOpen = false)
        {
            var lift = Mathf.Round(view.Hud.BottomUnder(Bottom));   // over the panels said before it (the daily reward)
            key = (key * 4 + (root.Big ? 2 : 0) + 1) * 4099 + (long)lift;
            if (key == shownKey) return;
            shownKey = key;
            Clear(panel);
            Key = null; Card = null; count = null; Cross = null; NotNow = null; CrossOn = null;
            view.Hud.Bottom(Bottom, 0f);
            if (ask != null)
            {
                var a = JumpAskPanel.Build(root, tuning, ask, view.Hud.TapMin, lift,
                    () => Send(JumpFeature.Confirm), () => Send(JumpFeature.NotNow), free, on, onOpen, () => Send(JumpFeature.ConfirmOn));
                a.Card.transform.SetParent(panel, false);
                Cross = a.Cross; NotNow = a.NotNow; CrossOn = a.On; Card = a.Card.rectTransform;
                view.Hud.Bottom(Bottom, root.Height + Card.anchoredPosition.y - lift);
                return;
            }
            if (look.Name == null) return;
            var (k, card, number) = JumpPanel.Build(root, look, view.Hud.TapMin, lift, () => Send(JumpFeature.Charge), TollWords(look.Toll, look.Pays));
            card.transform.SetParent(panel, false);
            Key = k; Card = card.rectTransform; count = number;
            view.Hud.Bottom(Bottom, root.Height + Card.anchoredPosition.y - lift);
        }

        void Notice(in JumpDrive state)
        {
            CarryToll(state);
            if (seenNotices < 0) seenNotices = state.Notices;   // what happened before this View looked is not news
            if (state.Notices != seenNotices)
            {
                seenNotices = state.Notices;
                lineNotice = state.Notice;
                lineUntil = Time.unscaledTime + tuning.NoticeSeconds;
            }
            if (lineNotice != 0 && Time.unscaledTime < lineUntil) line.Show(tuning.Reason(lineNotice), Palette.Amber); else if (!TellToll()) line.Hide();
        }

        void MakeFlash()
        {
            if (flashRoot) return;
            flashRoot = UiRoot.Create("Jump flash", FlashOrder, transform);
            flash = Kit.Rect("Flash", flashRoot.Full, 0, 0, 0, 0).gameObject.AddComponent<Image>();
            flash.rectTransform.anchorMin = Vector2.zero; flash.rectTransform.anchorMax = Vector2.one; flash.rectTransform.sizeDelta = Vector2.zero;
            flash.raycastTarget = true;   // nothing is pressed while the next system is built
        }

        /// <summary>The look chosen for this jump or crossing (data/jump.json), when it is not the plain flash: it grows with the charge (p 0 to 1), holds covered once the jump is done until the next system is built (App),
        /// then, if nothing came, clears over <c>flashSeconds</c>; a charge cut short ebbs away. False when the flash does it all.</summary>
        bool Look(in JumpDrive state, JumpSystem jumps, float dt)
        {
            if (Fly(state, jumps)) return true;
            view.Rushing = state.Charging && state.Holing;
            if (arrivalLook != null)   // the jump's look from the old system goes on over the new one: covered, then clearing (a long first frame counts as a short one)
            {
                arrivalAge += Mathf.Min(dt, 0.05f);
                if (arrivalAge < tuning.FlashSeconds) return Looks.Show(arrivalLook, 1f, arrivalAge / tuning.FlashSeconds, arrivalStrength, true, arrivalHeading);
                arrivalLook = null; Looks.Hide();
            }
            var cross = (state.Charging && state.Holing) || crossing;
            var name = lookDone ?? (cross ? tuning.LookCross : tuning.LookJump);
            if (!JumpLooks.Has(name)) { if (looks != null) looks.Hide(); return false; }
            if (seenJumps < 0) seenJumps = state.Jumps;
            if (state.Jumps != seenJumps)
            {
                seenJumps = state.Jumps;
                lookDone = name; lookDoneAt = Time.unscaledTime; lookStrength = cross ? 1f : 0f; lookP = 1f;
                crossing = false;
            }
            if (!state.Holing && lookDone == null) crossing = false;
            if (lookDone != null)
            {
                var age = (Time.unscaledTime - lookDoneAt) / tuning.FlashSeconds;
                if (age >= 2f) { lookDone = null; lookDoneAt = -1f; lookP = 0f; looks.Hide(); JumpArrival.Drop(); return true; }   // nothing came: the look never locks the game
                var heading = HeadingOf(state, jumps);
                JumpArrival.Cover(lookDone, lookStrength, heading);   // covered until the next system is built (age 1.25), then clearing
                return Looks.Show(lookDone, 1f, Mathf.Max(0f, age - 1.25f) / 0.75f, lookStrength, true, heading);
            }
            if (state.Charging)
            {
                crossing = state.Holing;
                lookP = Mathf.Clamp01((state.Charge + 1f) / (state.Holing ? jumps.Tuning.CrossTicks : jumps.ChargeTicksOf(view.Driver.Sim.World, view.Player)));
                lookStrength = state.Holing ? 1f : 0f;
            }
            else lookP = Mathf.Max(0f, lookP - 3f * Time.unscaledDeltaTime);   // a charge cut short ebbs away
            return Looks.Show(name, lookP, 0f, lookStrength, state.Holing, HeadingOf(state, jumps));
        }

        /// <summary>The flight of a jump (not of a crossing): it starts when the jump is done and App stopped the clock, and says where it is, so the next system's game flies on from there. True while it flies.</summary>
        bool Fly(in JumpDrive state, JumpSystem jumps)
        {
            if (tuning.LookJump != JumpFlight.Look) return false;
            if (seenJumps < 0) seenJumps = state.Jumps;
            if (state.Jumps != seenJumps && !crossing && view.Driver.Frozen && !flight)
            {
                seenJumps = state.Jumps;
                Begin(state.Far ? ShipHeading() : HeadingOf(state, jumps), 0f);
            }
            if (!flight || flight.Over) { if (flightGoes) { flightGoes = false; JumpArrival.Drop(); } return false; }
            if (!flight.Arriving) { JumpArrival.Cover(JumpFlight.Look, flight.Time, flightHeading); flightGoes = true; }
            return true;
        }

        /// <summary>Starts the flight: out of this system, or into it from that second on (the pictures call it).</summary>
        public JumpFlight Begin(float heading, float from) { flightHeading = heading; return flight = JumpFlight.Begin(view, tuning.Path, heading, ShipLength(), from); }

        float flightHeading;
        bool flightGoes;   // an old system's flight is on its way out

        float ShipHeading()
        {
            var ship = view.Bodies.Of(view.Player);
            var nose = ship ? -ship.forward : Vector3.right;   // the models' nose points along -Z (SimSpace.ModelYaw)
            return Mathf.Atan2(nose.z, nose.x);
        }

        float ShipLength()
        {
            var world = view.Driver.Sim.World;
            if (world.Ships.Has(view.Player)) foreach (var c in view.Data.Get(Ships.Topic())) if (c.Id == world.Ships.Get(view.Player).Class) return c.Length;
            return 7f;
        }

        /// <summary>The way the jump leads, in radians (east 0, north up): toward the neighbour the arc faces.</summary>
        static float HeadingOf(in JumpDrive state, JumpSystem jumps) => !state.Far && state.Gate >= 0 && state.Gate < jumps.Gates.Length ? jumps.Gates[state.Gate].Degrees * Mathf.Deg2Rad : 0f;

        void Flash(in JumpDrive state, int crossTicks)
        {
            if (seenJumps < 0) seenJumps = state.Jumps;
            if (state.Jumps != seenJumps)
            {
                seenJumps = state.Jumps;
                MakeFlash();
                flashFrom = Time.unscaledTime - (crossing ? .9f * tuning.FlashSeconds : 0f);   // the end of a crossing goes on from the wash it reached
                crossing = false;
            }
            if (!state.Holing) crossing = false;   // a crossing cut short (the ship was lost) leaves nothing for the next jump's flash
            if (state.Charging && state.Holing)
            {
                // a crossing: the screen washes toward the hologram's light over the whole crossing (the tunnel's own look is a later card); the flash of the arrival follows
                MakeFlash();
                var w = Mathf.Clamp01((state.Charge + 1f) / crossTicks);
                flash.color = Color.Lerp(new Color(.37f, .88f, 1f, 0f), new Color(.85f, .97f, 1f, .92f), w * w);
                flash.enabled = true;
                crossing = true;
                return;
            }
            if (flash == null) return;
            var t = flashFrom < 0f ? 2f : (Time.unscaledTime - flashFrom) / tuning.FlashSeconds;   // up to white in flashSeconds (the next system is built then), and back down in as long when nothing comes: the flash never locks the game
            var k = t <= 1f ? t * t : Mathf.Clamp01(2f - t);
            flash.color = Color.Lerp(new Color(.37f, .88f, 1f, 0f), new Color(.85f, .97f, 1f, 1f), k);
            flash.enabled = t < 2f;
        }

        void OnDestroy() { looks?.Dispose(); charge?.Destroy(); }

        /// <summary>Draws the panel's canvas through a camera at this size (the editor's pictures).</summary>
        public void DrawThrough(Camera camera, int width, int height, bool big)
        {
            root.DrawThrough(camera);
            root.Apply(width, height, big);
            if (looks != null) { looks.Root.DrawThrough(camera); looks.Root.Apply(width, height, big); }
            shownKey = long.MinValue;
        }

        static void Clear(RectTransform rect)
        {
            for (var i = rect.childCount - 1; i >= 0; i--)
            {
                var child = rect.GetChild(i).gameObject;
                Scrap.Kill(child);
            }
        }
    }
}

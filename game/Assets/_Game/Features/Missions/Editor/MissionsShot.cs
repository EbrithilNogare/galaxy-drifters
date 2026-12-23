using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Missions.Sim;
using GD.Features.Missions.View;
using UnityEngine;

namespace GD.Features.Missions.Editor
{
    /// <summary>Missions' pictures for <c>node tools/unity.js shot</c>: the Active tab over Earth Station with 120 Iron handed in for Night shift and Iron in the hold (out/unity/missions.png),
    /// the Contracts tab with two taken and an offer open (missions-contracts.png), and both on a phone (missions-phone.png, missions-contracts-phone.png).</summary>
    public static class MissionsShot
    {
        [SnapshotShot(11)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                var sim = root.Driver.Sim;
                var comms = Object.FindAnyObjectByType<Comms>();   // the teaching chain first (a new game): its HUD line and Earth Control's, then it is skipped for the pictures of the screens
                comms.Refresh();
                HudShot.Take(root, cam, hud, 2340, 1080, true, "missions-teach-take-phone", h => comms.Refresh());
                sim.Send(new Command(MissionsFeature.AcceptOf(0), 1));   // a contract is tracked while the first step is open: the HUD still shows the step
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 2340, 1080, true, "missions-teach-contract-phone", h => comms.Refresh());
                sim.Send(new Command(MissionsFeature.DropOf(0), 1));
                sim.Send(new Command(MissionsFeature.TrackOf(MissionsFeature.Main), 1));
                root.Driver.Step(2);
                sim.World.Find<Hold>().Get(1).Items.Add("iron", 12);   // the count on the line
                root.Driver.Step(1);
                comms.Refresh();
                HudShot.Take(root, cam, hud, 2340, 1080, true, "missions-teach-mine-phone", h => comms.Refresh());
                HudShot.Take(root, cam, hud, 1920, 1080, false, "missions-teach-mine", h => comms.Refresh());
                HudShot.Take(root, cam, hud, 1920, 1080, false, "missions-teach-skip", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });   // the step is open: the Skip lesson key
                sim.World.Find<Hold>().Get(1).Items.Add("iron", -12);
                sim.Send(new Command(MissionsFeature.Skip, 1));
                root.Driver.Step(2);
                comms.Refresh();
                sim.World.Find<Hold>().Get(1).Items.Add("iron", 120);
                sim.Send(new Command(MissionsFeature.GiveOf(MissionsFeature.Main), 1));
                root.Driver.Step(2);
                sim.World.Find<Hold>().Get(1).Items.Add("iron", 85);
                sim.Send(new Command(MissionsFeature.AcceptOf(2), 1));
                root.Driver.Step(2);
                sim.Send(new Command(MissionsFeature.AcceptOf(0), 1));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "missions", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "missions-contracts", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabContracts); Screen()?.OpenRow(1); });
                HudShot.Take(root, cam, hud, 2340, 1080, true, "missions-phone", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Contract(0)); });
                HudShot.Take(root, cam, hud, 2340, 1080, true, "missions-contracts-phone", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabContracts); Screen()?.OpenRow(0); });
                var done = sim.World.Find<Orders>().Get(1).MainDone;   // the history time line with some of it known, and the gaps between
                foreach (var id in new[] { "night-shift", "past-mars", "copper", "impossible-star", "three-four", "burn" }) if (!done.Contains(id)) done.Add(id);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "missions-done", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabDone); });
                HudShot.Take(root, cam, hud, 2340, 1080, true, "missions-done-phone", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabDone); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "missions-hud", h => h.Close());
                HudShot.Go(root, hud, false);
            });
        }

        /// <summary>Past Mars (out/unity/pastmars-*.png): its Active tab at the dock before loading and with the parts aboard (desktop and phone), the HUD line on the way with the distance, the Map's System level with the mark of the place.</summary>
        [SnapshotShot(41)]
        public static void PastMars(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                var sim = root.Driver.Sim;
                sim.Send(new Command(MissionsFeature.Skip, 1));
                sim.World.Find<Hold>().Get(1).Items.Add("iron", 300);
                sim.Send(new Command(MissionsFeature.GiveOf(MissionsFeature.Main), 1));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "pastmars-before", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });
                HudShot.Take(root, cam, hud, 2340, 1080, true, "pastmars-before-phone", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "pastmars-hud-docked", h => h.Close());
                sim.Send(new Command(MissionsFeature.GiveOf(MissionsFeature.Main), 1));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "pastmars-aboard", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });
                HudShot.Take(root, cam, hud, 2340, 1080, true, "pastmars-aboard-phone", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });
                sim.World.Bodies.Get(1) = Body.At(new Vec2(100, 150));   // on the way: north of the station, short of the miners
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "pastmars-hud", h => h.Close());
                HudShot.Take(root, cam, hud, 2340, 1080, true, "pastmars-hud-phone", h => h.Close());
                HudShot.Take(root, cam, hud, 1920, 1080, false, "pastmars-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "pastmars-map-phone", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "pastmars-way", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });
                HudShot.Go(root, hud, false);
            });
        }

        /// <summary>Copper from the Narrows (out/unity/copper-*.png): its Active tab, the HUD line while the hold lacks the ore and the Universe map with the Narrows ringed.</summary>
        [SnapshotShot(42)]
        public static void Copper(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                var sim = root.Driver.Sim;
                sim.Send(new Command(MissionsFeature.Skip, 1));
                sim.World.Find<Hold>().Get(1).Items.Add("iron", 300);
                sim.Send(new Command(MissionsFeature.GiveOf(MissionsFeature.Main), 1));   // Night shift done
                root.Driver.Step(2);
                sim.Send(new Command(MissionsFeature.GiveOf(MissionsFeature.Main), 1));   // the parts aboard
                root.Driver.Step(2);
                sim.World.Bodies.Get(1) = Body.At(new Vec2(112, 400));   // the miners (data/missions.json past-mars "to"): Past Mars done, Copper is next
                root.Driver.Step(3);
                sim.World.Bodies.Get(1) = Body.At(new Vec2(60, 200));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "copper-missions", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });
                HudShot.Take(root, cam, hud, 2340, 1080, true, "copper-hud-phone", h => h.Close());
                HudShot.Take(root, cam, hud, 1920, 1080, false, "copper-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "Universe"));
                HudShot.Go(root, hud, false);
            });
        }

        /// <summary>An impossible star (out/unity/star-*.png): the Active tab and the HUD line of a find in another system (Copper is handed in, the ship is in Sol).</summary>
        [SnapshotShot(43)]
        public static void ImpossibleStar(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                var sim = root.Driver.Sim;
                sim.Send(new Command(MissionsFeature.Skip, 1));
                sim.World.Find<Hold>().Get(1).Items.Add("iron", 300);
                sim.Send(new Command(MissionsFeature.GiveOf(MissionsFeature.Main), 1));   // Night shift done
                root.Driver.Step(2);
                sim.Send(new Command(MissionsFeature.GiveOf(MissionsFeature.Main), 1));   // the parts aboard
                root.Driver.Step(2);
                sim.World.Bodies.Get(1) = Body.At(new Vec2(112, 400));   // the miners: Past Mars done
                root.Driver.Step(3);
                sim.World.Bodies.Get(1) = Body.At(sim.World.Bodies.Get(2).Pos);   // back at the dock
                sim.World.Find<Hold>().Get(1).Items.Add("copper", 200);
                sim.Send(new Command(MissionsFeature.GiveOf(MissionsFeature.Main), 1));   // Copper done: the star is next
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "star-missions", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });
                HudShot.Take(root, cam, hud, 2340, 1080, true, "star-hud-phone", h => h.Close());
                HudShot.Go(root, hud, false);
            });
        }

        /// <summary>The Sieve (out/unity/sieve-*.png): the Active tab and the HUD line of a hunt, two of five Wakeful down, the ship in Sol.</summary>
        [SnapshotShot(44)]
        public static void Sieve(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                var sim = root.Driver.Sim;
                sim.Send(new Command(MissionsFeature.Skip, 1));
                root.Driver.Step(2);
                ref var o = ref sim.World.Find<Orders>().Get(1);
                foreach (var id in new[] { "night-shift", "past-mars", "copper", "impossible-star" }) if (!o.MainDone.Contains(id)) o.MainDone.Add(id);   // the road so far: The Sieve is next
                o.Progress = 2; o.Track = MissionsFeature.Main; o.Version++;
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "sieve-missions", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });
                HudShot.Take(root, cam, hud, 2340, 1080, true, "sieve-hud-phone", h => h.Close());
                HudShot.Take(root, cam, hud, 1920, 1080, false, "sieve-hud", h => h.Close());
                HudShot.Go(root, hud, false);
            });
        }

        /// <summary>The Fit Check (out/unity/fitcheck-*.png): Copper from the Narrows with one of the two fuel cells it asks and the hold too full for a contract (FIX chips, desktop and phone, Active and Contracts),
        /// then with two cells and an empty hold (READY). The phone's deck has its own pictures (MissionsDeckShot.cs).</summary>
        [SnapshotShot(45)]
        public static void FitCheck(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                var sim = root.Driver.Sim;
                sim.Send(new Command(MissionsFeature.Skip, 1));
                root.Driver.Step(2);
                ref var o = ref sim.World.Find<Orders>().Get(1);   // earlier pictures left their orders: set the road to Copper by hand, nothing taken, no cargo
                o.MainDone.Clear(); o.MainDone.Add("night-shift"); o.MainDone.Add("past-mars"); o.Active.Clear();
                o.Progress = 0; o.Track = MissionsFeature.Main; o.Version++;
                var items = sim.World.Find<Hold>().Get(1).Items;
                foreach (var id in new[] { "iron", "copper" }) items.Add(id, -items.Of(id));
                items.Add("copper", 60);
                sim.World.Find<Cells>().Get(1).Count = 1;
                root.Driver.Step(2);
                o.Offers.Clear();   // three jobs by hand: one the hold takes, one it does not have room for now, one no refit of this class could carry
                foreach (var n in new[] { 300, 650, 40000 }) o.Offers.Add(new Job { Resource = "iron", N = n, Pay = n * 12 / 10, Line = 0 });
                o.Version++;
                sim.Send(new Command(MissionsFeature.AcceptOf(1), 1));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fitcheck-fix", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });
                HudShot.Take(root, cam, hud, 2340, 1080, true, "fitcheck-fix-phone", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fitcheck-contracts", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabContracts); Screen()?.OpenRow(1); });
                HudShot.Take(root, cam, hud, 2340, 1080, true, "fitcheck-contracts-phone", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabContracts); Screen()?.OpenRow(1); });
                sim.World.Find<Cells>().Get(1).Count = 2;
                items.Add("copper", -60);
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fitcheck-ready", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });
                HudShot.Take(root, cam, hud, 2340, 1080, true, "fitcheck-ready-phone", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Contract(0)); });
                HudShot.Go(root, hud, false);
            });
        }

        static bool fakeHunt;

        /// <summary>Presses the key of this name on the open screen (it makes the screen again, so only one press).</summary>
        static void Press(HudView hud, string name)
        {
            foreach (var b in hud.FrameRoot.GetComponentsInChildren<UnityEngine.UI.Button>(true)) if (b.name == name) { b.onClick.Invoke(); return; }
        }

        /// <summary>Orders on the Map (out/unity/orders-map*.png): the Universe with three flags (a find in The Fence, two contracts in Sol with the tracked one lit, and a hunt in The Sieve that only this picture adds by hand,
        /// since the game has one main order at a time), as Set course opens it on The Fence with the way in the card (desktop and phone), and with the Hunt chip on.</summary>
        [SnapshotShot(46)]
        public static void OrdersMap(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                var sim = root.Driver.Sim;
                sim.Send(new Command(MissionsFeature.Skip, 1));
                root.Driver.Step(2);
                ref var o = ref sim.World.Find<Orders>().Get(1);   // earlier pictures left their orders: the road to The Fence by hand, two contracts, the first tracked
                o.MainDone.Clear(); foreach (var id in new[] { "night-shift", "past-mars", "copper" }) o.MainDone.Add(id);
                o.Active.Clear(); o.Progress = 0;
                foreach (var n in new[] { 150, 250 }) o.Active.Add(new Job { Resource = "iron", N = n, Pay = n * 12 / 10, Line = 0 });
                o.Track = MissionsFeature.Contract(0); o.Version++;
                root.Driver.Step(2);
                hud.Slots.Flags((s, p, into) => { if (fakeHunt) into.Add(new OrderFlag("sieve", FlagKinds.Hunt, "x", "The Sieve", false)); });
                fakeHunt = true;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "orders-map", h => ScreenRemote.Open("Map", 5f, "Universe-fence"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "orders-map-phone", h => ScreenRemote.Open("Map", 5f, "Universe-fence"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "orders-map-sol", h => ScreenRemote.Open("Map", 5f, "Universe-sol"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "orders-map-hunt", h =>
                {
                    ScreenRemote.Open("Map", 5f, "Universe");
                    Press(h, "Chip Hunt");
                });
                fakeHunt = false;
                ScreenRemote.Open("Map", 5f, "Universe");   // the chip back on All, the screen shut
                Press(hud, "Chip All");
                ScreenRemote.Open("", 0f, null);
                HudShot.Go(root, hud, false);
            });
        }

        /// <summary>A pulse in the Fence (out/unity/pulse-missions.png): the Active tab with the secret order open, its technology shown as ???.</summary>
        [SnapshotShot(48)]
        public static void Pulse(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                var sim = root.Driver.Sim;
                sim.Send(new Command(MissionsFeature.Skip, 1));
                root.Driver.Step(2);
                ref var o = ref sim.World.Find<Orders>().Get(1);
                foreach (var id in new[] { "night-shift", "past-mars", "copper", "impossible-star", "sieve" }) if (!o.MainDone.Contains(id)) o.MainDone.Add(id);
                o.Progress = 0; o.Track = MissionsFeature.Main; o.Version++;
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "pulse-missions", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });
                HudShot.Go(root, hud, false);
            });
        }

        internal static MissionsScreen Screen() =>Object.FindAnyObjectByType<MissionsScreen>();
    }
}

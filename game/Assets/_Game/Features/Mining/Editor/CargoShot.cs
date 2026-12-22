using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Mining.View;
using UnityEngine;

namespace GD.Features.Mining.Editor
{
    /// <summary>Picking up ore for <c>node tools/unity.js shot</c>, on a desktop and a small phone: a rock taken into an empty hold (out/unity/pickup.png: its line beside the ship counts up), one that only partly fits
    /// (pickup-full.png: the line says what went in, "HOLD FULL" under the ship) and one reached with a full hold (cargo-full.png: refused, its corners flash red). Then the hold is emptied again for the pictures after it.</summary>
    public static class CargoShot
    {
        [SnapshotShot(12)]
        public static void Full(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var mining = Object.FindAnyObjectByType<MiningView>();
            if (!hud || !mining) { Debug.LogError("Snapshot: no HudView or MiningView in the game"); return; }
            var sim = root.Driver.Sim;
            var notes = Object.FindAnyObjectByType<PickupNotes>();
            if (!notes) { Debug.LogError("Snapshot: no PickupNotes in the game"); return; }
            sim.World.Find<Hold>().Get(1).Items.Clear();
            var rock = Nearest(sim, 0);
            if (rock == 0) { Debug.LogError("Snapshot: Mining has no rock to take"); return; }
            Reach(root, rock);
            root.Driver.Step(12);   // the line is still counting up
            Both(root, cam, hud, notes, "pickup");

            notes.Clear();
            sim.Send(new Command(Sim.Mining.Fill, 1));
            root.Driver.Step(1);
            var items = sim.World.Find<Hold>().Get(1).Items;
            var other = Nearest(sim, rock);
            items.Add(sim.World.Find<Sim.Rock>().Get(other).Ore, -7);   // room for a few pieces only
            Reach(root, other);
            root.Driver.Step(40);
            mining.PoseTime = 190f;
            Both(root, cam, hud, notes, "pickup-full");
            notes.Clear();

            rock = Nearest(sim, 0);
            var rockAt = sim.World.Bodies.Get(rock).Pos;
            sim.World.Bodies.Get(1) = Body.At(rockAt + new Vec2(-9f, -4f));
            sim.Send(new Command(Sim.Mining.Fill, 1));
            root.Driver.Step(1);
            sim.Send(new Command(Pickups.Take, rock));
            root.Driver.Step(1);
            mining.PoseTime = 200f;
            Snapshot.DrawAll(root);   // the rock is in the queue
            for (int i = 0; i < 300 && sim.World.Find<Errand>().Get(1).Count > 0; i++) root.Driver.Step(1);
            Snapshot.DrawAll(root);   // reached with a full hold: refused
            Debug.Log($"Snapshot: refused rocks {mining.Refused}, tag \"{mining.Marks.TagLabel?.Name}\"");
            HudShot.Crisp(() =>
            {
                mining.PoseTime = 200.09f;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "cargo-full");
                HudShot.Take(root, cam, hud, 844, 390, true, "cargo-full-phone");
            });
            mining.PoseTime = null;
            sim.World.Find<Hold>().Get(1).Items.Clear();
            root.Driver.Step(1);
        }

        /// <summary>The whole rock nearest to the start (on the west, clear of the station), but not <paramref name="not"/>.</summary>
        static int Nearest(Simulation sim, int not)
        {
            var rocks = sim.World.Find<Sim.Rock>();
            var found = 0;
            var best = float.MaxValue;
            for (int id = 1; id < sim.World.NextId; id++)
            {
                if (id == not || !rocks.Has(id) || sim.World.Pickups.Get(id).Taken != 0) continue;
                var at = sim.World.Bodies.Get(id).Pos;
                if (at.X < 20f && at.Length < best) { best = at.Length; found = id; }
            }
            return found;
        }

        /// <summary>The ship is put beside the rock, told to take it and flown there.</summary>
        static void Reach(GameRoot root, int rock)
        {
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(1) = Body.At(sim.World.Bodies.Get(rock).Pos + new Vec2(-9f, -4f));
            sim.Send(new Command(Pickups.Take, rock));
            root.Driver.Step(1);
            for (int i = 0; i < 300 && sim.World.Find<Errand>().Get(1).Count > 0; i++) root.Driver.Step(1);
        }

        /// <summary>The picture on a desktop and on a small phone.</summary>
        static void Both(GameRoot root, Camera cam, HudView hud, PickupNotes notes, string name) => HudShot.Crisp(() =>
        {
            Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
            foreach (var (w, h, big, suffix) in new[] { (1920, 1080, false, ""), (667, 375, true, "-phone") })
            {
                ShipLabels.Picture(w, h, big);
                Snapshot.DrawAll(root);   // the ships' labels first: the lines keep clear of them
                notes.Draw();
                HudShot.Take(root, cam, hud, w, h, big, name + suffix);
            }
        });
    }
}

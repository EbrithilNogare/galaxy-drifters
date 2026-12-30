using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Paints.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Paints.Editor
{
    /// <summary>The paints' pictures for <c>node tools/unity.js shot</c> (out/unity/paints-*.png), over the station with 1 000 000 lode: the Garage with the paint wall, on a desktop and on a phone, before anything is bought (paints-garage) and
    /// with Royal Blue bought and on the Nano (paints-garage-blue), other pages and paints tried on (dark, light and earned ones), and the Nano in a few paints in flight beside another ship (paints-flight-*.png, the ship next to it keeps its colours).</summary>
    public static class PaintsShot
    {
        [SnapshotShot(13)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                var sim = root.Driver.Sim;
                Do(root, "debug.lode", new Vec2(1000000, 0));
                Both(root, cam, hud, "paints-garage", "nano");
                Do(root, PaintsFeature.BuyOf("blue"));
                Do(root, PaintsFeature.SetOf("blue"));
                Both(root, cam, hud, "paints-garage-blue", "nano");
                Both(root, cam, hud, "paints-garage-other", "micro");
                Both(root, cam, hud, "paints-garage-try", "micro", "sand");   // Cocoa Cream tried on a ship not owned
                Both(root, cam, hud, "paints-garage-moss", "nano", "green");   // a paint of another galaxy: where it is sold
                Both(root, cam, hud, "paints-garage-won", "nano", "copper");   // a paint an achievement gives, tried on
                Both(root, cam, hud, "paints-garage-gold", "bigs", "gold");   // a black paint on a big ship
                Both(root, cam, hud, "paints-garage-bone", "mids", "bone");   // a white one
                Both(root, cam, hud, "paints-garage-long", "maxt");   // the longest class name (15 letters): the model keeps below the title
                hud.Close();
                HudShot.Go(root, hud, false);
                Flight(root, cam, sim, "blue");
                foreach (var paint in new[] { "steel", "yellow", "gold" })
                {
                    HudShot.Go(root, hud, true);   // painting needs the dock
                    if (paint != "steel") Do(root, PaintsFeature.BuyOf(paint));
                    Do(root, PaintsFeature.SetOf(paint));
                    HudShot.Go(root, hud, false);
                    Flight(root, cam, sim, paint);
                }
                HudShot.Go(root, hud, true);
                Do(root, PaintsFeature.SetOf("steel"));   // the later pictures expect the Nano in the free paint
                ShipPicture.FreeAll();
                HudShot.Go(root, hud, false);
            });
        }

        static void Do(GameRoot root, string type, Vec2? point = null)
        {
            root.Driver.Sim.Send(new Command(type, 1, point ?? Vec2.Zero));
            root.Driver.Step(2);
        }

        static void Both(GameRoot root, Camera cam, HudView hud, string name, string ship, string tried = null)
        {
            void Open(HudView h)
            {
                ScreenRemote.Open("Garage", -1f, ship);
                if (tried == null) return;
                h.Draw();
                h.Slots.RackOf("Garage").Pick(ship, tried, h.FrameRoot.GetComponentsInChildren<MonoBehaviour>(true).First(b => b.GetType().Name == "GarageScreen").transform);
                h.Draw();
            }

            ShipPicture.FreeAll();
            HudShot.Take(root, cam, hud, 1920, 1080, false, name, h => Open(h));
            ShipPicture.FreeAll();
            HudShot.Take(root, cam, hud, 2340, 1080, true, name + "-phone", h => Open(h));
            if (tried == null) return;
            ShipPicture.FreeAll();
            HudShot.Take(root, cam, hud, 844, 390, true, name + "-tight", h => Open(h));   // the tightest phone
        }

        /// <summary>The Nano a little way from the first ship that is not the player's, close in; then back where it was, over the station.</summary>
        static void Flight(GameRoot root, Camera cam, Simulation sim, string paint)
        {
            var was = sim.World.Bodies.Get(1);
            int npc = 0;
            foreach (var id in root.Bodies.Entities)
                if (id != 1 && sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && root.Bodies.Of(id) && npc == 0) npc = id;
            if (npc == 0) { Debug.LogError("Snapshot: Paints has no other ship to stand beside"); return; }
            sim.World.Bodies.Get(1) = Body.At(sim.World.Bodies.Get(npc).Pos + new Vec2(-9f, 2f));
            root.Driver.Step(2);
            Snapshot.DrawAll(root);
            var zoom = Object.FindAnyObjectByType<GameCamera>();
            zoom.SetZoom(0f);
            zoom.LookAt(Vector3.Lerp(root.Bodies.Of(1).position, root.Bodies.Of(npc).position, .5f));
            Snapshot.Render(cam, 1920, 1080, "paints-flight-" + paint);
            Debug.Log("Snapshot: Paints flight beside ship " + npc + " (" + sim.World.Npcs.Get(npc).Class + ")");
            zoom.SetZoom(1f);
            sim.World.Bodies.Get(1) = was;
            root.Driver.Step(2);
        }
    }
}

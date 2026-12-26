using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using UnityEngine;

namespace GD.Features.Sol.Editor
{
    /// <summary>Setik in pictures (out/unity/setik-*.png): the arrival from the Leaving, the star in the whole ring over the place beside Folio Station (phones too), the station before their language is known and after it, the Sand paint there and at a station that does not sell it, the lost ship of
    /// "A book for the lab", an old wreck, the archive, the great pack, the arc to Tessar with its toll, and the map.</summary>
    public static class SetikShot
    {
        [SnapshotShot(235)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            var before = GameData.Load().Get(MainMission.Topic()).Select(m => m.Id).TakeWhile(id => id != "tesk-ledger").ToList();
            void Story(SaveData s) => s.Missions = new MissionsSave { Track = MissionsFeature.Main, Done = before };
            var (root, cam, hud, view) = TessarShot.Game("setik", "leaving", 8240, false, Story);
            if (!hud || !view) { Debug.LogError("Snapshot: no HudView or JumpView in Setik"); return; }
            var system = SolFeature.Of(root.Driver.Sim);
            var station = system.Stations[0].At;
            void Desk(string name) => HudShot.Take(root, cam, hud, 1920, 1080, false, name);
            void Phone(string name) { HudShot.Take(root, cam, hud, 2340, 1080, true, name + "-phone"); HudShot.Take(root, cam, hud, 844, 390, true, name + "-tight"); }
            HudShot.Crisp(() =>
            {
                Desk("setik-arrival");
                TessarShot.Hold(root, system.Start, 3);
                Desk("setik-start");
                Phone("setik-start");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "setik-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                hud.Close();
                TessarShot.Hold(root, new Vec2(462f, 292f), 3);
                Desk("setik-lost-ship");
                Phone("setik-lost-ship");
                TessarShot.Hold(root, new Vec2(255f, -222f), 3);
                Desk("setik-wreck");
                TessarShot.Hold(root, new Vec2(-452f, 290f), 3);
                Desk("setik-archive");
                TessarShot.Hold(root, system.Homes[0].At + new Vec2(4f, -14f), 3);
                Desk("setik-pack");
                TessarShot.Hold(root, station, 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "setik-locked", h => ScreenRemote.Open?.Invoke("Trade", -1f, "Buy"));
                HudShot.Take(root, cam, hud, 844, 390, true, "setik-locked-tight", h => ScreenRemote.Open?.Invoke("Trade", -1f, "Buy"));
                hud.Close();
            });
            (root, cam, hud, view) = TessarShot.Game("setik", "tessar", 180000, false, s => s.Lab.Done.Add("tesk"));
            HudShot.Crisp(() =>
            {
                TessarShot.Panel(root, cam, hud, view, 1920, 1080, false, "setik-toll");
                TessarShot.Hold(root, station, 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "setik-open", h => ScreenRemote.Open?.Invoke("Trade", -1f, "Buy"));
                HudShot.Take(root, cam, hud, 844, 390, true, "setik-open-tight", h => ScreenRemote.Open?.Invoke("Trade", -1f, "Buy"));
                hud.Close();
                HudShot.Take(root, cam, hud, 1920, 1080, false, "setik-sand", Sand);
                for (var id = 1; id < root.Driver.Sim.World.NextId; id++) if (root.Driver.Sim.World.Docks.Has(id)) { ref var d = ref root.Driver.Sim.World.Docks.Get(id); d.Name = "Earth Station"; d.Race = null; }
                HudShot.Take(root, cam, hud, 1920, 1080, false, "setik-sand-elsewhere", Sand);
                HudShot.Take(root, cam, hud, 844, 390, true, "setik-sand-elsewhere-tight", Sand);
                hud.Close();
            });
        }

        /// <summary>The Garage with the Sand paint tried on the ship flown.</summary>
        static void Sand(HudView h)
        {
            var ship = Object.FindAnyObjectByType<GameRoot>().Driver.Sim.World.Ships.Get(1).Class;
            ScreenRemote.Open("Garage", -1f, ship);
            h.Draw();
            h.Slots.RackOf("Garage").Pick(ship, "sand", h.FrameRoot.GetComponentsInChildren<MonoBehaviour>(true).First(b => b.GetType().Name == "GarageScreen").transform);
            h.Draw();
        }
    }
}

using System.Globalization;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Garage.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Garage.View
{
    /// <summary>For some seconds a line at the top says that a lost ship is whole again (<see cref="GarageFeature.Mended"/>), wherever the pilot is, also right after a start when its time ran out while the game was closed. It counts ticks.</summary>
    public sealed class MendedLine : MonoBehaviour
    {
        const int Top = 64, Rank = 1, Seconds = 7;

        ViewContext view;
        TopLine line;
        string words;
        long until = -1;

        /// <summary>What the line says now, or null (the tests).</summary>
        public string Words => line != null && line.Shown ? words : null;

        public static MendedLine Start(ViewContext view)
        {
            var self = new GameObject("Ship repaired").AddComponent<MendedLine>();
            self.view = view;
            self.line = new TopLine(view.Hud, UiRoot.Create("Repaired HUD", 8, self.transform), "Ship repaired", Top, Rank, TopLine.UnderStatus);
            view.Driver.Ticked += self.Hear;
            return self;
        }

        void OnDestroy() { if (view != null && view.Driver) view.Driver.Ticked -= Hear; }

        void Hear(Simulation sim)
        {
            foreach (var e in sim.Events.Items)
            {
                if (e.Type != GarageFeature.Mended || e.Entity != view.Player) continue;
                words = Say(view.Data.Get(Ships.Topic())[e.Other].Name);
                until = sim.Tick + Seconds * Simulation.TickRate;
            }
            Draw(sim);
        }

        public static string Say(string ship) => string.Format(CultureInfo.InvariantCulture, "Your {0} is repaired. Board it at any station.", ship);

        void Draw(Simulation sim)
        {
            if (sim.Tick < until) line.Show(words, Palette.Good); else line.Hide();
        }
    }
}

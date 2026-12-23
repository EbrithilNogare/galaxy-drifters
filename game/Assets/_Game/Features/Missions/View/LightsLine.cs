using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Missions.View
{
    /// <summary>The line at the top on a trail that is flown unseen (<see cref="MainMission.Unseen"/>): what to do when the lights go off, and that somebody saw the ship (under the line of the system's own rule); and the player's ship drawn dark meanwhile.</summary>
    public sealed class LightsLine : MonoBehaviour
    {
        const int Top = 88, PhoneTop = 186, Rank = 2;
        const int Seconds = 7;
        public const string Off = "Lights off. Do not fire. Avoid every glimmer.", Seen = "They saw you. Go back to the first mark.";

        ViewContext view;
        TopLine line;
        bool dark;
        readonly DarkShip ship = new DarkShip();
        string words;
        long until;

        /// <summary>What it says now, or null (the tests).</summary>
        public string Text => line.Shown ? words : null;
        /// <summary>The player's ship is drawn dark.</summary>
        public bool Dark => ship.Ship;

        public static LightsLine Start(ViewContext view)
        {
            var self = new GameObject("Lights line").AddComponent<LightsLine>();
            self.view = view;
            self.line = new TopLine(view.Hud, UiRoot.Create("Lights line HUD", 8, self.transform), "Lights", Top, Rank, PhoneTop);
            view.Driver.Ticked += self.Tick;
            return self;
        }

        void OnDestroy() { if (view?.Driver) view.Driver.Ticked -= Tick; }

        void Tick(Simulation sim)
        {
            var now = LightsOut.Is(sim.World, view.Player);
            if (now && !dark) Say(sim, Off);
            dark = now;
            foreach (var e in sim.Events.Items) if (e.Type == MissionsFeature.Spotted && e.Entity == view.Player) Say(sim, Seen);
        }

        void Say(Simulation sim, string what) { words = what; until = sim.Tick + Seconds * Simulation.TickRate; }

        void LateUpdate() => Draw();

        /// <summary>One frame (the editmode tests and the pictures call it: Unity runs no LateUpdate there).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            ship.Take(sim != null && LightsOut.Is(sim.World, view.Player) ? view.Bodies.Of(view.Player) : null);
            if (sim != null && words != null && sim.Tick < until) line.Show(words, words == Seen ? Palette.Amber : Palette.Chosen); else line.Hide();
        }
    }
}

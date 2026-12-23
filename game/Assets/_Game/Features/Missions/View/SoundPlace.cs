using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Missions.View
{
    /// <summary>The places of the Umbra's missions: a voice that sends out waves (<see cref="MainMission.Voice"/>), and a harbour that listens (<see cref="MainMission.Quiet"/>): its circle, and the line at the top that says to fly slowly, or that the ship was too loud.</summary>
    public sealed class SoundPlace : MonoBehaviour
    {
        const int Top = 88, PhoneTop = 186, Rank = 3;
        /// <summary>The line comes this far before the circle (cells), so there is time to brake.</summary>
        const float Before = 45f, VoiceReach = 46f;
        public const string Slow = "They listen. Fly slowly: steer close to your ship.", Hush = "Quiet enough. Keep it so.", Loud = "Too loud. Leave, then come in slowly.";

        ViewContext view;
        IReadOnlyList<MainMission> missions;
        TopLine line;
        SoundWaves waves;
        Simulation of;
        bool turnedAway;
        string words;

        /// <summary>What the line says now, or null; and the waves (the tests).</summary>
        public string Text => line.Shown ? words : null;
        public SoundWaves Waves => waves;

        public static SoundPlace Start(ViewContext view)
        {
            var self = new GameObject("Sound place").AddComponent<SoundPlace>();
            self.view = view;
            self.missions = view.Data.Get(MainMission.Topic());
            self.line = new TopLine(view.Hud, UiRoot.Create("Sound place HUD", 8, self.transform), "Listen", Top, Rank, PhoneTop);
            self.waves = new SoundWaves("Voice", self.transform);
            view.Driver.Ticked += self.Tick;
            return self;
        }

        void OnDestroy() { if (view?.Driver) view.Driver.Ticked -= Tick; }

        void Tick(Simulation sim)
        {
            if (sim != of) { of = sim; turnedAway = false; }
            foreach (var e in sim.Events.Items) if (e.Type == MissionsFeature.TooLoud && e.Entity == view.Player) turnedAway = true;
        }

        void LateUpdate() => Draw();

        /// <summary>One frame (the editmode tests and the pictures call it: Unity runs no LateUpdate there).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            var store = sim?.World.Find<Orders>();
            var main = store != null && store.Has(view.Player) ? MissionsFeature.Current(missions, store.Get(view.Player)) : null;
            if (main == null || !(main.Voice || main.Quiet > 0f) || !MissionsView.InSystem(view, main) || !sim.World.Bodies.Has(view.Player)) { waves.Hide(); line.Hide(); return; }
            var now = (sim.Tick + view.Driver.Alpha) / Simulation.TickRate;
            var at = SimSpace.ToWorld(main.Goal.At);
            if (main.Voice) { waves.Draw(at, VoiceReach, SoundWaves.Pale, now, 1f, 7f, 0f); line.Hide(); return; }
            var away = (sim.World.Bodies.Get(view.Player).Pos - main.Goal.At).Length;
            if (away > main.QuietFrom) turnedAway = false;
            waves.Draw(at, main.QuietFrom, turnedAway ? Palette.Amber : SoundWaves.Pale, now, main.Goal.Radius, -5f, 1f);
            if (away > main.QuietFrom + Before) { line.Hide(); return; }
            var fast = Noise.Throttle(sim.World, view.Player) > main.Quiet;
            words = turnedAway ? Loud : fast ? Slow : Hush;
            line.Show(words, turnedAway || fast ? Palette.Amber : Palette.Chosen);
        }
    }
}

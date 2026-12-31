using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Missions.View
{
    /// <summary>The places of the Umbra's missions: a voice that sends out waves (<see cref="MainMission.Voice"/>), and a harbour that listens (<see cref="MainMission.Quiet"/>): its circle, and the line at the top that says to fly slowly, or that the ship was too loud.
    /// Each is drawn while its mission is open, the main one or a side one, tracked or not.</summary>
    public sealed class SoundPlace : MonoBehaviour
    {
        const int Top = 88, PhoneTop = 186, Rank = 3;
        /// <summary>The line comes this far before the circle (cells), so there is time to brake.</summary>
        const float Before = 45f, VoiceReach = 46f;
        public const string Slow = "They listen. Fly slowly: steer close to your ship.", Hush = "Quiet enough. Keep it so.", Loud = "Too loud. Leave, then come in slowly.";

        ViewContext view;
        IReadOnlyList<MainMission> missions;
        TopLine line;
        readonly List<(MainMission mission, SoundWaves waves)> places = new List<(MainMission, SoundWaves)>();   // every mission that sounds, with its waves
        Simulation of;
        bool turnedAway;
        string words;

        /// <summary>What the line says now, or null (the tests).</summary>
        public string Text => line.Shown ? words : null;
        /// <summary>The waves of that mission's place, or null when it has none (the tests).</summary>
        public SoundWaves Of(string mission) => places.Find(p => p.mission.Id == mission).waves;

        public static SoundPlace Start(ViewContext view)
        {
            var self = new GameObject("Sound place").AddComponent<SoundPlace>();
            self.view = view;
            self.missions = view.Data.Get(MainMission.Topic());
            self.line = new TopLine(view.Hud, UiRoot.Create("Sound place HUD", 8, self.transform), "Listen", Top, Rank, PhoneTop);
            foreach (var m in self.missions)
                if (m.Voice || m.Quiet > 0f) self.places.Add((m, new SoundWaves(m.Voice ? "Voice" : "Harbour", self.transform)));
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
            var has = store != null && store.Has(view.Player) && sim.World.Bodies.Has(view.Player);
            var o = has ? store.Get(view.Player) : default;
            var said = false;
            foreach (var (m, waves) in places)
            {
                var open = has && (m.Side ? MissionsFeature.Side(missions, o, m.Id) : MissionsFeature.Current(missions, o)) == m;
                if (!open || !MissionsView.InSystem(view, m)) { waves.Hide(); continue; }
                var now = (sim.Tick + view.Driver.Alpha) / Simulation.TickRate;
                var at = SimSpace.ToWorld(m.Goal.At);
                if (m.Voice) { waves.Draw(at, VoiceReach, SoundWaves.Pale, now, 1f, 7f, 0f); continue; }
                var away = (sim.World.Bodies.Get(view.Player).Pos - m.Goal.At).Length;
                if (away > m.QuietFrom) turnedAway = false;
                waves.Draw(at, m.QuietFrom, turnedAway ? Palette.Amber : SoundWaves.Pale, now, m.Goal.Radius, -5f, 1f);
                if (away > m.QuietFrom + Before) continue;
                var fast = Noise.Throttle(sim.World, view.Player) > m.Quiet;
                words = turnedAway ? Loud : fast ? Slow : Hush;
                line.Show(words, turnedAway || fast ? Palette.Amber : Palette.Chosen);
                said = true;
            }
            if (!said) line.Hide();
        }
    }
}

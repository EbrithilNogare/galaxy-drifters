using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Settings.View
{
    /// <summary>After the quick test chose the graphics on the first start: one line in the first seconds that says which, and where to change it. It counts ticks, so it waits while the game stands still, and then it is gone.</summary>
    sealed class FoundLine : MonoBehaviour
    {
        const int Top = 64, Rank = 0;   // every other line is worth more

        ViewContext view;
        TopLine line;
        string words;
        long until = -1;
        float seconds;

        public static void Show(ViewContext view, string preset, float seconds)
        {
            var self = new GameObject("Graphics found").AddComponent<FoundLine>();
            self.view = view; self.seconds = seconds;
            self.words = "Graphics: " + preset + ", found for this device. Change it in Settings.";
            self.line = new TopLine(view.Hud, UiRoot.Create("Found HUD", 8, self.transform), "Found", Top, Rank, TopLine.UnderStatus);
        }

        void Update()
        {
            if (view.Driver.Sim is not { } sim) return;
            if (until < 0) until = sim.Tick + (long)(seconds * Simulation.TickRate);
            if (sim.Tick < until) line.Show(words, Palette.Normal);
            else { line.Hide(); Destroy(gameObject); }
        }
    }
}

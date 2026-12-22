using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.SystemRules.View
{
    /// <summary>The View of a system's rule (docs/design/03-universe-zones.md → Zone rules). On entering a system with a rule it says its words in one line at the top (<see cref="TopLine"/>), once, from the first time the ship
    /// is not docked; while the rule drains the shield, the HUD's shield bar shows as halted. It reads Core's <see cref="Conditions"/> and gets the words from whoever knows the system (App/View/FeatureList.cs).</summary>
    [DefaultExecutionOrder(117)]
    public sealed class SystemRulesView : MonoBehaviour
    {
        /// <summary>How long the words show, in seconds.</summary>
        public const int Seconds = 8;
        // on a phone the status panel and the menu keys leave no room beside them: the line stands under the panel
        const int Top = 64, PhoneTop = 156, Rank = 1;

        ViewContext view;
        UiRoot root;
        TopLine line, phoneLine;
        string words;
        long until = -1;

        /// <summary>What it says now, or null (the tests).</summary>
        public string Text => line != null && (line.Shown || phoneLine.Shown) ? words : null;

        /// <summary><paramref name="words"/>: the text of the rule of the system the game is in; empty: no rule, nothing to say.</summary>
        public static SystemRulesView Start(ViewContext view, string words)
        {
            var self = new GameObject("System rules").AddComponent<SystemRulesView>();
            self.view = view;
            view.Hud.Halt(HudSlots.Shield, Drained);
            DarkSight.Start(view, self.transform);
            if (string.IsNullOrEmpty(words)) return self;
            self.words = words;
            self.root = UiRoot.Create("System rules HUD", 8, self.transform);
            self.line = new TopLine(view.Hud, self.root, "Rule", Top, Rank);
            self.phoneLine = new TopLine(view.Hud, self.root, "Rule (phone)", PhoneTop, Rank);
            return self;
        }

        static bool Drained(Simulation sim, int player) => sim.World.Conditions.Has(player) && sim.World.Conditions.Get(player).ShieldDrain > 0f;

        void LateUpdate() => Draw();

        /// <summary>One frame of drawing (the editmode tests and the pictures call it: Unity runs no LateUpdate there).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            if (line == null || sim == null) return;
            var world = sim.World;
            if (until < 0)
            {
                // the rule is on the ship from the first tick; a ship at a station is not in flight yet
                if (!world.Conditions.Has(view.Player) || !world.Bodies.Has(view.Player) || Dock.At(world, world.Bodies.Get(view.Player).Pos, out _)) return;
                until = sim.Tick + Seconds * Simulation.TickRate;
            }
            var on = sim.Tick < until;
            (root.Big ? line : phoneLine).Hide();
            if (on) (root.Big ? phoneLine : line).Show(words, Palette.Amber);
            else (root.Big ? phoneLine : line).Hide();
        }
    }
}

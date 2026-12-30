using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>What an alien says before it attacks, to a pilot who understands it (the big skill Plain speech, <see cref="Sim.Combat.Warns"/>): one line at the top while its alert lasts, the nearest one's when more of them warn. It is all there is to see of an Oolm in the dark.</summary>
    public sealed partial class CombatView
    {
        const int WarnTop = 88, WarnPhoneTop = 186, WarnRank = 4;
        TopLine warning;
        string inked;
        Color32 ink = Palette.Amber;

        /// <summary>What is said now, or null (the tests).</summary>
        public string Warning { get; private set; }

        void Warn(Simulation sim, Store<Fighter> fighters)
        {
            var world = sim.World;
            Warning = null;
            Foe speaker = null;
            if (Perks.Has(world, view.Player, BigPerk.PlainSpeech) && world.Bodies.Has(view.Player))
            {
                var at = world.Bodies.Get(view.Player).Pos;
                var nearest = float.MaxValue;
                for (int id = 1; id < world.NextId; id++)
                {
                    if (!fighters.Has(id) || fighters.Get(id).Alert == 0 || !world.Npcs.Has(id) || !world.Bodies.Has(id)) continue;
                    if (!foes.TryGetValue(world.Npcs.Get(id).FoeId, out var foe) || foe.Warns == null || !Sim.Combat.Warns(world, view.Player, foe)) continue;
                    var away = (world.Bodies.Get(id).Pos - at).Length;
                    if (away < nearest) { nearest = away; Warning = foe.Warns; speaker = foe; }
                }
            }
            if (Warning == null) { warning?.Hide(); return; }
            warning ??= new TopLine(view.Hud, UiRoot.Create("Warning HUD", 8, transform), "Alien warning", WarnTop, WarnRank, WarnPhoneTop);
            if (inked != speaker.Color && ColorUtility.TryParseHtmlString(speaker.Color, out var c)) { inked = speaker.Color; ink = c; }   // in the colour of its people, unlike the game's own hints
            warning.Show(Warning, ink);
        }
    }
}

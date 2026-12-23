using GD.Core.Sim;
using GD.Features.Combat.Sim;
using GD.UI;

namespace GD.Features.Combat.View
{
    public sealed partial class CombatView
    {
        /// <summary>Said for a few seconds when the pack you fight calls the next (docs/design/04-combat-death.md → Packs): time to leave, or to be ready. In the row of "Weapons locked", which shows only at a station, where nobody hunts.</summary>
        public const string PackText = "They called another pack";
        long packUntil;

        void PackCalled(Simulation sim)
        {
            foreach (var e in sim.Events.Items)
                if (e.Type == Combat.Sim.Combat.Called) packUntil = sim.Tick + 2 * (long)lockedTicks;
        }

        readonly System.Collections.Generic.Dictionary<(string, int), string> packNames = new System.Collections.Generic.Dictionary<(string, int), string>();

        /// <summary>Whether this ship carries the name of its pack: the focused one of it, else the first; "Krett scout x3" while more than one is there and none is focused. The Sim says who flies together
        /// (data/combat.json packReach).</summary>
        bool Speaks(Simulation sim, int id, Foe foe, Store<Fighter> fighters, out string name)
        {
            name = foe.Name;
            if (id == focused) return true;
            packReach = packReach > 0f ? packReach : CombatTuning.Of(view.Data).PackReach / Ships.PixelsPerCell;
            var here = sim.World.Bodies.Get(id).Pos;
            var n = 1;
            for (int other = 1; other < sim.World.NextId; other++)
            {
                if (other == id || !fighters.Has(other) || !sim.World.Npcs.Has(other) || !view.Bodies.Of(other) || !foes.TryGetValue(sim.World.Npcs.Get(other).FoeId, out var kind) || kind.Pack != foe.Pack) continue;
                if ((sim.World.Bodies.Get(other).Pos - here).Length > packReach) continue;
                if (other < id || other == focused) return false;
                n++;
            }
            if (n > 1 && !packNames.TryGetValue((foe.Id, n), out name)) packNames[(foe.Id, n)] = name = foe.Name + " x" + n;
            return true;
        }
        float packReach;

        /// <summary>The line at the top this frame: the refused press first, then the called pack.</summary>
        void Lines(Simulation sim, Store<Fighter> fighters)
        {
            if (Locked(sim, fighters)) locked.End(true);
            else if (sim.Tick < packUntil && fighters.Has(view.Player)) locked.Say(PackText, Palette.Bad);
            else locked.End(false);
        }
    }
}

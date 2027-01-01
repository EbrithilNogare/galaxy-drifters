using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;

namespace GD.Features.Combat.View
{
    /// <summary>The words for a lost ship (docs/design/04-combat-death.md → Ship loss): from the Sim's <see cref="Sim.Combat.Downfall"/> into <see cref="GD.Core.View.ShipLoss.Why"/>, where the Garage reads them.</summary>
    public sealed partial class CombatView
    {
        void Explain(GD.Core.View.LostShip lost)
        {
            foreach (var e in view.Driver.Sim.Events.Items)
                if (e.Type == Sim.Combat.Downfall && e.Entity == view.Player) view.Loss.Why = Words(view.Data, e.Other, (int)e.Point.X, (Harm)(int)e.Value);
        }

        /// <summary>What destroyed the ship, how, and what helps.</summary>
        public static (string who, string how, string tip) Words(DataSet data, int foe, int shooters, Harm how)
        {
            var name = foe > 0 ? data.Get(Foe.Topic()).ElementAt(foe - 1).Name : null;
            if (how == Harm.Rock || name == null) return ("Loose rocks", "Beyond the rim of a system rocks fly faster than you do.", "Turn back when the warning shows.");
            var who = shooters > 1 ? name + " and " + (shooters - 1) + " more" : name;
            switch (how)
            {
                case Harm.Lance: return (who, "Its heavy shot did most of the damage.", "When its line stands still, fly out of it to the side.");
                case Harm.Ram: return (who, "Its ram did most of the damage.", "It flies straight along its lane. Leave the lane to the side.");
                case Harm.Circle: return (who, "Its circles did most of the damage.", "Leave a circle before it bursts, and keep moving.");
                case Harm.Mine: return (who, "Its mines did most of the damage.", "Mines step closer while you wait. Shoot the ship that lays them.");
            }
            if (shooters > 2) return (who, shooters + " ships shot at you at once.", "Shoot the weakest first, or leave in time: the hull mends after a fight.");
            var pause = CombatTuning.Of(data).ShieldPause.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            return (who, "Its beams were stronger than your shield.", "An empty shield waits " + pause + " s before it charges. Fly out of reach before it is empty.");
        }
    }
}

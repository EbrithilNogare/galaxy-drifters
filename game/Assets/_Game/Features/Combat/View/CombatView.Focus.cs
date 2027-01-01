using GD.Core.Sim;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>What is written over the ships (<see cref="ShipMarks"/>, in the 3D scene): the name and tag over every NPC ship the camera sees; on the one clicked, its corner brackets and, if it can be fought, its shield and HP bars.</summary>
    public sealed partial class CombatView
    {
        public const string Hostile = "Hostile", Fighting = "In combat";
        /// <summary>The ship that has the brackets now (0: none) and whether it is one that can be fought (its bars show).</summary>
        int focused;
        bool focusedFights;

        public int Focused => focused;

        /// <summary>Which ship is focused: the one the last click marked (a ship that cannot be fought), else the one the player aims at.</summary>
        void ChooseFocus(Simulation sim, Store<Fighter> fighters)
        {
            focused = 0; focusedFights = false;
            if (picked != 0 && sim.World.Alive(picked) && view.Bodies.Of(picked)) { focused = picked; return; }
            picked = 0;
            if (!fighters.Has(view.Player)) return;
            var target = fighters.Get(view.Player).Target;
            if (target != 0 && sim.World.Alive(target) && fighters.Has(target) && view.Bodies.Of(target) && ships.ContainsKey(target)) { focused = target; focusedFights = true; }
        }

        /// <summary>The name and tag of an NPC ship that is not one of your own side (a friendly pilot's rank and name are on its own label, drawn by the feature that flies it); bars only on the focused one; <paramref name="alert"/> above 0: the alert mark.</summary>
        void Label(Simulation sim, int id, Transform model, Ship ship, ref Fighter f, Store<Fighter> fighters, float alert)
        {
            var world = sim.World;
            if (!world.Npcs.Has(id) || world.Npcs.Get(id).Friendly || world.Npcs.Get(id).Silent) return;   // a silent one has no name, tag or bars until it is hit
            var cls = world.Npcs.Get(id).FoeId;
            var name = cls != null && foes.TryGetValue(cls, out var foe) ? foe.Name : "Ship";
            var color = Mark(sim, id, fighters);
            var bars = id == focused;
            if (foes.TryGetValue(cls ?? "", out var kind) && kind.Pack != null && !Speaks(sim, id, kind, fighters, out name)) return;   // one name for a pack: three would write over each other
            marks.Label(id, model.position, ship.Reach, name, TagOf(color), color, bars ? Share(f.Hp, f.HpMax) : -1f, bars ? f.ShieldMax > 0f ? Share(f.Shield, f.ShieldMax) : -1f : 0f, alert, hostile, f.Silk ? Silk.Bar : f.Gel ? Gel.Bar : default);
        }

        /// <summary>The corner brackets round the focused ship, in the colour of who it is.</summary>
        void Focus(Simulation sim, Store<Fighter> fighters)
        {
            if (focused == 0) return;
            var model = view.Bodies.Of(focused);
            marks.Marker(model.position, (focusedFights ? ships[focused].Reach : Reach(focused, model)) + .6f, Mark(sim, focused, fighters));
        }

        /// <summary>The word under the name of a ship that is a danger: its colour in words; a calm one has none (the user, 2027-01-01) (<see cref="Mark"/>).</summary>
        string TagOf(Color c) => c == hostile ? Hostile : c == attack ? Fighting : "";

        static float Share(float v, float max) => max > 0 ? Mathf.Clamp01(v / max) : 0f;
    }
}

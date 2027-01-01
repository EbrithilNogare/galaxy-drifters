using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>The guns on a ship (decisions 2026-12-14: a ship flies with exactly the guns fitted, no laser = no gun): on each laser anchor the model of the module on that slot (data/modules.json <c>model</c>:
    /// gun_laser, gun_shard), nothing on an empty slot. Who says what is on the slots: the feature that fits ships (<see cref="ShipGear"/>), else an NPC's data/foes.json <c>guns</c>, else the player's start gear of
    /// data/combat.json (a game without the fitting feature). Made again only when the list changes.</summary>
    public sealed partial class CombatView
    {
        string[] startGuns;
        readonly HashSet<string> missing = new HashSet<string>();

        IReadOnlyList<string> GunsOf(Simulation sim, int id)
        {
            if (view.Gear.GunsOf(sim, id) is { } said) return said;
            if (sim.World.Npcs.Has(id)) return foes.TryGetValue(sim.World.Npcs.Get(id).FoeId, out var foe) ? foe.Guns : System.Array.Empty<string>();
            return startGuns ??= CombatTuning.Of(view.Data).Lasers;
        }

        static bool Same(string[] mounted, IReadOnlyList<string> guns)
        {
            if (mounted == null || mounted.Length != guns.Count) return false;
            for (var i = 0; i < guns.Count; i++)
                if (mounted[i] != (string.IsNullOrEmpty(guns[i]) ? null : guns[i])) return false;
            return true;
        }

        /// <summary>Puts the guns of <paramref name="guns"/> on the ship's laser anchors when they are not there yet (and takes away the ones no longer fitted).</summary>
        void Arm(Ship ship, IReadOnlyList<string> guns, bool hullGuns = false)
        {
            if (Same(ship.Mounted, guns)) return;
            foreach (var g in ship.Guns) if (g) Scrap.Kill(g.gameObject);
            Guns -= ship.Guns.Length;
            var anchors = LaserAnchors(ship.Model);
            var made = new List<Transform>();
            var ends = new List<Vector3>();
            var slots = new List<int>();
            ship.Mounted = new string[guns.Count];
            for (var i = 0; i < guns.Count; i++)
            {
                if (string.IsNullOrEmpty(guns[i])) continue;
                ship.Mounted[i] = guns[i];
                if (!anchors.TryGetValue(i, out var anchor)) continue;
                var gun = hullGuns ? Bare(anchor) : Gun(guns[i], anchor);
                if (!gun) continue;
                made.Add(gun);
                slots.Add(i);
                ends.Add(hullGuns ? Vector3.zero : Muzzle.Of(gun));
            }
            ship.Guns = made.ToArray();
            ship.Muzzles = ends.ToArray();
            ship.Slots = slots.ToArray();
            Guns += ship.Guns.Length;
        }

        /// <summary>A gun that is part of the hull (an alien's): nothing to see, only the point its beam leaves from.</summary>
        static Transform Bare(Transform anchor)
        {
            var point = new GameObject("gun:hull").transform;
            point.SetParent(anchor, false);
            return point;
        }

        bool HullGuns(Simulation sim, int id) => sim.World.Npcs.Has(id) && foes.TryGetValue(sim.World.Npcs.Get(id).FoeId, out var foe) && foe.HullGuns;

        /// <summary>A copy of the module's gun model on the anchor, lying along the ship, with its library parts and the materials' finish; null when the data or the model set has no such gun.</summary>
        Transform Gun(string module, Transform anchor)
        {
            var kind = ModuleKind.Find(view.Data, module);
            var model = kind != null ? set.Find(kind.Model) : null;
            if (!model)
            {
                if (missing.Add(module)) Debug.LogError($"Combat: no gun model for module \"{module}\" in {Models}: run ProjectSetup (Editor/CombatSetup)");
                return null;
            }
            var gun = Instantiate(model, anchor, false);
            gun.name = "gun:" + module;
            gun.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            gun.transform.localScale = Vector3.one;
            ModelParts.Fill(gun, set.parts);
            WorldLook.Finish(gun);
            foreach (var t in gun.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = anchor.gameObject.layer;
            return gun.transform;
        }

        /// <summary>The model's laser anchors by slot (laser_0_nano is slot 0).</summary>
        public static Dictionary<int, Transform> LaserAnchors(Transform model)
        {
            var found = new Dictionary<int, Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (!ModelParts.IsAnchor(t.name, "laser_")) continue;
                var digits = 0;
                while (6 + digits < t.name.Length && char.IsDigit(t.name[6 + digits])) digits++;
                found[int.Parse(t.name.Substring(6, digits))] = t;
            }
            return found;
        }

    }
}

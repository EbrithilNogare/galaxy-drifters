using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Sol.View
{
    /// <summary>The labels over the friendly pilots (decisions 2026-12-14: the systems feel like an online game full of players; 2026-12-19 playtest 5: smaller names, the rank as the player's star badge): the same 3D label as every other ship's
    /// (<see cref="ShipLabels"/>, the shared one in Core's View), in its quiet look. The call sign in the green of an ally (Palette.Ally) with the rank of the pilot's level in front of it as a small copy of the star of the player's badge
    /// (the UI kit's <see cref="RankStar"/>, from <see cref="HudSlots.Rank"/>; the level's number as "L12" when no feature gives ranks); HP and shield bars only while the pilot is the ship the player has focused
    /// (<see cref="HudSlots.Focused"/>; friendly pilots are never fought: with a vitals slot but no numbers for the pilot, both bars show full). Drawn for each friendly ship the camera sees, in objects of Sol's own, so removing Sol takes them away.</summary>
    public sealed class PilotTags
    {
        readonly ViewContext view;
        readonly ShipLabels labels;

        PilotTags(ViewContext view, Transform parent) { this.view = view; labels = ShipLabels.Create(parent); }

        public static PilotTags Create(ViewContext view, Transform parent) => new PilotTags(view, parent);

        /// <summary>How many labels show now, the label over that pilot (null: none) and the shared drawing they are made by (the tests read them).</summary>
        public int Shown => labels.Shown;
        public ShipLabel LabelOf(int id) => labels.Of(id);
        public ShipLabels Labels => labels;

        /// <summary>Sizes the GUI for a picture of this many pixels, phone or not (the editor's pictures and the tests); otherwise the screen the camera draws to decides.</summary>
        public void Use(int width, int height, bool phone) => labels.Use(width, height, phone);

        public void Auto() => labels.Auto();

        /// <summary>Whether a ship is inside a station, under its deck: it has no label there.</summary>
        public System.Func<Transform, bool> Under { get; set; }

        /// <summary>One frame: a label over every friendly pilot that has a drawn body and is on the screen.</summary>
        public void Draw(Simulation sim, Camera camera = null)
        {
            labels.Begin(camera ? camera : view.Camera.Camera);
            var world = sim.World;
            var hud = view.Hud;
            var focus = hud.Focused?.Invoke() ?? 0;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Npcs.Has(id) || !world.Npcs.Get(id).Friendly) continue;
                var model = view.Bodies.Of(id);
                if (!model || Under != null && Under(model)) continue;
                var npc = world.Npcs.Get(id);
                var info = new LabelInfo { Name = npc.Name, Color = Palette.Ally, RankOf = hud.Rank, Level = npc.Level, Quiet = true };
                if (id == focus && hud.Vitals != null) Bars(ref info, hud.Vitals(sim, id));
                labels.Label(id, model, info);
            }
            labels.End();
        }

        /// <summary>The bars of the focused pilot: its numbers when a feature gives any, else full (a friendly pilot cannot be hurt: look only).</summary>
        static void Bars(ref LabelInfo info, VitalsMark? vitals)
        {
            info.Bars = true;
            info.Hp = info.Shield = 1f;
            if (!vitals.HasValue) return;
            var v = vitals.Value;
            info.Hp = v.HpMax > 0f ? Mathf.Clamp01(v.Hp / v.HpMax) : 0f;
            info.Shield = v.ShieldMax > 0f ? Mathf.Clamp01(v.Shield / v.ShieldMax) : 0f;
        }
    }
}

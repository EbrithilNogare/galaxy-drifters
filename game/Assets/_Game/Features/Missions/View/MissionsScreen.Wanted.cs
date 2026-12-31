using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Missions.View
{
    /// <summary>The Wanted board on the Contracts tab (docs/design/08-progress.md → Named bounties): docked at a station of a race whose language the pilot speaks, its named bounties stand over the exchange's table, a row each
    /// (the ship, what stands against it, what it pays), opened like a row of the table with the race's own words and Take. Nowhere else.</summary>
    public sealed partial class MissionsScreen
    {
        string wanted;   // the bounty whose row is open
        readonly List<Bounty> board = new List<Bounty>();

        /// <summary>Opens a row of the Wanted board; the pictures use it.</summary>
        public void OpenBounty(string id)
        {
            wanted = id; offer = -1;
            Build();
        }

        /// <summary>The bounties the station under the ship offers to this pilot, into <see cref="board"/>; returns the station's name (null: no board here).</summary>
        string Board()
        {
            board.Clear();
            var world = Sim.World;
            if (!world.Bodies.Has(view.Player) || !Dock.At(world, world.Bodies.Get(view.Player).Pos, out var dock) || dock.Race == null || Speech.Locked(world, view.Player, dock)) return null;
            foreach (var b in Bounties.Of(Sim)) if (b.Race == dock.Race) board.Add(b);
            return board.Count > 0 ? dock.Name : null;
        }

        /// <summary>The board from <paramref name="y"/> down in <paramref name="parent"/>; returns where it ends.</summary>
        int Wanted(Transform parent, string station, int y, int w)
        {
            Kit.Text(parent, "Wanted at " + station, 0, y, Palette.Label, z);
            y += 11 * z;
            Box(parent, 0, y - z, w, z, Palette.A(Palette.Chosen, .35f));
            var logs = Sim.World.Find<BountyLog>();
            var log = logs != null && logs.Has(view.Player) ? logs.Get(view.Player) : default;
            foreach (var b in board) y = WantedRow(parent, b, log.Won != null && log.Won.Contains(b.Id), log.Taken != null && log.Taken.Contains(b.Id), y, w);
            return y + 8 * z;
        }

        int WantedRow(Transform parent, Bounty b, bool won, bool mine, int y, int w)
        {
            var open = wanted == b.Id;
            int row = big ? rh : 26, cJob = 8 * z;
            var plate = Kit.Rect("Wanted", parent, 0, y, w, row).gameObject.AddComponent<Image>();
            plate.color = open ? RowOn : mine ? Taken : new Color32(0, 0, 0, 0);
            var id = b.Id;
            plate.gameObject.AddComponent<Button>().onClick.AddListener(() => { wanted = wanted == id ? null : id; offer = -1; Build(); });

            var early = !won && !mine && Rank.LevelOf(Sim.World, view.Player) < b.Level;
            var state = won ? "WON" : mine ? "TAKEN" : early ? "from level " + b.Level : null;
            float ty = (row - 7 * z) / 2f;
            Kit.Text(plate.transform, b.Name, cJob, big && state != null ? 3 * z : ty, won ? Palette.Dim : Palette.White, z);
            if (state != null)
            {
                var c = won ? Palette.Good : mine ? Palette.ChosenText : Palette.Amber;
                int cw = UiFont.WidthUnits(state, z) + 8 * z, cx = big ? cJob : cJob + UiFont.WidthUnits(b.Name, z) + 8 * z, cy = big ? 12 * z : Mathf.RoundToInt(ty - z);
                Box(plate.transform, cx, cy, cw, 9 * z, Palette.A(c, .18f));
                Box(plate.transform, cx, cy, z, 9 * z, c);
                Kit.Text(plate.transform, state, cx + 5 * z, cy + z, c, z);
            }

            // what it pays, from the right edge: Lode, Antimatter, the skill point
            int rx = w - 8 * z;
            void Pay(string text, Color32 colour) { Kit.Text(plate.transform, text, rx, ty, won ? Palette.Dim : colour, z, 1); rx -= UiFont.WidthUnits(text, z) + 10 * z; }
            Pay("Skill point", Palette.White);
            Pay(UiWords.Spaced(b.Antimatter) + UiWords.AM, Palette.AntimatterText);
            Pay(UiWords.Spaced(b.Lode) + UiWords.LD, Palette.Lode);
            Box(parent, 0, y + row - 1, w, 1, Palette.A(Palette.Holo, .1f));
            y += row;
            if (!open) return y;
            openFrom = y - row;

            int bw = 130 * z, bx = big ? cJob : w - bw - 10 * z;
            var words = UiWords.WrapChars("\"" + b.Words + "\"", (big || won ? w - 2 * cJob : bx - 30 * z) / (UiFont.Advance * z));
            var tail = Speech.NameOf(b.Race) + " Wanted board / " + (won ? "paid" : "paid when it is destroyed");
            var keys = !won && !early;
            int eh = 8 * z + (words.Count + 1) * 11 * z + 5 * z;
            if (keys) eh = big ? eh + rh + 6 * z : Mathf.Max(eh, rh + 12 * z);
            var more = Kit.Rect("Open", parent, 0, y, w, eh).gameObject.AddComponent<Image>();
            more.color = RowOn;
            for (var i = 0; i < words.Count; i++) Kit.Text(more.transform, words[i], cJob, 6 * z + i * 11 * z, Palette.White, z);
            Kit.Text(more.transform, tail, cJob, 8 * z + words.Count * 11 * z, Palette.Dim, z);
            var by = big ? eh - rh - 6 * z : (eh - rh) / 2;
            if (keys && mine)
            {
                var drop = big ? bx + bw + 10 * z : bx - 90 * z;
                Kit.Button(more.transform, bx, by, bw, rh, "Open", () => { wanted = null; Show(TabActive, MissionsFeature.BountyKey(id)); }, z);
                Kit.Button(more.transform, drop, by, 84 * z, rh, "Drop", () => { wanted = null; Send(MissionsFeature.DropBountyOf(id)); }, z);
            }
            else if (keys) Kit.Button(more.transform, bx, by, bw, rh, "Take", () => { wanted = null; Send(MissionsFeature.TakeOf(id)); }, z).SetOn(true);
            openTo = y + eh;
            return y + eh;
        }
    }
}

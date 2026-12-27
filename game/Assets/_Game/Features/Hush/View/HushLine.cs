using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Hush.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Hush.View
{
    /// <summary>What the burned-out stars tell the player in words, one line at the top for a few seconds (<see cref="TopLine"/>): which way the star lies that wakes and what helps, that they are out, that one is not dead, that they go home.</summary>
    public sealed class HushLine
    {
        public const string OutText = "They are out: lie still, guns off", ApartText = "It is not dead. It will knit together", HomeText = "They go back into the star", HereText = "This star wakes: leave, or lie still";
        const int Top = 112, Rank = 3;   // its own row: the rim's warning is at 40, weapons locked and hold full at 64, lights and no engine at 88 and 90

        readonly UiRoot root;
        readonly TopLine line;
        string text;
        Color32 colour;
        float until = float.MinValue;

        /// <summary>What it says now, or null (the tests).</summary>
        public string Text => line.Shown ? text : null;

        public HushLine(HudSlots hud, Transform parent)
        {
            root = UiRoot.Create("Hush HUD", 8, parent);
            line = new TopLine(hud, root, "Hush", Top, Rank, TopLine.UnderStatus);
        }

        static readonly string[] Ways = { "east", "north-east", "north", "north-west", "west", "south-west", "south", "south-east" };

        /// <summary>The warning: where the star lies from the ship (north is up, as on the Map), and what to do. Within <paramref name="near"/> cells it is the one beside you.</summary>
        public static string Waking(Vec2 toStar, float near)
        {
            if (toStar.Length <= near) return HereText;
            var turn = Mathf.RoundToInt(Mathf.Atan2(toStar.Y, toStar.X) * Mathf.Rad2Deg / 45f);
            return $"A dead star wakes in the {Ways[((turn % 8) + 8) % 8]}";
        }

        /// <summary>Says it until <paramref name="end"/> (ticks), instead of what it said before.</summary>
        public void Say(string words, Color32 ink, float end) { text = words; colour = ink; until = end; }

        public void Draw(float now)
        {
            if (text != null && now < until) line.Show(text, colour);
            else if (text != null) { text = null; line.Hide(); }
        }

        public void Stop() { text = null; line.Hide(); }

        public void Destroy() { if (root) ModelTint.Remove(root.gameObject); }
    }
}

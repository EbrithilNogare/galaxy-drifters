using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lairs.View
{
    /// <summary>What a lair tells the player in words, one line at the top for a few seconds (<see cref="TopLine"/>): why the shield stands still, on entering a storm; the boss's name and what it paid, on its death. On a phone it stands under the status panel.</summary>
    public sealed class LairLine
    {
        public const string StormText = "Dark storm: no shield recharge";
        const int Top = 64;    // the row of "Weapons locked", which shows only at a station: no lair lies near one
        const int Rank = 4;   // over the Hush's line: a boss's warning is worth more than a star's

        readonly UiRoot root;
        readonly TopLine line;
        string text;
        Color32 colour;
        float until = float.MinValue;

        /// <summary>What it says now, or null (the tests).</summary>
        public string Text => line.Shown ? text : null;

        public LairLine(HudSlots hud, Transform parent)
        {
            root = UiRoot.Create("Lairs HUD", 8, parent);
            line = new TopLine(hud, root, "Lair", Top, Rank, TopLine.UnderStatus);
        }

        /// <summary>A pack came: what to shoot to stop it.</summary>
        public const string SpireText = "A spire called a pack: break the spires";

        /// <summary>The silk of Lissa: what to do while it holds, when it tears, when it is back.</summary>
        public const string SilkText = "Silk takes every hit: hunt the four spinners", TornText = "The silk is torn: shoot her now", SpunText = "New silk: hunt the four spinners again", GelText = "Burn the torn-off gel before it swims back";

        /// <summary>The Listener: what to do while he listens, and what came of it.</summary>
        public const string ListenText = "He listens: engines and guns off", HeardText = "He heard you", LostText = "He lost you: shoot now";

        /// <summary>The Auditor: what flies out of him.</summary>
        public const string ClerkText = "His clerks circle you: shoot them first";

        /// <summary>The Hive: shut, its mouth opens, what came of the bite.</summary>
        public const string ShutText = "Mouth shut, nothing hurts it: keep away", OpensText = "Mouth open: shoot, fly away", BitText = "It bit you: leave the circle", MissedText = "Missed you. Mouth shut: keep away";

        public static string Fallen(string name, long lode, int antimatter, bool point = false) => lode > 0 ? $"{name} down: +{UiWords.Spaced(lode)} Lode" + (antimatter > 0 ? $", +{antimatter} Antimatter" : "") + (point ? ", +1 skill point" : "") : $"{name} down";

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

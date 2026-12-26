using GD.Features.Jump.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Jump.View
{
    /// <summary>The toll of a jump: its words on the panel before the jump, and the line that says what was paid, in the next system once the ship has arrived (<see cref="JumpArrival.Say"/> carries it there).</summary>
    public sealed partial class JumpView
    {
        string tollWord;   // brought by the jump that led here, not said yet
        float tollUntil = -1f;
        int toldJumps;

        /// <summary>The line about the toll that shows now, or null.</summary>
        public string TollLine => tollWord != null && tollUntil >= 0f ? tollWord : null;

        /// <summary>The panel's line for a toll of which the pilot can pay <paramref name="pays"/>; null for none.</summary>
        string TollWords(int toll, int pays) => toll <= 0 ? null : pays < toll ? string.Format(tuning.TollShort, Money(toll), Money(pays)) : string.Format(tuning.Toll, Money(toll));

        /// <summary>What a done jump's toll was, in words; null for none.</summary>
        string PaidWords(in JumpDrive state) => state.Toll <= 0 ? null : state.Paid <= 0 ? tuning.TollNone : string.Format(tuning.TollPaid, Money(state.Paid));

        static string Money(int lode) => UiWords.Spaced(lode) + UiWords.LD;

        /// <summary>Hands the line of a done jump on to the next system (asked every frame, whatever line shows now).</summary>
        void CarryToll(in JumpDrive state)
        {
            if (state.Jumps == toldJumps) return;
            toldJumps = state.Jumps;
            JumpArrival.Say(PaidWords(state));
        }

        /// <summary>Says the one that was brought here once nothing covers the screen. True while it shows.</summary>
        bool TellToll()
        {
            if (tollWord == null || Flight != null || arrivalLook != null) return false;
            if (tollUntil < 0f) tollUntil = Time.unscaledTime + tuning.NoticeSeconds;
            if (Time.unscaledTime >= tollUntil) { tollWord = null; tollUntil = -1f; return false; }
            line.Show(tollWord, Palette.LodeText);
            return true;
        }
    }
}

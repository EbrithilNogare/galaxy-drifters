using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>Where the card's big screen hangs and how it comes down: the card's words and the screen behind them (<see cref="LabBoard"/>) move as one.</summary>
    public sealed partial class LabScreen
    {
        const float DropSeconds = 0.28f;
        LabBoard board;
        float dropped = 1f;   // 0: up in the ceiling, 1: in place
        (string side, bool open) hung;

        int Rim => 5 * z;
        /// <summary>The top of the card: under the frame and a piece of its arms.</summary>
        int CardTop => Rim + 9 * z;

        /// <summary>The big screen is in the room (the tests read it).</summary>
        public bool BoardShown => board != null && board.Shown;

        /// <summary>After the card was built: a screen that was not on this side yet comes down.</summary>
        void HangBoard()
        {
            var now = (right ? "right" : "left", cardPanel != null);
            if (now.Item2 && now != hung && Application.isPlaying) dropped = 0f;
            hung = now;
            PlaceBoard();
        }

        void PlaceBoard()
        {
            if (picture == null) return;
            if (!cardPanel) { board?.Hide(); return; }
            board ??= new LabBoard(picture);
            var u = 1f - (1f - dropped) * (1f - dropped) * (1f - dropped);
            var y = cardRect.y - Mathf.Round((1f - u) * (cardRect.yMax + 2 * Rim));
            cardPanel.anchoredPosition = new Vector2(cardRect.x, -y);
            board.Show(new Rect(cardRect.x / w, y / h, cardRect.width / w, cardRect.height / h), (float)Rim / h);
        }

        void DropBoard(float dt)
        {
            if (dropped >= 1f) return;
            dropped = Mathf.Min(1f, dropped + dt / DropSeconds);
            PlaceBoard();
        }
    }
}

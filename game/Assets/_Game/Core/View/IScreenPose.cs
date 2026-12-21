using System;

namespace GD.Core.View
{
    /// <summary>A menu screen with an animation of its own (the Lab's zoom): the pictures and scenarios set it to a moment, so a snapshot shows the middle of the zoom instead of whatever the real clock gave.
    /// <see cref="Pose"/> freezes the screen at <paramref name="seconds"/> seconds into its animation (negative: let it run); <paramref name="tab"/> names the part of the screen to show (null: leave it).</summary>
    public interface IScreenPose
    {
        void Pose(float seconds, string tab);
    }

    /// <summary>How a tool outside the game's Views (the TestBridge opening a screen for a scenario's snapshot) reaches the HUD without knowing it: the HUD sets <see cref="Open"/> while it exists.</summary>
    public static class ScreenRemote
    {
        /// <summary>Opens the menu screen with this id (empty text closes it), then poses it (<see cref="IScreenPose"/>) at <c>seconds</c> and <c>tab</c>; null while no HUD is in the game.</summary>
        public static Action<string, float, string> Open;
    }
}

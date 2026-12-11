namespace GD.Core.View
{
    /// <summary>The inside of a menu screen that follows the Sim (Trade's list, Fit's ship): the HUD calls <see cref="Refresh"/> every frame the screen is open, and the screen rebuilds itself only when what it shows changed.</summary>
    public interface IScreenRefresh
    {
        void Refresh();
    }
}

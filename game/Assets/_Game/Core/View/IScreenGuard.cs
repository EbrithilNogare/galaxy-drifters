namespace GD.Core.View
{
    /// <summary>A part of a screen that holds something a stray press must not throw away (a half-typed form): while <see cref="Holds"/>, a press outside the panel does not close the screen (its Close key,
    /// Escape and a menu key still do).</summary>
    public interface IScreenGuard
    {
        bool Holds { get; }
    }
}

using System;
using System.Collections.Generic;

namespace GD.Core.View
{
    /// <summary>Where the Debug menu can put the ship: the game fills it in (App/View/DebugTrip.cs), the menu only shows the names and calls <see cref="Go"/>. Empty while no game runs.</summary>
    public static class DebugPlaces
    {
        public static IReadOnlyList<(string Id, string Name)> All = Array.Empty<(string, string)>();
        public static Action<string> Go;
    }
}

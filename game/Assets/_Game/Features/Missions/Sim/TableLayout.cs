using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Missions.Sim
{
    /// <summary>Where the things stand on the table's disc (the user, 2027-01-01): evenly round one circle, three of them 120 degrees apart, the first one nearest the viewer and the others after it clockwise.</summary>
    public static class TableLayout
    {
        public static void Place(List<TableThing> things, float ring)
        {
            for (var i = 0; i < things.Count; i++)
            {
                var angle = -Math.PI / 2 - 2 * Math.PI * i / things.Count;
                things[i].Disc = new Vec2((float)Math.Cos(angle) * ring, (float)Math.Sin(angle) * ring);
            }
        }
    }
}

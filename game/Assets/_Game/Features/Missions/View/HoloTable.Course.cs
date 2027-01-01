using System.Collections.Generic;
using GD.Features.Missions.Sim;
using UnityEngine;

namespace GD.Features.Missions.View
{
    /// <summary>The course over the disc: a dashed arc from the player to the step to do now (amber), and on from step to step, clockwise, to where the order ends (dim cyan).</summary>
    sealed partial class HoloTable
    {
        const int Steps = 32;

        readonly List<GameObject> ribbons = new List<GameObject>();

        /// <summary>Whether dashes run, so the picture has to be drawn again and again.</summary>
        public bool Running => ribbons.Count > 0;

        /// <summary>How many dashed legs the course has (the tests read it).</summary>
        public int Legs { get; private set; }

        void Course(TableScene s)
        {
            Legs = 0;
            if (s.Chosen == null) return;
            var steps = s.Player >= 0 ? s.Player : s.Things.Count;   // the player stands last
            if (s.Player > 0) Leg(s, s.Player, 0, Amber, 1f, .06f);
            for (var i = 1; i < steps; i++) Leg(s, i - 1, i, Cyan, .85f, .045f);
        }

        /// <summary>One leg: an arc well over the disc from the ring of one thing to the ring of the other, solid colour over a soft glow, with an arrow head at its end.</summary>
        void Leg(TableScene s, int from, int to, Color32 colour, float alpha, float width)
        {
            Vector3 a = On(s.Things[from].Disc, .05f), b = On(s.Things[to].Disc, .05f);
            var all = b - a;
            var length = all.magnitude;
            var cut0 = marks[from].Ringed * .6f; var cut1 = marks[to].Ringed * .7f;
            if (length <= cut0 + cut1 + .05f * radius) return;   // the two stand together: nothing to walk
            var high = Mathf.Clamp(.22f * length, .1f * radius, .24f * radius);   // low: a high arc seen from the front folds onto itself
            var path = new List<Vector3>(Steps + 1);
            for (var k = 0; k <= Steps; k++)
            {
                var t = Mathf.Lerp(cut0 / length, 1f - cut1 / length, k / (float)Steps);
                path.Add(a + all * t + Vector3.up * (high * Mathf.Sin(Mathf.PI * t)) - a);
            }
            var dash = radius * .085f;
            var glow = Keep(HoloShapes.Ribbon(path, width * 2.6f * radius), made);
            ribbons.Add(Shape("Course glow", sceneRoot, glow, Ink(colour, alpha * .22f, true, made, 1f / dash, 1.2f), a, Quaternion.identity, Vector3.one, made, 5));
            var mesh = Keep(HoloShapes.Ribbon(path, width * radius), made);
            ribbons.Add(Shape("Course", sceneRoot, mesh, Ink(colour, alpha, false, made, 1f / dash, 1.2f), a, Quaternion.identity, Vector3.one, made, 6));
            var way = path[Steps] - path[Steps - 1];
            ribbons.Add(Shape("Course head", sceneRoot, Keep(HoloShapes.Chevron(), made), Ink(colour, alpha, false, made), a + path[Steps], Quaternion.LookRotation(way.normalized, Vector3.up), Vector3.one * (width * 2.6f * radius), made, 7));
            Legs++;
        }
    }
}

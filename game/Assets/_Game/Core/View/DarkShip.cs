using UnityEngine;

namespace GD.Core.View
{
    /// <summary>A ship with its lights off (Core's <see cref="Sim.LightsOut"/>): its lamps are out and its hull is a dark shape, still plain to see for who flies it. Its materials stay as they are: every part only gets its own colours for as long as it is dark.</summary>
    public sealed class DarkShip
    {
        /// <summary>The share of its colour a hull keeps, and of its glow.</summary>
        const float Hull = .34f, Glow = .03f;
        static readonly int Base = Shader.PropertyToID("baseColorFactor"), Emissive = Shader.PropertyToID("emissiveFactor");

        /// <summary>The ship that is dark, or null.</summary>
        public Transform Ship { get; private set; }

        /// <summary>That ship is dark from now on, and no other (null: none).</summary>
        public void Take(Transform ship)
        {
            if (Ship == ship) return;
            if (Ship) Set(Ship, false);
            Ship = ship;
            if (Ship) Set(Ship, true);
        }

        static void Set(Transform ship, bool dark)
        {
            foreach (var r in ship.GetComponentsInChildren<MeshRenderer>(true))
            {
                var all = r.sharedMaterials;
                for (int i = 0; i < all.Length; i++)
                {
                    var m = all[i];
                    if (!m || !m.HasProperty(Base)) continue;
                    if (!dark) { r.SetPropertyBlock(null, i); continue; }
                    var block = new MaterialPropertyBlock();
                    var c = m.GetColor(Base);
                    block.SetColor(Base, new Color(c.r * Hull, c.g * Hull, c.b * Hull, c.a));
                    if (m.HasProperty(Emissive)) block.SetColor(Emissive, m.GetColor(Emissive) * Glow);
                    r.SetPropertyBlock(block, i);
                }
            }
        }
    }
}

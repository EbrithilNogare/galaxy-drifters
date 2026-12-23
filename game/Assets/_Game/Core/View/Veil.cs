using System.Collections.Generic;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Draws a ship nobody sees (Core's <see cref="Sim.Cloaked"/>) as its outline: every part of its model wears the cloak's material (Resources/Cloak.shader) until it is taken off, then its own again.
    /// One veil is one look on one ship; the ship's engine fire is off while it is worn.</summary>
    public sealed class Veil
    {
        /// <summary>Seconds the light of going into hiding takes to fade.</summary>
        const float FlashSeconds = .45f;

        readonly Material material;
        readonly List<(Renderer r, Material[] own)> worn = new List<(Renderer, Material[])>();
        Exhaust fire;
        float since;

        /// <summary>The ship that wears it, or null.</summary>
        public Transform Ship { get; private set; }

        public Veil(Color? colour = null)
        {
            var shader = Resources.Load<Shader>("Cloak");
            if (!shader) { Debug.LogError("Veil: Resources/Cloak.shader is missing"); return; }
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            if (colour.HasValue) material.SetColor("_Color", colour.Value);
        }

        /// <summary>One frame: that ship wears it (null: nobody), <paramref name="strength"/> of it seen. Returns the ship it was taken off in this frame (its paint may have changed meanwhile), or null.</summary>
        public Transform Wear(Transform ship, float dt, float strength = 1f)
        {
            Transform left = null;
            if (Ship != ship || (worn.Count > 0 && !worn[0].r))
            {
                foreach (var (r, own) in worn) if (r) r.sharedMaterials = own;
                worn.Clear();
                if (fire) fire.Off = false;
                fire = null;
                if (Ship) left = Ship;
                Ship = ship; since = 0f;
                if (ship && material) PutOn(ship);
            }
            if (!Ship || !material) return left;
            since += dt;
            material.SetFloat("_Clock", since);
            material.SetFloat("_Flash", Mathf.Clamp01(1f - since / FlashSeconds));
            material.SetFloat("_Strength", strength);
            return left;
        }

        void PutOn(Transform ship)
        {
            foreach (var r in ship.GetComponentsInChildren<MeshRenderer>(true))
            {
                var own = r.sharedMaterials;
                worn.Add((r, own));
                var all = new Material[own.Length];
                for (int i = 0; i < all.Length; i++) all[i] = material;
                r.sharedMaterials = all;
            }
            if (ship.TryGetComponent(out fire)) fire.Off = true;
        }

        public void Destroy()
        {
            Wear(null, 0f);
            ModelTint.Remove(material);
        }
    }
}

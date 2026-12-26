using UnityEngine;

namespace GD.Features.Sol.View
{
    /// <summary>Tells the sky's shaders (Core.View Resources/Lens.hlsl) where the black hole stands, so the stars and the nebula bend round it; takes it back when the hole goes.</summary>
    [ExecuteAlways]
    public sealed class HoleLens : MonoBehaviour
    {
        static readonly int Lens = Shader.PropertyToID("_GDLens");

        /// <summary>The radius of the ring in the world, at the place the hole is drawn.</summary>
        public float Radius;

        /// <summary>Once the hole is at its place for this frame, seen from <paramref name="eye"/>.</summary>
        public void Aim(Vector3 eye)
        {
            var way = transform.position - eye;
            var far = way.magnitude;
            if (far < 1e-3f) return;
            var dir = way / far;
            Shader.SetGlobalVector(Lens, new Vector4(dir.x, dir.y, dir.z, Radius / far));
        }

        void OnDisable() => Shader.SetGlobalVector(Lens, Vector4.zero);
    }
}

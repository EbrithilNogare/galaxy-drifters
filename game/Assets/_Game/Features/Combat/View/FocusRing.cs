using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Combat.View
{
    /// <summary>The ring of dots round the focused ship (docs/design/07-ui-controls.md → Fighting): grey while it is neutral, orange when it is angry, red while you fire at it.
    /// One mesh of small squares lying on the plane, rebuilt when the ring's size changes; light added to what is behind (shader Beam).</summary>
    public sealed class FocusRing
    {
        const int Dots = 28;
        /// <summary>A dot's side (cells) and how high above the plane the ring lies.</summary>
        const float Dot = 0.45f, Lift = 0.15f;
        public static readonly Color Neutral = new Color(0.50f, 0.56f, 0.68f), Angry = new Color(1f, 0.55f, 0.12f), Firing = new Color(1f, 0.16f, 0.14f);

        readonly GameObject go;
        readonly MeshFilter filter;
        readonly Material material;
        float radius = -1f;

        public bool Shown => go.activeSelf;

        public FocusRing(Transform parent)
        {
            go = new GameObject("Focus ring");
            go.transform.SetParent(parent, false);
            filter = go.AddComponent<MeshFilter>();
            var r = go.AddComponent<MeshRenderer>();
            material = new Material(Resources.Load<Shader>("Beam")) { name = "Focus ring" };
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.SetActive(false);
        }

        public void Hide() => go.SetActive(false);

        /// <summary>Shows the ring round <paramref name="at"/> with the ring's radius in cells, turning slowly with <paramref name="now"/> (the Sim's ticks).</summary>
        public void Show(Vector3 at, float ringRadius, Color color, float now)
        {
            go.SetActive(true);
            if (!Mathf.Approximately(ringRadius, radius))
            {
                radius = ringRadius;
                ModelTint.Remove(filter.sharedMesh);
                filter.sharedMesh = Build(ringRadius);
            }
            material.color = color;
            go.transform.SetPositionAndRotation(at + Vector3.up * Lift, Quaternion.Euler(0f, now * 0.35f, 0f));
        }

        static Mesh Build(float radius)
        {
            var v = new Vector3[Dots * 4];
            var t = new int[Dots * 6];
            for (int i = 0; i < Dots; i++)
            {
                var a = i * Mathf.PI * 2f / Dots;
                var c = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
                var u = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (Dot / 2f);
                var w = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * (Dot / 2f);
                v[i * 4] = c - u - w; v[i * 4 + 1] = c + u - w; v[i * 4 + 2] = c + u + w; v[i * 4 + 3] = c - u + w;
                int b = i * 4, k = i * 6;
                t[k] = b; t[k + 1] = b + 2; t[k + 2] = b + 1; t[k + 3] = b; t[k + 4] = b + 3; t[k + 5] = b + 2;
            }
            var mesh = new Mesh { name = "Focus ring" };
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

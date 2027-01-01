using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Combat.View
{
    /// <summary>The damage one sees on a ship that still flies (docs/design/04-combat-death.md → What you see): under half of its hull soot and glowing cracks, under a quarter most of it is burnt. Objects of its own that lie on
    /// the ship's meshes (<see cref="ModelParts.Hull"/>) and follow them each frame: nothing is added to the model, so its copies, wrecks and cloak know nothing of it. A whole ship costs nothing.</summary>
    public sealed class Scorch
    {
        /// <summary>The shares of the hull at which a step begins, and how burnt the ship is then.</summary>
        public const float Half = 0.5f, Quarter = 0.25f, Some = 0.57f, Most = 0.72f;
        /// <summary>How fast the burn grows and heals, of the whole a second.</summary>
        const float Speed = 0.8f;
        static readonly int RestId = Shader.PropertyToID("_Rest"), BurnId = Shader.PropertyToID("_Burn"), SeedId = Shader.PropertyToID("_Seed");
        static Material material;

        readonly List<(MeshRenderer on, MeshRenderer soot)> parts = new List<(MeshRenderer, MeshRenderer)>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly GameObject root;
        bool drawn;
        float burn, last = -1f;

        /// <summary>How burnt it is drawn now: 0 not at all.</summary>
        public float Burn => burn;

        public Scorch(Transform model, Transform parent, int seed)
        {
            if (!material) material = new Material(Resources.Load<Shader>("Scorch")) { hideFlags = HideFlags.DontSave };
            root = new GameObject("Scorch");
            root.transform.SetParent(parent, false);
            var box = ModelParts.BoundsOf(model.gameObject);
            var toShip = Matrix4x4.Scale(Vector3.one / Mathf.Max(0.01f, Mathf.Max(box.size.x, box.size.z))) * Matrix4x4.Rotate(Quaternion.Inverse(model.rotation)) * Matrix4x4.Translate(-box.center);
            foreach (var f in ModelParts.Hull(model.gameObject))
            {
                var go = new GameObject(f.name) { layer = f.gameObject.layer };
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
                var soot = go.AddComponent<MeshRenderer>();
                var all = new Material[f.sharedMesh.subMeshCount];
                System.Array.Fill(all, material);
                soot.sharedMaterials = all;
                soot.shadowCastingMode = ShadowCastingMode.Off; soot.receiveShadows = false;
                block.Clear();
                block.SetMatrix(RestId, toShip * f.transform.localToWorldMatrix);
                block.SetFloat(SeedId, seed % 97 * 1.7f);
                soot.SetPropertyBlock(block);
                parts.Add((f.GetComponent<MeshRenderer>(), soot));
            }
        }

        /// <summary>How burnt a ship with that share of its hull looks.</summary>
        public static float Of(float share) => share >= Half ? 0f : share >= Quarter ? Some : Most;

        /// <summary>One frame: <paramref name="share"/> of the hull is left, at <paramref name="seconds"/>.</summary>
        public void Draw(float share, float seconds)
        {
            var want = Of(share);
            burn = last < 0f || seconds < last ? want : Mathf.MoveTowards(burn, want, (seconds - last) * Speed);
            last = seconds;
            if (burn <= 0.01f) return;
            drawn = true;
            foreach (var (on, soot) in parts)
            {
                var seen = on && on.enabled && on.gameObject.activeInHierarchy;
                soot.enabled = seen;
                if (!seen) continue;
                var at = on.transform;
                soot.transform.SetPositionAndRotation(at.position, at.rotation);
                soot.transform.localScale = at.lossyScale;
                soot.GetPropertyBlock(block);
                block.SetFloat(BurnId, burn);
                soot.SetPropertyBlock(block);
            }
        }

        /// <summary>The frame is over: what was not drawn in it is not seen.</summary>
        public void EndFrame()
        {
            if (root.activeSelf != drawn) root.SetActive(drawn);
            drawn = false;
        }

        public void Destroy() => ModelTint.Remove(root);
    }
}

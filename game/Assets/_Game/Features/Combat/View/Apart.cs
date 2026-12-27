using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Combat.View
{
    /// <summary>A ship that cannot be killed, in pieces (Core's <see cref="GD.Core.Sim.Npc.Apart"/>, the Hush; docs/design/04-combat-death.md → The Hush): the growth lets go, the pieces drift apart on dark threads and hang there, turning; near the end the threads pull them together, their light comes back, and
    /// the ship is whole. The pieces are the ship's own model cut beforehand (<see cref="ApartModels"/>), one draw; where they are follows from the time that is left alone (GD/Apart), so nothing is made while it plays.</summary>
    public sealed class Apart
    {
        /// <summary>Seconds in which most of the way apart is done, and the seconds at the end in which they come together.</summary>
        const float LetGo = 1.1f, Knit = 7f;
        static readonly int OpenId = Shader.PropertyToID("_Open"), SeedId = Shader.PropertyToID("_Seed"), AliveId = Shader.PropertyToID("_Alive"), DriftId = Shader.PropertyToID("_Drift");

        sealed class Worn { public Transform Ship; public GameObject Pieces; public MeshRenderer Look; public readonly List<Renderer> Own = new List<Renderer>(); public bool Seen; public float Open; }

        readonly Dictionary<int, Worn> ships = new Dictionary<int, Worn>();
        readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        readonly List<int> whole = new List<int>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        ApartModels models;

        /// <summary>How many ships are drawn in pieces now, and how far apart one is, 0 to about 1 (the tests).</summary>
        public int Count => ships.Count;
        public float OpenOf(int id) => ships.TryGetValue(id, out var w) ? w.Open : 0f;

        /// <summary>How far apart the pieces are <paramref name="age"/> seconds after it fell apart, <paramref name="left"/> seconds before it is whole.</summary>
        public static float Open(float age, float left)
        {
            var together = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(left / Knit));
            return (1f - Mathf.Exp(-Mathf.Max(0f, age) / LetGo)) * (.82f + .18f * Mathf.Clamp01(age / 25f)) * together;
        }

        /// <summary>One frame of a ship in pieces.</summary>
        /// <returns>True when it fell apart in this frame.</returns>
        public bool Draw(int id, Transform ship, float age, float left, float clock)
        {
            var fresh = false;
            if (!ships.TryGetValue(id, out var w) || w.Ship != ship)
            {
                if (w != null) TakeOff(w);
                ships[id] = w = PutOn(ship);
                fresh = true;
            }
            w.Seen = true;
            w.Open = Open(age, left);
            if (!w.Look) return fresh;
            var alive = Mathf.Max(Mathf.Lerp(.12f, 1f, Mathf.Clamp01(1f - left / (Knit * 1.4f))), 1f - Mathf.Clamp01(age / 1.5f));   // its glow goes nearly out, and comes back before the pieces move
            block.SetFloat(OpenId, w.Open); block.SetFloat(SeedId, id * 1.37f % 6.28f); block.SetFloat(AliveId, alive); block.SetFloat(DriftId, clock);
            w.Look.SetPropertyBlock(block);
            return fresh;
        }

        /// <summary>Who was not drawn in pieces this frame is whole again (or gone).</summary>
        public void EndFrame()
        {
            foreach (var p in ships) { if (!p.Value.Seen) whole.Add(p.Key); p.Value.Seen = false; }
            foreach (var id in whole) { TakeOff(ships[id]); ships.Remove(id); }
            whole.Clear();
        }

        Worn PutOn(Transform ship)
        {
            var w = new Worn { Ship = ship };
            if (!models) models = Resources.Load<ApartModels>(ApartModels.Resource);
            if (!models || !models.Find(ship.name, out var cut) || !cut.mesh) { Debug.LogError($"Apart: {ship.name} is not cut: run ApartSetup (Features/Combat/Editor)"); return w; }
            foreach (var r in ship.GetComponentsInChildren<Renderer>()) if (r.enabled) { w.Own.Add(r); r.enabled = false; }
            w.Pieces = new GameObject("Pieces");
            w.Pieces.layer = ship.gameObject.layer;
            w.Pieces.transform.SetParent(ship, false);
            w.Pieces.transform.localPosition = cut.middle;
            w.Pieces.transform.localScale = Vector3.one * cut.size;
            w.Pieces.AddComponent<MeshFilter>().sharedMesh = cut.mesh;
            w.Look = w.Pieces.AddComponent<MeshRenderer>();
            w.Look.sharedMaterial = LookOf(cut);
            w.Look.shadowCastingMode = ShadowCastingMode.Off; w.Look.receiveShadows = false;
            return w;
        }

        /// <summary>One material for each model, kept for the next that falls apart.</summary>
        Material LookOf(in ApartModels.Entry cut)
        {
            if (made.TryGetValue(cut.id, out var done) && done) return done;
            var shader = Resources.Load<Shader>("Apart");
            if (!shader) Debug.LogError("Apart: Resources/Apart.shader is missing");
            done = new Material(shader ? shader : Shader.Find("Hidden/InternalErrorShader")) { name = "Apart " + cut.id, hideFlags = HideFlags.HideAndDontSave };
            done.SetVectorArray("_Hearts", Full(cut.hearts, ApartModels.MostPieces)); done.SetVectorArray("_Paints", Full(cut.paints, ApartModels.MostPaints)); done.SetVectorArray("_Glows", Full(cut.glows, ApartModels.MostPaints));
            done.SetFloat("_Pieces", cut.hearts.Length);
            return made[cut.id] = done;
        }

        /// <summary>An array as long as the shader's: its length is fixed by the first that is set.</summary>
        static Vector4[] Full(Vector4[] some, int length)
        {
            var all = new Vector4[length];
            System.Array.Copy(some, all, some.Length);
            return all;
        }

        static void TakeOff(Worn w)
        {
            foreach (var r in w.Own) if (r) r.enabled = true;
            if (w.Pieces) ModelTint.Remove(w.Pieces);
        }

        public void Destroy()
        {
            foreach (var w in ships.Values) TakeOff(w);
            ships.Clear();
            foreach (var m in made.Values) ModelTint.Remove(m);
            made.Clear();
        }
    }
}

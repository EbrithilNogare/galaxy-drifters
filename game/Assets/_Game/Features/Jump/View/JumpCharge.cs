using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Jump.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Jump.View
{
    /// <summary>The countdown of a jump in the world (docs/design/05-energy-flight.md → Jumps between systems; Resources/JumpCharge.shader): the drive lays a launch rail of light under the ship, toward the neighbour. Ten pairs of clamps close one after the
    /// other, stern first, lines of light run past ever faster and the stern glows; in the last three seconds a pulse runs down the rail. <see cref="Break"/> snaps every clamp in two, red; <see cref="Leave"/> leaves the rail standing while the ship races
    /// down it (<see cref="JumpFlight"/>). One mesh, made once. It has no Update: JumpView says how far the charge is and where the ship is drawn.</summary>
    public sealed class JumpCharge
    {
        public enum Phase { Off, Charging, Broken, Leaving }

        /// <summary>As many pairs as the panel's strip has lights: they fill together.</summary>
        public const int Pairs = JumpPanel.Segments;
        public const float BreakSeconds = 1.1f, LeaveSeconds = 1.4f;
        /// <summary>The last seconds of the countdown, which beat harder.</summary>
        public const int Last = 3;
        const int Lines = 44;
        /// <summary>A beat dies away in this many seconds.</summary>
        const float BeatSeconds = .45f;
        const float Nowhere = -1000f;

        static readonly int CentreId = Shader.PropertyToID("_Centre"), DirId = Shader.PropertyToID("_Dir"), RailId = Shader.PropertyToID("_Rail"), StateId = Shader.PropertyToID("_State"), FlowId = Shader.PropertyToID("_Flow");

        readonly GameObject go;
        readonly Material material;
        readonly Mesh mesh;
        readonly MeshRenderer drawn;
        Vector3 centre, dir = Vector3.right, nose = Vector3.right;
        float length = 7f, grown, beat, wave, flow, age, front;

        public Phase Now { get; private set; }
        public bool Shown => drawn && drawn.enabled;
        /// <summary>How many pairs have begun to close, 0 to <see cref="Pairs"/>.</summary>
        public float Grown => grown;
        public Vector3 Centre => centre;
        public Vector3 Way => dir;

        public JumpCharge(Transform parent)
        {
            go = new GameObject("Jump charge");
            go.transform.SetParent(parent, false);
            material = new Material(Resources.Load<Shader>("JumpCharge")) { name = "Jump charge" };
            go.AddComponent<MeshFilter>().sharedMesh = mesh = Build();
            drawn = go.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = material;
            drawn.shadowCastingMode = ShadowCastingMode.Off; drawn.receiveShadows = false;
            drawn.lightProbeUsage = LightProbeUsage.Off; drawn.reflectionProbeUsage = ReflectionProbeUsage.Off;
            drawn.enabled = false;
        }

        /// <summary>How hard the countdown beats, 0 to 1: at once when a new number shows (<paramref name="number"/>, for <paramref name="since"/> seconds now), then dying away; ever harder in the last three.</summary>
        public static float Beat(int number, float since)
        {
            var left = 1f - Mathf.Clamp01(since / BeatSeconds);
            return left * left * (number > Last ? .4f : 1f - .15f * (number - 1));
        }

        /// <summary>A charge begins, for a ship this long.</summary>
        public void Begin(float shipLength) { length = shipLength; age = 0f; flow = 0f; front = Nowhere; Now = Phase.Charging; drawn.enabled = true; }

        /// <summary>It is <paramref name="share"/> (0 to 1) done, and the panel has shown <paramref name="number"/> for <paramref name="since"/> seconds.</summary>
        public void Grow(float share, int number, float since)
        {
            grown = Mathf.Clamp01(share) * Pairs;
            beat = Beat(number, since);
            wave = number <= Last ? since * 1.5f * Pairs : Nowhere;
        }

        /// <summary>The charge was cancelled: the rail snaps where it is.</summary>
        public void Break() => End(Phase.Broken);

        /// <summary>The jump is done: the rail stays where it is and the ship leaves along it.</summary>
        public void Leave() { grown = Pairs + 1f; End(Phase.Leaving); }

        void End(Phase how) { if (Now != Phase.Charging) return; Now = how; age = 0f; beat = 0f; wave = Nowhere; }

        public void Hide() { Now = Phase.Off; drawn.enabled = false; }

        /// <summary>One frame of time.</summary>
        public void Pass(float dt)
        {
            if (Now == Phase.Off) return;
            var share = Mathf.Clamp01(grown / Pairs);
            flow = Mathf.Repeat(flow + dt * (.08f + 1.7f * share * share * share), 1f);
            age += dt;
            if (Now == Phase.Broken && age >= BreakSeconds || Now == Phase.Leaving && age >= LeaveSeconds) Hide();
        }

        /// <summary>Where the ship is drawn in this frame, where its nose points and the way the jump leads. A rail that broke or was left stays where it was.</summary>
        public void Draw(Vector3 ship, Vector3 shipNose, Vector3 way)
        {
            if (Now == Phase.Off) return;
            if (Now == Phase.Charging) { centre = ship; nose = shipNose; dir = way; }
            else if (Now == Phase.Leaving) { front = Vector3.Dot(ship - centre, dir); nose = shipNose; }
            float share = Mathf.Clamp01(grown / Pairs), broken = Now == Phase.Broken ? age : -1f, fade = Now == Phase.Leaving ? 1f - JumpPath.Smooth((age - .4f) / (LeaveSeconds - .4f)) : 1f;
            var lines = share * share * (Now == Phase.Charging ? 1f : 1f - Mathf.Clamp01(age / (Now == Phase.Broken ? .15f : .5f)));   // the flight's own stars are there after half a second
            material.SetVector(CentreId, new Vector4(centre.x, centre.y, centre.z, length / 2f));
            material.SetVector(DirId, new Vector4(dir.x, dir.z, nose.x, nose.z));
            material.SetVector(RailId, new Vector4(-length / 2f, 1.3f + .1f * length, .42f * length + .8f, fade));
            material.SetVector(StateId, new Vector4(grown, broken, wave, beat));
            material.SetVector(FlowId, new Vector4(flow, .4f + 7f * share * share * share, lines, front));
        }

        public void Destroy() { Scrap.Kill(go); Scrap.Kill(material); Scrap.Kill(mesh); }

        static Mesh Build()
        {
            var rnd = new System.Random(5);
            float R() => (float)rnd.NextDouble();
            var at = new List<Vector3>(); var a = new List<Vector4>(); var tris = new List<int>();
            void Quad(int kind, Vector4 place)
            {
                var o = at.Count;
                for (var k = 0; k < 4; k++) { at.Add(new Vector3(k / 2, k % 2 - .5f, kind)); a.Add(place); }
                tris.Add(o); tris.Add(o + 2); tris.Add(o + 1); tris.Add(o + 1); tris.Add(o + 2); tris.Add(o + 3);
            }
            for (var i = 0; i < Pairs; i++)
                for (var half = 0; half < 4; half++) Quad(0, new Vector4(i, half / 2 * 2 - 1, half % 2 * 2 - 1, R()));   // which pair, which side of the ship, which half of the clamp
            for (var i = 0; i < Lines; i++) Quad(1, new Vector4(R() * 2f - 1f, R(), R(), R()));
            Quad(2, Vector4.zero);
            var mesh = new Mesh { name = "Jump charge" };
            mesh.SetVertices(at); mesh.SetUVs(0, a); mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);   // placed by the shader: never culled
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}

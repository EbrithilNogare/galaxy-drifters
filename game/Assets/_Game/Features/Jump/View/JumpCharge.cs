using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Jump.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Jump.View
{
    /// <summary>The countdown of a jump in the world (docs/design/05-energy-flight.md → Jumps between systems; Resources/JumpCharge.shader): lines of light run past the ship toward the neighbour, ever faster, and the drive glows
    /// at the stern, beating with every second. <see cref="Cancel"/> lets them fade out; <see cref="Leave"/> keeps them where they are while the ship races off (<see cref="JumpFlight"/>). One mesh, made once. It has no
    /// Update: JumpView says how far the charge is and where the ship is drawn.</summary>
    public sealed class JumpCharge
    {
        public enum Phase { Off, Charging, Cancelled, Leaving }

        public const float CancelSeconds = .6f, LeaveSeconds = 1.4f;
        /// <summary>The last seconds of the countdown, which beat harder.</summary>
        public const int Last = 3;
        const int Lines = 44;
        /// <summary>A beat dies away in this many seconds.</summary>
        const float BeatSeconds = .45f;

        static readonly int CentreId = Shader.PropertyToID("_Centre"), DirId = Shader.PropertyToID("_Dir"), BoxId = Shader.PropertyToID("_Box"), StateId = Shader.PropertyToID("_State"), FlowId = Shader.PropertyToID("_Flow");

        readonly GameObject go;
        readonly Material material;
        readonly Mesh mesh;
        readonly MeshRenderer drawn;
        Vector3 centre, dir = Vector3.right, nose = Vector3.right;
        float length = 7f, grown, beat, flow, age;

        public Phase Now { get; private set; }
        public bool Shown => drawn && drawn.enabled;
        /// <summary>How far the charge has grown, 0 to 1.</summary>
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
        public void Begin(float shipLength) { length = shipLength; age = 0f; flow = 0f; Now = Phase.Charging; drawn.enabled = true; }

        /// <summary>It is <paramref name="share"/> (0 to 1) done, and the panel has shown <paramref name="number"/> for <paramref name="since"/> seconds.</summary>
        public void Grow(float share, int number, float since)
        {
            grown = Mathf.Clamp01(share);
            beat = Beat(number, since);
        }

        /// <summary>The charge was cancelled: what is there fades out where it is.</summary>
        public void Cancel() => End(Phase.Cancelled);

        /// <summary>The jump is done: it stays where it is and the ship leaves it behind.</summary>
        public void Leave() { grown = 1.1f; End(Phase.Leaving); }

        void End(Phase how) { if (Now != Phase.Charging) return; Now = how; age = 0f; beat = 0f; }

        public void Hide() { Now = Phase.Off; drawn.enabled = false; }

        /// <summary>One frame of time.</summary>
        public void Pass(float dt)
        {
            if (Now == Phase.Off) return;
            var share = Mathf.Clamp01(grown);
            flow = Mathf.Repeat(flow + dt * (.08f + 1.7f * share * share * share), 1f);
            age += dt;
            if (Now == Phase.Cancelled && age >= CancelSeconds || Now == Phase.Leaving && age >= LeaveSeconds) Hide();
        }

        /// <summary>Where the ship is drawn in this frame, where its nose points and the way the jump leads. What was cancelled or left stays where it was.</summary>
        public void Draw(Vector3 ship, Vector3 shipNose, Vector3 way)
        {
            if (Now == Phase.Off) return;
            if (Now == Phase.Charging) { centre = ship; nose = shipNose; dir = way; }
            else if (Now == Phase.Leaving) nose = shipNose;
            float share = Mathf.Clamp01(grown), cancelled = Now == Phase.Cancelled ? age : -1f, fade = Now == Phase.Leaving ? 1f - JumpPath.Smooth((age - .4f) / (LeaveSeconds - .4f)) : 1f;
            var lines = share * share * (Now == Phase.Charging ? 1f : 1f - Mathf.Clamp01(age / .5f));   // the flight's own stars are there after half a second
            float step = 1.3f + .1f * length, half = .42f * length + .8f;   // the lines fill a box along the way, a little longer than ten steps of the ship
            material.SetVector(CentreId, new Vector4(centre.x, centre.y, centre.z, length / 2f));
            material.SetVector(DirId, new Vector4(dir.x, dir.z, nose.x, nose.z));
            material.SetVector(BoxId, new Vector4(-length / 2f + 5f * step, 10f * step + 4f * half, half, fade));
            material.SetVector(StateId, new Vector4(grown, cancelled, beat, 0f));
            material.SetVector(FlowId, new Vector4(flow, .4f + 7f * share * share * share, lines, 0f));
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
            for (var i = 0; i < Lines; i++) Quad(0, new Vector4(R() * 2f - 1f, R(), R(), R()));
            Quad(1, Vector4.zero);
            var mesh = new Mesh { name = "Jump charge" };
            mesh.SetVertices(at); mesh.SetUVs(0, a); mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);   // placed by the shader: never culled
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}

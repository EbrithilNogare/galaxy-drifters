using System;
using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Garage.View
{
    /// <summary>The repair robots of the Dry dock (decisions: "Repairing a lost ship is a 5 s animation (robots at work in the Garage) that never blocks the player"): robot_arm.glb at the anchors robot_arm_&lt;n&gt; (art/specs/robot_arm.md: base, upper,
    /// fore and tool, each origin at its joint, chained here so each turns the parts after it), each turned to face the dock, and robot_drone.glb at robot_drone_&lt;n&gt;. At rest they stand as built; at work the arms sway and weld
    /// (a flickering orange lamp and sparks at each nozzle tip, anchor weld) and the drones leave their places to circle over the hull, coming back before the end. <see cref="Pose"/> moves them to a moment and allocates nothing.</summary>
    sealed class GarageRobots : IDisposable
    {
        public const string ArmModel = "robot_arm", DroneModel = "robot_drone";
        const int SparksPerTip = 5;

        sealed class Arm
        {
            public Transform Root, Base, Upper, Fore, Tool, Weld;
            public Quaternion B0, U0, F0, T0;
            public Vector3 BAxis, UAxis, FAxis, TAxis;
            public float Phase;
        }

        sealed class Drone
        {
            public Transform Root, Weld;
            public Vector3 Rest;
            public Quaternion Turn;
        }

        readonly List<Arm> arms = new List<Arm>();
        readonly List<Drone> drones = new List<Drone>();
        readonly List<Light> welds = new List<Light>();
        readonly List<Transform> sparks = new List<Transform>();
        readonly List<Transform> tips = new List<Transform>();
        readonly List<GameObject> made = new List<GameObject>();
        readonly float cell;
        Mesh sparkMesh;
        Vector3 hullTop, hullCentre;
        Bounds hull;
        float hullRadius;

        public bool Working { get; private set; }

        GarageRobots(float cell) { this.cell = cell; }

        /// <summary>The robots at the room's anchors (none of a kind the model list lacks), turned toward <paramref name="centre"/>, on <paramref name="layer"/>.</summary>
        public static GarageRobots Make(ModelSet set, Transform room, Func<string, Transform> node, Vector3 centre, int layer)
        {
            var robots = new GarageRobots(room.lossyScale.x);
            var arm = set.Find(ArmModel);
            var drone = set.Find(DroneModel);
            Material glow = null;
            for (var i = 0; arm && node("robot_arm_" + i) is { } at; i++)
            {
                var go = robots.Place(arm, at, set.parts, layer, "Robot arm " + i);
                var a = new Arm { Root = go.transform, Base = Find(go, "robot_arm_base"), Upper = Find(go, "robot_arm_upper"), Fore = Find(go, "robot_arm_fore"), Tool = Find(go, "robot_arm_tool"), Weld = Find(go, "weld"), Phase = i * 1.7f };
                if (!a.Base || !a.Upper || !a.Fore || !a.Tool) continue;
                if (a.Weld) Face(go.transform, a.Weld.position - go.transform.position, centre - go.transform.position);
                a.Upper.SetParent(a.Base, true); a.Fore.SetParent(a.Upper, true); a.Tool.SetParent(a.Fore, true);
                if (a.Weld) a.Weld.SetParent(a.Tool, true);
                if (Find(go, "light_lamp_0") is { } lamp) lamp.SetParent(a.Tool, true);
                var reach = a.Weld ? a.Weld.position - a.Base.position : go.transform.forward;
                reach.y = 0f;
                var side = Vector3.Cross(Vector3.up, reach.sqrMagnitude > 1e-6f ? reach.normalized : Vector3.forward);
                a.B0 = a.Base.localRotation; a.U0 = a.Upper.localRotation; a.F0 = a.Fore.localRotation; a.T0 = a.Tool.localRotation;
                a.BAxis = Quaternion.Inverse(a.Base.rotation) * Vector3.up;
                a.UAxis = Quaternion.Inverse(a.Upper.rotation) * side;
                a.FAxis = Quaternion.Inverse(a.Fore.rotation) * side;
                a.TAxis = Quaternion.Inverse(a.Tool.rotation) * side;
                robots.arms.Add(a);
                if (a.Weld) robots.tips.Add(a.Weld);
                glow ??= Glow(go);
            }
            for (var i = 0; drone && node("robot_drone_" + i) is { } at; i++)
            {
                var go = robots.Place(drone, at, set.parts, layer, "Robot drone " + i);
                var d = new Drone { Root = go.transform, Weld = Find(go, "weld"), Rest = go.transform.position, Turn = go.transform.rotation };
                robots.drones.Add(d);
                if (d.Weld) robots.tips.Add(d.Weld);
                glow ??= Glow(go);
            }
            robots.MakeWelds(glow, layer);
            robots.hullCentre = centre; robots.hullTop = centre + Vector3.up * robots.cell; robots.hullRadius = 4f * robots.cell;
            return robots;
        }

        GameObject Place(GameObject model, Transform at, GameObject parts, int layer, string name)
        {
            var go = UnityEngine.Object.Instantiate(model, at, false);
            go.name = name;
            ModelParts.Fill(go, parts);
            WorldLook.Finish(go);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            made.Add(go);
            return go;
        }

        static Transform Find(GameObject go, string name)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        /// <summary>Turns <paramref name="root"/> round the vertical so its flat <paramref name="from"/> points along <paramref name="to"/>.</summary>
        static void Face(Transform root, Vector3 from, Vector3 to)
        {
            from.y = 0f; to.y = 0f;
            if (from.sqrMagnitude < 1e-6f || to.sqrMagnitude < 1e-6f) return;
            root.rotation = Quaternion.FromToRotation(from.normalized, to.normalized) * root.rotation;
        }

        /// <summary>The robot's own orange glow (the nozzle's tip), for the sparks; null when it has none.</summary>
        static Material Glow(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m && m.name.StartsWith("light_orange", StringComparison.Ordinal)) return m;
            return null;
        }

        /// <summary>A small orange lamp at every nozzle tip and a few sparks round it (cubes in the robots' own orange glow), all off at rest.</summary>
        void MakeWelds(Material glow, int layer)
        {
            if (glow) sparkMesh = Cube();
            foreach (var tip in tips)
            {
                var go = new GameObject("Weld lamp") { layer = layer };
                go.transform.SetParent(tip, false);
                var light = go.AddComponent<Light>();
                light.type = LightType.Point; light.color = new Color(1f, .62f, .28f); light.range = 2.2f * cell; light.shadows = LightShadows.None; light.enabled = false;
                welds.Add(light);
                if (!glow) continue;
                for (var k = 0; k < SparksPerTip; k++)
                {
                    var s = new GameObject("Weld spark") { layer = layer };
                    s.transform.SetParent(tip, false);
                    s.AddComponent<MeshFilter>().sharedMesh = sparkMesh;
                    var r = s.AddComponent<MeshRenderer>();
                    r.sharedMaterial = glow; r.shadowCastingMode = ShadowCastingMode.Off;
                    s.SetActive(false);
                    sparks.Add(s.transform);
                }
            }
        }

        static Mesh Cube()
        {
            var m = new Mesh { name = "weld spark" };
            var v = new Vector3[8];
            for (var i = 0; i < 8; i++) v[i] = new Vector3((i & 1) == 0 ? -.5f : .5f, (i & 2) == 0 ? -.5f : .5f, (i & 4) == 0 ? -.5f : .5f);
            m.vertices = v;
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white, Color.white, Color.white, Color.white, Color.white };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>The ship the robots work on (its box in the world): the drones circle over it.</summary>
        public void Aim(Bounds ship)
        {
            hullCentre = ship.center;
            hullTop = new Vector3(ship.center.x, ship.max.y + .6f * cell, ship.center.z);
            hullRadius = Mathf.Max(.8f * cell, .2f * Mathf.Min(ship.size.x, ship.size.z));
            hull = ship;
        }

        public bool Hovers => drones.Count > 0;

        /// <summary>Where the resting drones are at a moment: up and down by an eighth of a cell, one breath in about four seconds, never in step, with a trace of roll.</summary>
        public void Hover(float seconds)
        {
            for (var i = 0; i < drones.Count; i++)
            {
                var d = drones[i];
                var breath = seconds * (1.5f + .23f * i) + i * 2.1f;
                d.Root.SetPositionAndRotation(d.Rest + Vector3.up * (.125f * cell * Mathf.Sin(breath)), Quaternion.Euler(1.6f * Mathf.Sin(breath * .7f + 1f), 0f, 1.6f * Mathf.Cos(breath * .6f)) * d.Turn);
            }
        }

        /// <summary>The robots at rest (<paramref name="working"/> false) or <paramref name="seconds"/> into a repair of <paramref name="total"/> seconds.</summary>
        public void Pose(bool working, float seconds, float total)
        {
            if (!working && !Working) return;
            Working = working;
            foreach (var a in arms)
            {
                if (!working) { a.Base.localRotation = a.B0; a.Upper.localRotation = a.U0; a.Fore.localRotation = a.F0; a.Tool.localRotation = a.T0; continue; }
                var p = seconds * 1.4f + a.Phase;
                a.Base.localRotation = a.B0 * Quaternion.AngleAxis(14f * Mathf.Sin(p * .6f), a.BAxis);
                a.Upper.localRotation = a.U0 * Quaternion.AngleAxis(9f * Mathf.Sin(p), a.UAxis);
                a.Fore.localRotation = a.F0 * Quaternion.AngleAxis(14f * Mathf.Sin(p + 1.2f), a.FAxis);
                a.Tool.localRotation = a.T0 * Quaternion.AngleAxis(22f * Mathf.Sin(p * 2.1f), a.TAxis);
            }
            var away = working ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(seconds / .8f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((total - seconds) / .8f)) : 0f;
            for (var i = 0; i < drones.Count; i++)
            {
                var d = drones[i];
                var angle = seconds * .9f + i * Mathf.PI;
                var orbit = hullTop + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * hullRadius + Vector3.up * (.25f * cell * Mathf.Sin(seconds * 3f + i));
                d.Root.position = Vector3.Lerp(d.Rest, orbit, away);
                var look = hullCentre - d.Root.position; look.y = 0f;
                d.Root.rotation = away > 0f && look.sqrMagnitude > 1e-6f ? Quaternion.Slerp(d.Turn, Quaternion.FromToRotation(Flat(d.Turn * Vector3.forward), look.normalized) * d.Turn, away) : d.Turn;
            }
            var step = Mathf.FloorToInt(seconds * 12f);
            for (var i = 0; i < welds.Count; i++)
            {
                var k = Hash(i, step);
                var on = working && (k & 3) != 0 && (i < arms.Count ? hull.SqrDistance(welds[i].transform.position) < cell * cell : away > .9f);   // an arm welds when its tip reaches the hull, a drone once it is over it
                welds[i].enabled = on;
                welds[i].intensity = on ? (.6f + ((k >> 4) & 255) / 255f) * .9f * cell * cell : 0f;
                for (var s = 0; s < SparksPerTip; s++)
                {
                    var n = i * SparksPerTip + s;
                    if (n >= sparks.Count) break;
                    var h = Hash(n + 31, step);
                    var lit = on && ((h >> 2) & 1) == 0;
                    sparks[n].gameObject.SetActive(lit);
                    if (!lit) continue;
                    var jitter = new Vector3(((h >> 4) & 255) / 255f - .5f, ((h >> 12) & 255) / 255f - .3f, ((h >> 20) & 255) / 255f - .5f);
                    sparks[n].position = welds[i].transform.position + jitter * (.5f * cell);
                    sparks[n].localScale = Vector3.one * (.1f + .08f * ((h >> 28) & 3) / 3f) / Mathf.Max(1e-4f, sparks[n].parent.lossyScale.x) * cell;
                }
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }

        static uint Hash(int a, int b)
        {
            unchecked
            {
                var k = (uint)(a * 7919 + b * 104729 + 13) * 2654435761u;
                k ^= k >> 15; k *= 2246822519u; k ^= k >> 13;
                return k;
            }
        }

        public void Dispose()
        {
            foreach (var go in made) if (go) Scrap.Kill(go);
            made.Clear();
            if (sparkMesh) Scrap.Kill(sparkMesh);
        }

    }
}

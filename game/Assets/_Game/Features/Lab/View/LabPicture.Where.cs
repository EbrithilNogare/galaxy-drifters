using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>Where things are in the Lab screen's picture (LabPicture.cs): the displays, the floor pipes, the machines' boxes and which machine a press hits.</summary>
    sealed partial class LabPicture
    {
        // ---- where things are

        readonly System.Collections.Generic.Dictionary<string, GameObject> canvases = new System.Collections.Generic.Dictionary<string, GameObject>();

        /// <summary>The room's copy in the picture.</summary>
        public Transform Room => picture.Copy.transform;

        /// <summary>A material of the room by the first of these names it has (null: none), for what the screen adds to it.</summary>
        public Material Material(params string[] names)
        {
            foreach (var name in names)
                foreach (var r in picture.Copy.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials) if (m && m.name.Replace(" (Instance)", "") == name) return m;
            return null;
        }

        /// <summary>The box the display of a machine takes in the picture (0..1 from the top left); a zero rect when the model has none.</summary>
        public Rect Face(string id) => BoxOf(Node("screen_" + id));

        /// <summary>A fresh canvas on the display of a machine, <paramref name="units"/> wide; what is written there shows after <see cref="Layered"/>.</summary>
        public RectTransform Write(string id, float units)
        {
            if (canvases.TryGetValue(id, out var old) && old) { if (Application.isPlaying) { old.SetActive(false); UnityEngine.Object.Destroy(old); } else UnityEngine.Object.DestroyImmediate(old); }
            var rt = GD.Core.View.FaceCanvas.Make("Display " + id, picture.Copy.transform, Node("screen_" + id), picture.Camera, picture.Layer, units);
            canvases[id] = rt ? rt.gameObject : null;
            return rt;
        }

        /// <summary>Puts all that was written on the displays on the picture's layer and has the picture drawn again.</summary>
        public void Layered()
        {
            foreach (var c in canvases.Values) if (c) foreach (var t in c.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            Touch();
        }

        /// <summary>The level of look shown for a machine now (1 before the first <see cref="Show"/>).</summary>
        public int ShownMachine(string machine) => Mathf.Max(1, shownMachine[System.Array.IndexOf(Machines, machine)]);

        /// <summary>The corners of a gas's floor pipe in the world, from its stack to the crafter (flow_&lt;gas&gt;_0..3); empty when the model has none.</summary>
        public Vector3[] Flow(int gas) => flow[gas];

        /// <summary>The box a machine (lab_&lt;id&gt;) takes in the picture: x 0..1 from the left, y 0..1 from the top; a zero rect when the model has none.</summary>
        public Rect Box(string machine) => BoxOf(Node("lab_" + machine));

        /// <summary><paramref name="ahead"/>: what reaches further than that from the node toward the camera is left out (world units).</summary>
        Rect BoxOf(Transform t, float ahead = float.MaxValue)
        {
            if (!t) return Rect.zero;
            var parts = t.GetComponentsInChildren<Renderer>();
            if (parts.Length == 0) return Rect.zero;
            var b = parts[0].bounds;
            foreach (var r in parts) b.Encapsulate(r.bounds);
            float x0 = 1f, x1 = 0f, y0 = 1f, y1 = 0f;
            for (var i = 0; i < 8; i++)
            {
                var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                var over = Vector3.Dot(c - t.position, front) - ahead;
                if (over > 0f) c -= front * over;
                var v = Where(c);
                x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
            }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        /// <summary>The box the stack of a gas shown now takes in the picture, like <see cref="Box"/>: the collector on the wall, without its tank in front.</summary>
        public Rect BoxOfGas(int gas) => BoxOf(stack[gas, Mathf.Clamp(ShownLevel(gas), 1, Stacks) - 1], FootMetres * Metre);

        /// <summary>Where a world point is in the picture: x 0..1 from the left, y 0..1 from the top.</summary>
        public Vector2 Where(Vector3 world) { var v = picture.Where(world); return new Vector2(v.x, v.y); }

        /// <summary>The machine (a gas id, or crafter, rack, store, desk, specimen) a press at (x, y) of the picture (0..1 from the top left) hits: the nearest box of what is drawn along the ray; null when none.</summary>
        public string Hit(float x, float y)
        {
            // not ViewportPointToRay: the picture stands far from the world's middle, where unprojecting in floats is degrees off (presses missed)
            var cam = picture.Camera;
            var tan = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad);
            var ray = new Ray(cam.transform.position, cam.transform.rotation * new Vector3((2f * x - 1f) * tan * cam.aspect, (1f - 2f * y) * tan, 1f));
            string best = null;
            var near = float.MaxValue;
            float Meets(Transform t)
            {
                var first = float.MaxValue;
                if (!t || !t.gameObject.activeInHierarchy) return first;
                foreach (var r in t.GetComponentsInChildren<Renderer>())
                    if (r.enabled && r.bounds.IntersectRay(ray, out var d)) first = Mathf.Min(first, d);
                return first;
            }
            foreach (var c in canvases)   // the displays first: a press on what you read is a press on its machine, whatever big box stands in front
            {
                var d = c.Value ? Meets(Node("screen_" + c.Key)) : float.MaxValue;
                if (d < near) { near = d; best = c.Key; }
            }
            if (best != null) return best;
            for (var g = 0; g < gases.Length; g++)
            {
                var d = Meets(stack[g, Mathf.Clamp(ShownLevel(g), 1, Stacks) - 1]);
                if (d < near) { near = d; best = gases[g]; }
            }
            foreach (var m in Machines)
            {
                var d = Meets(Node("lab_" + m));
                if (d < near) { near = d; best = m; }
            }
            return best;
        }
    }
}

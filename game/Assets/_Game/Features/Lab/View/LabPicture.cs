using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Data;
using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GD.Features.Lab.View
{
    /// <summary>The 3D picture of the Lab screen (decisions 2026-12-18): the standalone room lab.glb (art/specs/lab.md) alone, from <see cref="ModelSet"/> Resources/LabModels.asset (Features/Lab/Editor/LabSetup), its library parts
    /// filled from Art/Models/Lab/lab_parts.glb and its materials finished like every model (Core.View's <see cref="ShipPicture.OfModel"/>), seen by a perspective camera from the room's open side at the tilt and field of view of data/labview.json,
    /// framed so the room fills the picture but for the bands the data keeps free. Every gas has ten stacks (lab_collector_&lt;gas&gt;_1..10): only the one of the collector's level shows (a shut collector shows level 1 with no
    /// liquid and dark pips), its liquid (part:lab_liquid_&lt;L&gt;) lies in the tank and is scaled in length to how full it is. The crafter, rack, store and desk have a look per level too (lab_&lt;machine&gt;_&lt;L&gt;), one shown, and the white liquid and lamp materials are tinted per renderer with the gas's own colour (a property block, the
    /// finished material is never changed); the room's lamps (Core.View's <see cref="Lamps"/>, data/lights.json) light it while the screen is open, a tank's glow lamp in its gas's colour, at the level shown,
    /// dark when the collector is shut. It also says where a node is in the picture (<see cref="Where"/>), which machine a press hits (<see cref="Hit"/>) and where each gas's floor pipe runs (<see cref="Flow"/>).</summary>
    sealed partial class LabPicture : IDisposable
    {
        public const string Models = "LabModels", Model = "lab";
        /// <summary>The stacks the model has per gas (art/specs/lab.md): a collector level above this shows the top stack.</summary>
        public const int Stacks = 10;
        /// <summary>How far a collector reaches from its node toward the camera, in metres of the room (its tank lies further out).</summary>
        const float FootMetres = 1.1f;
        /// <summary>The least room between a machine and the picture's side, as a share of its width.</summary>
        const float Edge = .005f;
        /// <summary>The machines with an object "lab_" + id; all but the specimen have a look per level, "lab_" + id + "_" + L.</summary>
        public static readonly string[] Machines = { "crafter", "rack", "store", "desk", "specimen" };
        /// <summary>The looks a machine has: a higher level shows the top one.</summary>
        public const int MachineStacks = 5;
        static readonly int BaseId = Shader.PropertyToID("baseColorFactor"), EmissiveId = Shader.PropertyToID("emissiveFactor");

        readonly ShipPicture picture;
        readonly string[] gases;
        readonly Color[] colours;
        readonly Transform[,] stack, liquid;
        readonly Vector3[][] flow;
        readonly Dictionary<string, Transform> nodes = new Dictionary<string, Transform>();
        readonly List<(Renderer renderer, int slot, int gas, bool lamp, Color baseColour, Color glow)>[] tinted;
        readonly int[] shownLevel;
        readonly int[] shownMachine = new int[Machines.Length];
        readonly float[] shownFill;
        readonly bool[] shownShut;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly LabLook look;
        readonly Lamps lamps;
        int dirty = 2;   // draws still to do: a canvas made this frame builds its words late, so a change is drawn twice
        Vector3 front;   // the way from the back wall toward the camera, along the floor

        /// <summary>One metre of the room in world units: the distance between the first two collector slots over the metres data/labview.json says they are apart (0 when the model lacks them).</summary>
        public float Metre { get; }

        public RenderTexture Texture => picture.Texture;
        public int Layer => picture.Layer;
        public Camera Camera => picture.Camera;

        /// <summary>Null when the room's model is missing from the build (LabSetup not run) or no picture layer is free.</summary>
        public static LabPicture Make(ViewContext view, LabPlan plan, Func<string, Color32> colour, int pixelsW, int pixelsH)
        {
            var set = Resources.Load<ModelSet>(Models);
            var model = set ? set.Find(Model) : null;
            if (!model) { Debug.LogError($"Lab: Resources/{Models}.asset has no {Model}: run LabSetup (Features/Lab/Editor)"); return null; }
            var fit = Mathf.Min(1f, (float)ShipPicture.MaxSide / Mathf.Max(pixelsW, pixelsH));   // both sides alike: one side cut alone stretched the room
            var picture = ShipPicture.OfModel(view, model, set.parts, "Lab picture", Mathf.RoundToInt(pixelsW * fit), Mathf.RoundToInt(pixelsH * fit));
            return picture == null ? null : new LabPicture(picture, plan, colour, LabLook.Of(view.Data), LightTuning.Of(view.Data), view.Data);
        }

        LabPicture(ShipPicture picture, LabPlan plan, Func<string, Color32> colour, LabLook look, LightTuning light, DataSet data)
        {
            this.picture = picture;
            picture.Copy.transform.rotation = Facing(light);
            lamps = Lamps.Of(data, picture.Copy.transform, picture.Copy.transform.lossyScale.x, picture.Layer);   // the model is built in cells
            foreach (var t in picture.Copy.GetComponentsInChildren<Transform>(true)) nodes[t.name] = t;
            gases = plan.GasId;
            var n = gases.Length;
            colours = new Color[n]; stack = new Transform[n, Stacks]; liquid = new Transform[n, Stacks]; flow = new Vector3[n][];
            shownLevel = new int[n]; shownFill = new float[n]; shownShut = new bool[n];
            tinted = new List<(Renderer, int, int, bool, Color, Color)>[n];
            for (var g = 0; g < n; g++)
            {
                colours[g] = colour(gases[g]);
                tinted[g] = new List<(Renderer, int, int, bool, Color, Color)>();
                for (var l = 0; l < Stacks; l++)
                {
                    if (!nodes.TryGetValue($"lab_collector_{gases[g]}_{l + 1}", out var s)) continue;
                    stack[g, l] = s;
                    foreach (Transform child in s) if (child.name.StartsWith("part:lab_liquid_", StringComparison.Ordinal)) liquid[g, l] = child;
                    Collect(s, g);
                }
                var path = new List<Vector3>();
                for (var k = 0; Node($"flow_{gases[g]}_{k}") is { } at; k++) path.Add(at.position);
                flow[g] = path.ToArray();
                shownLevel[g] = -1; shownFill[g] = -1f;
            }
            FindCells();
            this.look = look;
            var slot0 = Node("lab_collector_" + gases[0]); var slot1 = n > 1 ? Node("lab_collector_" + gases[1]) : null;
            Metre = slot0 && slot1 ? Vector3.Distance(slot0.position, slot1.position) / look.SlotMetres : 0f;
            Frame(look);
            Hang(light);
        }

        /// <summary>How the room is turned in the world the picture shares with the game: by a quarter turn, so the game's sun (data/light.json, the one key light) shines from behind the camera. Facing into it, the camera
        /// sees the sun mirrored in the floors, a broad warm glare that turned the gas bay's dark grating tan. A quarter turn keeps the room's box square to the world (exact framing).</summary>
        static Quaternion Facing(LightTuning light)
        {
            var travel = Quaternion.Euler(light.SunPitch, light.SunYaw, 0f) * Vector3.forward;   // where the sunlight goes
            var yaw = Mathf.Atan2(-travel.x, -travel.z) * Mathf.Rad2Deg;   // the turn that points the room's back wall (-z as built) along it
            return Quaternion.Euler(0f, Mathf.Round(yaw / 90f) * 90f, 0f);
        }

        Transform Node(string name) => nodes.TryGetValue(name, out var t) ? t : null;

        /// <summary>The renderers of a stack whose material is one the game tints (the liquid, its surface, the lamps and pips), with the finished material's own colours.</summary>
        void Collect(Transform root, int g)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (var i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (!m) continue;
                    var name = m.name.Replace(" (Instance)", "");
                    var lamp = name == "lab_gas_lit";
                    if (!lamp && name != "lab_liquid" && name != "lab_liquid_top") continue;
                    var c = m.HasProperty(BaseId) ? m.GetColor(BaseId) : Color.white;
                    var e = m.HasProperty(EmissiveId) ? m.GetColor(EmissiveId) : Color.black;
                    tinted[g].Add((r, i, g, lamp, c, e));
                }
            }
        }

        // ---- the camera
        /// <summary>Puts the camera on the room's open side (away from the collectors on the back wall), tilted and with the field of view of the data, at the distance and aim that make the room's box fill the
        /// picture but for the bands the data keeps free; on a narrow picture (a tablet) from as far back as keeps every machine whole. A few rounds of measuring the box in the picture and correcting are exact
        /// enough for a fixed room.</summary>
        void Frame(LabLook look)
        {
            var cam = picture.Camera;
            cam.orthographic = false;
            cam.fieldOfView = look.Fov;
            var dark = FrameStyle.Screen.Fill;
            cam.backgroundColor = new Color32(dark.r, dark.g, dark.b, 255);   // the screen panel's own dark
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 100f;
            if (WorldLook.Grades) cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;   // the game's grade and soft bloom: the liquids glow as in space
            var room = Node("lab_room");
            var box = room && room.TryGetComponent<Renderer>(out var rr) ? rr.bounds : ModelParts.BoundsOf(picture.Copy);
            var back = picture.Copy.transform.rotation * Vector3.back;   // the room's back wall, where the collectors stand (art/specs/lab.md: everything faces -y in Blender, +z as built)
            back = new Vector3(Mathf.Round(back.x), 0f, Mathf.Round(back.z));
            front = -back;
            var pitch = (90f - look.Tilt) * Mathf.Deg2Rad;
            var forward = Vector3.down * Mathf.Sin(pitch) + back * Mathf.Cos(pitch);
            cam.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            var corners = new Vector3[8];
            for (var i = 0; i < 8; i++) corners[i] = new Vector3((i & 1) == 0 ? box.min.x : box.max.x, (i & 2) == 0 ? box.min.y : box.max.y, (i & 4) == 0 ? box.min.z : box.max.z);
            float x0 = look.Side, x1 = 1f - look.Side, y0 = look.Bottom, y1 = 1f - look.Top;
            var target = box.center;
            var distance = box.size.magnitude * 1.5f;
            var tan = Mathf.Tan(look.Fov * 0.5f * Mathf.Deg2Rad);
            for (var round = 0; round < 48; round++)
            {
                cam.transform.position = target - forward * distance;
                var reach = round < 24 ? 0f : MachineReach();   // the second half only where the first left a machine cut
                if (round == 24 && reach <= 1f) break;
                float lx = 1f, hx = 0f, ly = 1f, hy = 0f;
                foreach (var c in corners)
                {
                    var v = cam.WorldToViewportPoint(c);
                    lx = Mathf.Min(lx, v.x); hx = Mathf.Max(hx, v.x); ly = Mathf.Min(ly, v.y); hy = Mathf.Max(hy, v.y);
                }
                var grow = Mathf.Max((hx - lx) / (x1 - x0), (hy - ly) / (y1 - y0), reach);
                var across = 2f * distance * tan;
                target -= cam.transform.right * (((x0 + x1) - (lx + hx)) * 0.5f * across * cam.aspect) + cam.transform.up * (((y0 + y1) - (ly + hy)) * 0.5f * across);
                distance *= Mathf.Lerp(1f, grow, 0.8f);
            }
            cam.transform.position = target - forward * distance;
            var nearest = float.MaxValue;
            foreach (var c in corners) nearest = Mathf.Min(nearest, cam.WorldToViewportPoint(c).z);
            cam.nearClipPlane = Mathf.Max(.05f, Mathf.Min(distance * .3f, nearest * .8f));   // as in the garage: a near plane at the camera leaves so little depth that thin plates cut each other
            Top = 1f;
            foreach (var c in corners) Top = Mathf.Min(Top, 1f - cam.WorldToViewportPoint(c).y);
        }

        /// <summary>How far from the middle the outermost machine reaches, against what keeps it whole (above 1: cut).</summary>
        float MachineReach()
        {
            var reach = 0f;
            foreach (var m in Machines)
            {
                var r = Box(m);
                if (r.width > 0f) reach = Mathf.Max(reach, Mathf.Max(r.xMax - .5f, .5f - r.xMin) / (.5f - Edge));
            }
            return reach;
        }

        /// <summary>Where the top of the room's walls is in the picture (0..1 from the top).</summary>
        public float Top { get; private set; }

        // ---- the gas stacks
        /// <summary>Shows the stack of each collector's level (1 to <see cref="Stacks"/>; a shut one shows level 1, no liquid, dark lamps), its liquid at the tank's share, tinted in its gas's colour. Cheap when nothing changed.</summary>
        public void Show(LabRoom room)
        {
            for (var m = 0; m < Machines.Length; m++)
            {
                var part = Machines[m] == "specimen" ? -1 : room.Plan.PartOf(Machines[m]);
                if (part < 0) continue;
                var level = Mathf.Clamp(room.Level[part], 1, MachineStacks);
                if (level == shownMachine[m]) continue;
                for (var l = 1; l <= MachineStacks; l++) if (Node($"lab_{Machines[m]}_{l}") is { } look1) look1.gameObject.SetActive(l == level);
                shownMachine[m] = level;
                dirty = 2;
            }
            ShowCells(room.Cells);
            ShowJobs(room);
            for (var g = 0; g < gases.Length && g < room.Plan.Gases; g++)
            {
                var shut = room.Level[g] <= 0;
                var level = Mathf.Clamp(room.Level[g], 1, Stacks);
                var fill = shut || room.Capacity(g) == 0 ? 0f : Mathf.Clamp01((float)((double)room.Gas[g] / room.Capacity(g)));
                if (level == shownLevel[g] && shut == shownShut[g] && Mathf.Abs(fill - shownFill[g]) < 0.002f) continue;
                if (level != shownLevel[g] || shut != shownShut[g])
                {
                    for (var l = 0; l < Stacks; l++) if (stack[g, l]) stack[g, l].gameObject.SetActive(l == level - 1);
                    Tint(g, shut);
                }
                shownLevel[g] = level; shownShut[g] = shut; shownFill[g] = fill;
                var drop = liquid[g, level - 1];
                if (drop)
                {
                    drop.gameObject.SetActive(fill > 0.001f);
                    var s = drop.localScale;
                    drop.localScale = new Vector3(Mathf.Max(0.001f, fill), s.y, s.z);
                }
                dirty = 2;
            }
        }

        void Tint(int g, bool shut)
        {
            var c = colours[g];   // SetColor and GetColor both work in the colour space the inspector shows, so a white material times the data colour shows the data colour
            foreach (var (r, slot, _, lamp, baseColour, glow) in tinted[g])
            {
                if (!r) continue;
                r.GetPropertyBlock(block, slot);
                if (lamp && shut) { block.SetColor(BaseId, new Color(.06f, .07f, .08f, baseColour.a)); block.SetColor(EmissiveId, Color.black); }
                else
                {
                    var b = lamp ? 1f : look.LiquidBase;   // the grade's tone mapping turns a bright orange or yellow into one pale yellow: the data keeps the liquids dim enough to keep their hue
                    block.SetColor(BaseId, new Color(baseColour.r * c.r * b, baseColour.g * c.g * b, baseColour.b * c.b * b, baseColour.a));
                    var k = Mathf.Min(lamp ? look.LampGlow : look.LiquidGlow, glow.maxColorComponent);
                    block.SetColor(EmissiveId, new Color(k * c.r, k * c.g, k * c.b, 1f));
                }
                r.SetPropertyBlock(block, slot);
            }
            lamps.Tint("gas", gases[g], c, !shut);   // the tank's glow lamp: a child of the stack's anchor, so only the level shown shines
        }

        /// <summary>The level of stack shown for a gas now (1..<see cref="Stacks"/>; 0 before the first <see cref="Show"/>), and its liquid's share of the tank (the tests read them).</summary>
        public int ShownLevel(int gas) => Mathf.Max(0, shownLevel[gas]);
        public float LiquidShare(int gas) { var l = ShownLevel(gas); var d = l > 0 ? liquid[gas, l - 1] : null; return d && d.gameObject.activeSelf ? d.localScale.x : 0f; }
        /// <summary>Whether the stack of a gas at a level is shown (the tests read it).</summary>
        public bool StackShown(int gas, int level) => stack[gas, level - 1] && stack[gas, level - 1].gameObject.activeSelf;
        /// <summary>The tint the liquid of a gas has now, read back from its renderers' blocks (the tests read it); clear when it has none.</summary>
        public Color LiquidTint(int gas)
        {
            foreach (var (r, slot, _, lamp, _, _) in tinted[gas])
                if (!lamp && r) { r.GetPropertyBlock(block, slot); return block.GetColor(BaseId); }
            return Color.clear;
        }

        /// <summary>Draws the picture again at the next <see cref="Draw"/>.</summary>
        public void Touch() => dirty = 2;
        /// <summary>Renders the picture when something changed since the last time (or always, <paramref name="force"/>).</summary>
        public void Draw(bool force = false)
        {
            if (dirty <= 0 && !force) return;
            dirty = Mathf.Max(0, dirty - 1);
            Canvas.ForceUpdateCanvases();
            if (ShipPicture.CanDraw) { if (show != null) show.Draw(); else picture.Camera.Render(); }
        }

        /// <summary>The room's lamps (the tests read them).</summary>
        public Lamps Lamps => lamps;
        public void Dispose() { lamps.Dispose(); show?.Dispose(); picture.Dispose(); }
    }
}

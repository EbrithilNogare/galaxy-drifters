using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Lab.Sim;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>The 3D picture behind the Lab screen (the user's design, design/gdd-data.js → ui.screens → lab): Core.View's <see cref="ShipPicture"/> (a copy of the player's own ship, its camera and texture) with floor 1 only (the deck with
    /// the lab, no hull). <see cref="Pose"/> moves the camera between the whole-ship framing of the Fit screen (0) and the lab (1): it zooms in and tilts from straight down to the tilt of data/labview.json while it goes.
    /// <see cref="Where"/> says where a point of the model is in the picture, so the plates follow the moving camera. A model without a deck or without the lab anchor just never zooms; a missing plate anchor is a plate that does not show.</summary>
    sealed class LabPicture : System.IDisposable
    {
        /// <summary>The names of the machines' plate anchors in a ship's model (art/specs/lab.md): "plate_" + one of these.</summary>
        public static readonly string[] Machines = { "collector_hydrogen", "collector_helium", "collector_neon", "collector_xenon", "crafter", "desk", "store", "rack", "specimen" };

        readonly ShipPicture ship;
        Transform focusNode;
        string focusId;
        float focusShown = -1f, focusFrac = 1f;
        readonly LabLook look;
        readonly Vector3 wholeCenter, labCenter;
        readonly float wholeSize;
        float labAcross, labAlong, reserve;

        /// <summary>How big the camera looks at the lab: its width in the picture, or its depth in what is left once the bottom <see cref="Reserve"/> is taken.</summary>
        float LabSize => Mathf.Max(labAcross, labAlong / (1f - reserve));

        /// <summary>The bottom part of the picture (0 to 0.4 of its height) the screen covers with its own things (the lanes of the lab): the room is framed in the rest.</summary>
        public void Reserve(float fraction)
        {
            reserve = Mathf.Clamp(fraction, 0f, .4f);
            dirty = true;
        }
        float shown = -1f;

        public RenderTexture Texture => ship.Texture;
        internal ShipPicture Ship => ship;
        /// <summary>True when the model has the lab's anchor, so there is something to zoom onto.</summary>
        public bool HasLab { get; }

        /// <summary>Null when the ship has no model to copy.</summary>
        public static LabPicture Make(ViewContext view, int pixelsW, int pixelsH)
        {
            var ship = ShipPicture.Make(view, "Lab picture", pixelsW, pixelsH);
            return ship != null ? new LabPicture(view, ship) : null;
        }

        LabPicture(ViewContext view, ShipPicture ship)
        {
            this.ship = ship;
            look = LabLook.Of(view.Data);
            ModelParts.Show(ship.Copy, Side.Outside, true);
            var bounds = ModelParts.BoundsOf(ship.Copy);
            ModelParts.Show(ship.Copy, Side.Inside);
            OnlyFirstFloor();
            bounds.Encapsulate(ModelParts.BoundsOf(ship.Copy));
            wholeCenter = bounds.center;
            wholeSize = Mathf.Max(bounds.size.z / 2f, bounds.size.x / 2f / ship.Aspect) / 0.88f;   // the whole ship fills 88% of the picture, as in Fit
            HasLab = ship.FindAnchor("lab_", 0, out var lab);
            labCenter = wholeCenter; labAcross = labAlong = wholeSize;
            if (HasLab)
            {
                var s = lab.lossyScale.x;
                float across = look.LabCells[0] * s, along = look.LabCells[1] * s, high = look.LabCells[2] * s, tilt = look.Tilt * Mathf.Deg2Rad;
                labCenter = lab.position + Vector3.up * high * 0.5f;
                labAcross = across / (2f * ship.Aspect * look.Fill); labAlong = (along * Mathf.Cos(tilt) + high * Mathf.Sin(tilt)) / (2f * look.Fill);
            }
            Pose(0f);
        }

        /// <summary>The lab is on floor 1 (the model's "_floor_0"): the other decks, which would hang over it under a tilted camera, are not drawn.</summary>
        void OnlyFirstFloor()
        {
            foreach (Transform layer in ship.Copy.transform)
            {
                if (!layer.name.Contains("_floor_") || layer.name.EndsWith("_floor_0")) continue;
                foreach (var r in layer.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            }
        }

        /// <summary>The camera goes to a machine (<see cref="Machines"/> id, or "tanks" for the four collectors together, "desk" for the desk and the specimen tube): <paramref name="frac"/> of the picture's width, from its left, is where the machine
        /// is framed (the rest is the screen's panel). Null: the whole room again. <see cref="Pose"/> moves the camera toward it by its <c>focus</c> number.</summary>
        public void FocusOn(string id, float frac)
        {
            focusId = id; focusFrac = Mathf.Clamp(frac, .3f, 1f);
            focusNode = id == null ? null : Node(id == "tanks" ? Machines[0] : id == "desk" ? "desk" : id);
            focusShown = -1f;
        }

        public bool Focused => focusNode != null;

        /// <summary>What a close-up of each machine must show, in metres from its plate anchor: half as wide, half as high (art/specs/lab.md). Four tanks side by side are 9 m wide.</summary>
        static (float halfW, float halfH, float down) Extent(string id) => id switch
        {
            "tanks" => (5.1f, 2.6f, 1.7f),
            "crafter" => (3.5f, 2.6f, 1.5f),
            "desk" => (4.4f, 2.0f, 1.3f),
            _ => (3.0f, 2.2f, 0.8f),
        };

        /// <summary>Where the camera is at <paramref name="progress"/> (0 = the whole ship from straight above, 1 = the lab at the tilt of the data), with the zoom eased at both ends, then <paramref name="focus"/> (0 = the room, 1 = the machine
        /// of <see cref="FocusOn"/>) of the way on to that machine. Draws the picture again when it moved.</summary>
        public void Pose(float progress, float focus = 0f)
        {
            progress = Mathf.Clamp01(progress);
            focus = focusNode ? Mathf.Clamp01(focus) : 0f;
            if (Mathf.Abs(progress - shown) < 0.0005f && Mathf.Abs(focus - focusShown) < 0.0005f && !dirty) return;
            shown = progress; focusShown = focus; dirty = false;
            var e = progress * progress * (3f - 2f * progress);
            var rotation = Quaternion.Euler(90f - look.Tilt * e, 0f, 0f);   // 90 = straight down, the screen's up = north; a smaller number looks from the south, as the game camera does
            var size = wholeSize * Mathf.Pow(LabSize / wholeSize, e);
            var centre = Vector3.Lerp(wholeCenter, labCenter, e) - rotation * Vector3.up * (reserve * size * e);   // the room sits above what the screen puts at the bottom
            if (focus > 0f)
            {
                var f = focus * focus * (3f - 2f * focus);
                var (halfW, halfH, down) = Extent(focusId);
                var metre = MetreUnits;
                var want = Mathf.Max(halfW / (ship.Aspect * focusFrac), halfH) * metre;
                var target = FocusPoint(down * metre) + rotation * Vector3.right * ((1f - focusFrac) * want * ship.Aspect);   // the machine sits in the left part, the panel covers the right
                size = Mathf.Lerp(size, want, f);
                centre = Vector3.Lerp(centre, target, f);
            }
            ship.Camera.orthographicSize = size;
            ship.Camera.transform.SetPositionAndRotation(centre - rotation * Vector3.forward * 100f, rotation);
            ship.Camera.Render();
        }

        bool dirty;

        /// <summary>Draws again at the next <see cref="Pose"/> (the stage changed something).</summary>
        public void Touch() => dirty = true;

        /// <summary>How many world units one metre of the lab is: the four collectors are 6.9 m from the first to the last.</summary>
        float MetreUnits
        {
            get
            {
                var a = Node(Machines[0]); var b = Node(Machines[3]);
                return a && b ? Vector3.Distance(a.position, b.position) / 6.9f : 1f / 7.27f;
            }
        }

        Vector3 FocusPoint(float down)
        {
            if (focusId == "tanks") return (Node(Machines[0]).position + Node(Machines[3]).position) / 2f - Vector3.up * down;
            if (focusId == "desk") return (Node("desk").position + Node("specimen").position) / 2f - Vector3.up * down;
            return focusNode.position - Vector3.up * down;
        }

        readonly Dictionary<string, Transform> nodes = new Dictionary<string, Transform>();

        Transform Node(string machine)
        {
            if (!nodes.TryGetValue(machine, out var node)) nodes[machine] = node = PlateNode(machine);
            return node;
        }

        /// <summary>Where a world point is in the picture: 0..1 from the left, 0..1 from the top.</summary>
        public Vector2 Where(Vector3 world)
        {
            var v = ship.Where(world);
            return new Vector2(v.x, v.y);
        }

        /// <summary>How many art pixels one world unit of the model is across, when the camera is zoomed in on the lab and the picture is <paramref name="artWidth"/> art pixels wide.</summary>
        public float ArtPerUnit(int artWidth) => artWidth / (2f * LabSize * ship.Aspect);

        /// <summary>The plate anchor of a machine (<see cref="Machines"/>) in the model, or null when this ship's model has none. Looked up once, when the plates are made.</summary>
        public Transform PlateNode(string machine) => ship.FindAnchor("plate_" + machine + "_", 0, out var node) ? node : null;

        public void Dispose() => ship.Dispose();
    }
}

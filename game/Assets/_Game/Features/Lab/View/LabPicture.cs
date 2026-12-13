using GD.Core.View;
using GD.Features.Lab.Sim;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>The 3D picture behind the Lab screen (the user's design, design/gdd-data.js → ui.screens → lab): Core.View's <see cref="ShipPicture"/> (a copy of the player's own ship, its camera and texture) as the interior model: floor 1 only (the deck with
    /// the lab), nothing of the outside, no turret. <see cref="Pose"/> moves the camera between the whole-ship framing of the Fit screen (0) and the lab (1): it zooms in and tilts from straight down to the tilt of data/labview.json while it goes.
    /// <see cref="Where"/> says where a point of the model is in the picture, so the plates follow the moving camera. A model without a deck or without the lab anchor just never zooms; a missing plate anchor is a plate that does not show.</summary>
    sealed class LabPicture : System.IDisposable
    {
        /// <summary>The names of the machines' plate anchors in a ship's model (art/specs/lab.md): "plate_" + one of these.</summary>
        public static readonly string[] Machines = { "collector_hydrogen", "collector_helium", "collector_neon", "collector_xenon", "crafter", "desk", "store", "rack", "specimen" };

        readonly ShipPicture ship;
        readonly LabLook look;
        readonly Vector3 wholeCenter, labCenter;
        readonly float wholeSize;
        float labAcross, labAlong;

        /// <summary>How big the camera looks at the lab: its width or its depth in the picture, whichever needs more.</summary>
        float LabSize => Mathf.Max(labAcross, labAlong);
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
            ship.Show(Side.Outside);
            var bounds = ModelParts.BoundsOf(ship.Copy);
            ship.Show(Side.Inside, 0);   // the lab is on floor 1; the other decks would hang over it under a tilted camera, and nothing of the outside shows (no turret)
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

        /// <summary>Where the camera is at <paramref name="progress"/> (0 = the whole ship from straight above, 1 = the lab at the tilt of the data), with the zoom eased at both ends. It never goes closer to one
        /// machine (decisions 2026-12-13: a press selects, it does not zoom). Draws the picture again when it moved.</summary>
        public void Pose(float progress)
        {
            progress = Mathf.Clamp01(progress);
            if (Mathf.Abs(progress - shown) < 0.0005f && !dirty) return;
            shown = progress; dirty = false;
            var e = progress * progress * (3f - 2f * progress);
            var rotation = Quaternion.Euler(90f - look.Tilt * e, 0f, 0f);   // 90 = straight down, the screen's up = north; a smaller number looks from the south, as the game camera does
            var size = wholeSize * Mathf.Pow(LabSize / wholeSize, e);
            var centre = Vector3.Lerp(wholeCenter, labCenter, e);
            ship.Camera.orthographicSize = size;
            ship.Camera.transform.SetPositionAndRotation(centre - rotation * Vector3.forward * 100f, rotation);
            ship.Camera.Render();
        }

        bool dirty;

        /// <summary>Draws again at the next <see cref="Pose"/> (the stage changed something).</summary>
        public void Touch() => dirty = true;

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

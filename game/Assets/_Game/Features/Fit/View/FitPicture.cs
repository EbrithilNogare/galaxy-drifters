using GD.Core.View;
using UnityEngine;

namespace GD.Features.Fit.View
{
    /// <summary>The 3D picture of the player's ship on the Fit screen (the user's round 3 pick: the interior render with the modules on its grid): Core.View's <see cref="ShipPicture"/> (the copy of the real model, its camera and
    /// texture), seen straight down, nose up. A floor shows that deck alone (<see cref="ModelParts.ShowInterior"/>), the hull the outside. The framing is the same on every layer, so the ship does not jump: the whole model fills
    /// <see cref="Fill"/> of the picture. <see cref="Cell"/> says where a corner of the grid lands in the picture, so the plates and modules sit exactly on the deck's own grid cells (the Blender kit builds the grid round the
    /// model's middle, one unit a cell: x ± w/2, y ± h/2, the front row at +y; glTFast turns Blender's (x, y, z) into Unity's (−x, z, −y)).</summary>
    sealed class FitPicture : System.IDisposable
    {
        const float Fill = .94f;
        readonly ShipPicture ship;
        Bounds bounds;

        public RenderTexture Texture => ship.Texture;
        public float Aspect => ship.Aspect;

        /// <summary>Null when the ship has no model to copy.</summary>
        public static FitPicture Make(ViewContext view, int pixelsW, int pixelsH)
        {
            var ship = ShipPicture.Make(view, "Fit picture", pixelsW, pixelsH);
            return ship != null ? new FitPicture(ship) : null;
        }

        FitPicture(ShipPicture ship)
        {
            this.ship = ship;
            ship.Camera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // straight down, the screen's up = north
            ship.Show(Side.Outside);
            bounds = ModelParts.BoundsOf(ship.Copy);
            ship.Show(Side.Inside);
            bounds.Encapsulate(ModelParts.BoundsOf(ship.Copy));
            var size = bounds.size;
            ship.Camera.orthographicSize = Mathf.Max(size.z / 2f, size.x / 2f / Aspect) / Fill;
            ship.Camera.transform.position = new Vector3(bounds.center.x, bounds.center.y + 100f, bounds.center.z);
        }

        /// <summary>A floor (<paramref name="deck"/>, 0 = floor 1) shows that deck and nothing of the outside (no gun, no thruster, no other deck); the hull (<paramref name="outside"/>) the outside as the game draws it. Draws the picture again.</summary>
        public void Show(bool outside, int deck)
        {
            ship.Show(outside ? Side.Outside : Side.Inside, outside ? -1 : deck);
            ship.Camera.Render();
        }

        /// <summary>Where a world point is in the picture: 0..1 from the left, 0..1 from the top.</summary>
        public Vector2 Where(Vector3 world)
        {
            var v = ship.Where(world);
            return new Vector2(v.x, v.y);
        }

        /// <summary>Where the grid point (<paramref name="x"/> columns from the left edge, <paramref name="y"/> rows from the front edge) of a grid <paramref name="w"/> × <paramref name="h"/> is in the picture.</summary>
        public Vector2 Cell(float x, float y, int w, int h)
        {
            float bx = x - w / 2f, by = h / 2f - y;   // Blender: x to the right, y to the front
            return Where(ship.Copy.transform.TransformPoint(new Vector3(-bx, 0f, -by)));
        }

        /// <summary>The anchor of a slot (engine_2, laser_0) in the picture, or false when the model has none.</summary>
        public bool Anchor(string kind, int index, out Vector2 at)
        {
            at = default;
            if (!ship.FindAnchor(kind, index, out var node)) return false;
            at = Where(node.position);
            return true;
        }

        public void Dispose() => ship.Dispose();
    }
}

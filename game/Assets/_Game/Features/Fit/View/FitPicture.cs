using GD.Core.View;
using UnityEngine;

namespace GD.Features.Fit.View
{
    /// <summary>The small 3D picture of the player's ship behind the Fit grid (the user's design, design/gdd-data.js → ui.screens → fit): Core.View's <see cref="ShipPicture"/> (the copy of the real model, its camera and texture), seen straight
    /// down, nose up. A floor shows the decks (<see cref="Side.Inside"/>), the hull the outside. The framing is Fit's own: the model fills 88% of the picture. <see cref="Where"/> says where a point of the model lands in the picture,
    /// so the grid plates sit on the model's engine and laser anchors.</summary>
    sealed class FitPicture : System.IDisposable
    {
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
            ModelParts.Show(ship.Copy, Side.Outside, true);
            bounds = ModelParts.BoundsOf(ship.Copy);
            ModelParts.Show(ship.Copy, Side.Inside);
            bounds.Encapsulate(ModelParts.BoundsOf(ship.Copy));
            Frame();
        }

        /// <summary>A floor shows the decks, the hull its outside (with the detail of the player's own ship). Draws the picture again.</summary>
        public void Show(bool outside)
        {
            ModelParts.Show(ship.Copy, outside ? Side.Outside : Side.Inside, outside);
            ship.Camera.Render();
        }

        /// <summary>The model fills 88% of the picture's height (or width).</summary>
        void Frame()
        {
            var size = bounds.size;
            ship.Camera.orthographicSize = Mathf.Max(size.z / 2f, size.x / 2f / Aspect) / 0.88f;
            ship.Camera.transform.position = new Vector3(bounds.center.x, 100f, bounds.center.z);
            ship.Camera.Render();
        }

        /// <summary>Where a world point is in the picture: 0..1 from the left, 0..1 from the top.</summary>
        public Vector2 Where(Vector3 world)
        {
            var v = ship.Where(world);
            return new Vector2(v.x, v.y);
        }

        public Vector2 Middle => Where(bounds.center);

        /// <summary>The model's length and width in the picture, as shares of its height and width.</summary>
        public Vector2 Extent => new Vector2(bounds.size.x / (2f * ship.Camera.orthographicSize * Aspect), bounds.size.z / (2f * ship.Camera.orthographicSize));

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

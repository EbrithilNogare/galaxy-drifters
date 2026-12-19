using GD.Core.View;
using UnityEngine;

namespace GD.Features.Garage.View
{
    /// <summary>The Garage screen's pictures of the classes: the queue that draws each one (see <see cref="GarageScreen"/>).</summary>
    sealed partial class GarageScreen
    {
        /// <summary>One frame of drawing the classes: a picture is drawn in two frames and kept in the third (the pipeline draws what a camera asked for later in the frame, and a new camera's first
        /// picture may come out empty), then as many new ones start as there are free layers.</summary>
        void Next()
        {
            for (var i = drawing.Count - 1; i >= 0; i--)
            {
                var (key, picture, frames) = drawing[i];
                if (frames < 1) { if (ShipPicture.CanDraw) picture.Camera.Render(); drawing[i] = (key, picture, frames + 1); continue; }
                drawing.RemoveAt(i);
                var texture = pictures[key] = picture.Keep();
                if (waiting.TryGetValue(key, out var images)) foreach (var image in images) if (image) { image.texture = texture; image.enabled = true; }
                waiting.Remove(key);
            }
            while (asked.Count > 0 && ShipPicture.Free > 1)   // one layer stays for a picture of another screen
            {
                var (key, c, w, h, paint) = asked[0];
                asked.RemoveAt(0);
                var picture = ShipPicture.OfModel(view, models.Find(c.Id), models.parts, "Garage " + c.Id, w, h, paint: paint);
                if (picture == null) break;
                drawing.Add((key, picture, 0));
            }
        }

        /// <summary>Lets go of one picture: drawn, being drawn or asked for.</summary>
        void Free(string key)
        {
            if (pictures.TryGetValue(key, out var t) && t) { t.Release(); if (Application.isPlaying) Destroy(t); else DestroyImmediate(t); }
            pictures.Remove(key);
            asked.RemoveAll(a => a.key == key);
            waiting.Remove(key);
            for (var i = drawing.Count - 1; i >= 0; i--) if (drawing[i].key == key) { drawing[i].picture.Dispose(); drawing.RemoveAt(i); }
        }
    }
}

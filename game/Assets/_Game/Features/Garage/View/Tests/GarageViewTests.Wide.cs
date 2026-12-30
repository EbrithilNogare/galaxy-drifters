using System.Linq;
using GD.App.View;
using GD.Core.View;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Garage.View.Tests
{
    /// <summary>The Dry dock on a 4:3 and a 16:10 screen (card #340): the monitors and the rack are whole in the picture and every key of the GUI is whole on the screen, none over another.</summary>
    public partial class GarageViewTests
    {
        static Rect On(Transform screen, Transform key)
        {
            var corners = new Vector3[4];
            ((RectTransform)key).GetWorldCorners(corners);
            Vector2 a = screen.InverseTransformPoint(corners[0]), b = screen.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(a.x, -b.y, b.x, -a.y);
        }

        [TestCase(1600, 1200)]
        [TestCase(1024, 768)]
        [TestCase(1920, 1200)]
        public void OnATallerScreenTheMonitorsTheRackAndTheKeysAreAllThere(int width, int height)
        {
            var hud = Game(out var root);
            Dock(hud, root);
            hud.DrawThrough(Object.FindAnyObjectByType<GameCamera>().Camera, width, height, false);
            var screen = Open(hud, "maxt");
            var cam = GameObject.Find("Garage picture camera").GetComponent<Camera>();
            foreach (var name in new[] { "garage_screen_main", "garage_screen_left", "garage_screen_right", "garage_screen_paint", "garage_paint_wall" })
            {
                var box = Node(Room(), name).GetComponentInChildren<Renderer>().bounds;
                for (var i = 0; i < 8; i++)
                {
                    var at = cam.WorldToViewportPoint(box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    Assert.That(at.x, Is.InRange(0f, 1f), name + " is cut at a side");
                    Assert.That(at.y, Is.InRange(0f, 1f), name + " is cut at the top or bottom");
                }
            }
            var size = ((RectTransform)screen.transform).sizeDelta;
            var keys = screen.ShipKeys.Values.Append(screen.Action).Select(k => On(screen.transform, k.transform)).ToList();
            for (var i = 0; i < keys.Count; i++)
            {
                Assert.IsTrue(keys[i].xMin >= -.5f && keys[i].yMin >= -.5f && keys[i].xMax <= size.x + .5f && keys[i].yMax <= size.y + .5f, $"key {keys[i]} leaves the screen {size}");
                for (var j = 0; j < i; j++) Assert.IsFalse(keys[i].Overlaps(keys[j]), $"keys {keys[i]} and {keys[j]} meet");
            }
            hud.Close();
        }
    }
}

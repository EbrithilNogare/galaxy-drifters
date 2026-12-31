using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Garage.Editor;
using GD.Features.Garage.Sim;
using GD.Features.Hud.Sim;
using GD.Features.Hud.View;
using GD.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Garage.View.Tests
{
    public partial class GarageViewTests
    {
        [Test]
        public void TheMonitorsShowEveryClassWholeAndNoTwoNumbersTouch()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            foreach (var c in GameData.Load().Get(Ships.Topic()))
            {
                Open(hud, c.Id);
                var left = (RectTransform)Node(Room(), "Monitor left");
                foreach (var t in left.GetComponentsInChildren<UiText>(true))
                {
                    var at = ((RectTransform)t.transform).anchoredPosition;
                    Assert.LessOrEqual(at.x + t.Width, left.sizeDelta.x - 4f, c.Id + ": " + t.Text);
                    Assert.LessOrEqual(-at.y, left.sizeDelta.y - 3f, c.Id + ": " + t.Text);
                }
                var main = (RectTransform)Node(Room(), "Monitor main");
                var words = main.GetComponentsInChildren<UiText>(true).Select(t => (t.Text, box: Box(t))).ToList();
                foreach (var (text, box) in words)
                {
                    Assert.IsTrue(box.xMin >= 4f && box.xMax <= main.sizeDelta.x - 4f && box.yMax <= main.sizeDelta.y - 2f, c.Id + ": " + text + " is off the monitor");
                    foreach (var other in words) Assert.IsFalse(other.box != box && other.box.Overlaps(box), c.Id + ": " + text + " touches " + other.Text);
                }
                hud.Close();
            }
        }

        /// <summary>Where a word stands on its monitor, from the top-left corner, with a little air round it.</summary>
        static Rect Box(UiText t)
        {
            var rt = (RectTransform)t.transform;
            return new Rect(rt.anchoredPosition.x - rt.pivot.x * t.Width - .75f, -rt.anchoredPosition.y - UiFont.Cap * t.Size, t.Width + 1.5f, UiFont.Cap * t.Size);
        }

        [Test]
        public void TheShipInTheDockShowsNoMirrorAndTheCameraKeepsItsDepth()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var ship = Open(hud, "nano").Docked;
            var block = new MaterialPropertyBlock();
            var mirrors = 0;
            foreach (var r in ship.GetComponentsInChildren<Renderer>())
                for (var i = 0; r.enabled && i < r.sharedMaterials.Length; i++)
                {
                    if (!(r.sharedMaterials[i].GetFloat("metallicFactor") > .5f)) continue;
                    mirrors++;
                    r.GetPropertyBlock(block, i);
                    Assert.IsTrue(block.HasFloat("metallicFactor") && block.GetFloat("metallicFactor") < .5f, r.sharedMaterials[i].name + ": lit, not a mirror of the dark sky");
                }
            Assert.Greater(mirrors, 0, "the ship has metal");
            var eye = System.Array.Find(Object.FindObjectsByType<Camera>(FindObjectsSortMode.None), c => c.name == "Garage picture camera");
            Assert.Greater(eye.nearClipPlane, eye.farClipPlane * .01f, "a near plane at the camera makes thin plates cut each other");
            hud.Close();
        }
    }
}

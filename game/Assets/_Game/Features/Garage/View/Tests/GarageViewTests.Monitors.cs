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
        public void TheLeftMonitorShowsEveryClassWholeAndTheBarsKeepTheirScale()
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
                var bars = Node(Room(), "Monitor main").GetComponentsInChildren<Image>(true).Where(x => x.name == "Bar").Select(x => x.rectTransform.sizeDelta.x).ToList();
                Assert.AreEqual(Mathf.Max(1.5f, bars[0] * 100f / 3500f), bars[1], .01f, c.Id + ": the Nano's HP on a scale that ends at the most HP any class has");
                hud.Close();
            }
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

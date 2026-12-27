using System.IO;
using System.Linq;
using GD.UI;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Settings.View.Tests
{
    /// <summary>The Credits section names the game's maker and nobody else; the font's licence ships with the build, where its licence asks for it, and on no screen.</summary>
    public class CreditsTests
    {
        [Test]
        public void TheFontsLicenceShipsWithTheBuild()
        {
            var source = File.ReadAllText(Path.Combine(Application.dataPath, "_Game/UI/Fonts/OFL.txt")).Replace("\r\n", "\n");
            Assert.AreEqual(source, Resources.Load<TextAsset>("Credits/ofl").text.Replace("\r\n", "\n"), "copy UI/Fonts/OFL.txt over Features/Settings/View/Resources/Credits/ofl.txt");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheScreenNamesTheMakerAndNobodyElse(bool big)
        {
            var pane = new GameObject("Pane", typeof(RectTransform)).GetComponent<RectTransform>();
            pane.sizeDelta = new Vector2(big ? 640 : 480, 300);
            try
            {
                CreditsPane.Build(pane, big, 48);
                CollectionAssert.AreEqual(new[] { "GALAXY DRIFTERS", "CREATED BY DAVID NÁPRAVNÍK", "GITHUB.COM/EBRITHILNOGARE" }, pane.GetComponentsInChildren<UiText>(true).Select(t => t.Text).ToArray());
                foreach (var c in "David Nápravník NÁPRAVNÍK") Assert.IsTrue(UiFont.Characters.IndexOf(c) >= 0, $"the font draws '{c}' as a question mark");
            }
            finally { Object.DestroyImmediate(pane.gameObject); }
        }
    }
}

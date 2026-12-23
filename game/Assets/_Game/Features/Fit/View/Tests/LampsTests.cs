using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Fit.View.Tests
{
    /// <summary>A deck with more lamps than a phone draws: near ones of a kind are joined, so every place keeps its light and the deck stays as bright.</summary>
    public class LampsTests
    {
        static GameObject Deck()
        {
            var deck = new GameObject("deck");
            void Anchor(string name, float x, float z) { var t = new GameObject(name).transform; t.SetParent(deck.transform, false); t.localPosition = new Vector3(x, 0f, z); }
            for (var i = 0; i < 38; i++) Anchor($"light_warm_{i}_deck", i % 10, i / 10);
            Anchor("light_red_0_deck", 4.1f, 1f);     // right beside a warm one: another kind is never joined
            Anchor("light_warm_38_deck", 60f, 0f);    // a room of its own, far away
            return deck;
        }

        [Test]
        public void MoreLampsThanAllowedAreJoinedAndNoneGoesDark()
        {
            var deck = Deck();
            try
            {
                var all = Lamps.Of(GameData.Load(), deck.transform, 1f, 0);
                Assert.AreEqual(40, all.Count);
                var one = all.At("light_warm_0_deck").intensity;
                all.Dispose();
                var few = Lamps.Of(GameData.Load(), deck.transform, 1f, 0, 32);
                Assert.AreEqual(32, few.Count);
                var warm = deck.GetComponentsInChildren<Light>().Where(l => l.name.Contains("warm")).ToList();
                Assert.AreEqual(31, warm.Count, "the red one is still there");
                Assert.AreEqual(39 * one, warm.Sum(l => l.intensity), .01f * one, "as much light as before");
                Assert.LessOrEqual(warm.Max(l => l.intensity), 2.01f * one, "spread over the deck, not piled into one lamp");
                foreach (Transform anchor in deck.transform)
                    if (anchor.name.Contains("warm")) Assert.LessOrEqual(warm.Min(l => (l.transform.position - anchor.position).magnitude), .51f, anchor.name + " has a lamp near it");
            }
            finally { Object.DestroyImmediate(deck); }
        }
    }
}

using System;
using System.Linq;
using GD.App.View;
using GD.Features.Combat.Sim;
using GD.UI;
using NUnit.Framework;

namespace GD.Features.Combat.View.Tests
{
    /// <summary>The words for a lost ship: three lines for every enemy and every way to be hurt, short enough for the Garage's main monitor.</summary>
    public class DownfallWordsTests
    {
        [Test]
        public void EveryWayToLoseAShipHasItsThreeLines()
        {
            var data = GameData.Load();
            var foes = data.Get(Foe.Topic()).Count();
            foreach (Harm how in Enum.GetValues(typeof(Harm)))
                for (var foe = 0; foe <= foes; foe++)
                    foreach (var shooters in new[] { 1, 4 })
                    {
                        var (who, line, tip) = CombatView.Words(data, foe, shooters, how);
                        Assert.That(new[] { who, line, tip }, Has.All.Not.Empty);
                        Assert.That(UiWords.Wrap(line, 146f, .6f).Count + UiWords.Wrap(tip, 146f, .6f).Count, Is.LessThanOrEqualTo(5), line + " " + tip);
                    }
        }
    }
}

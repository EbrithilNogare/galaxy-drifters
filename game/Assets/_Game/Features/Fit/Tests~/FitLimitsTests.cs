using System.Collections.Generic;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Fit.Sim;
using NUnit.Framework;

namespace GD.Features.Fit.Tests
{
    /// <summary>The full bar of the Fit screen's stats (<see cref="FitLimits"/>): the most a class can reach in each number is at least what any fitting of it makes, and the 1-wide Nano stops at the marks that fit its grid.</summary>
    public class FitLimitsTests
    {
        [Test]
        public void NoFittingGoesPastTheMostAndTheNanoTopsOutAtM2Shields()
        {
            var rules = new FitRules(AppSimTests.RepoData());
            var most = FitLimits.Most(rules, "nano");
            var start = rules.Report("nano", new List<Placed> { new Placed("shield", 1, 0), new Placed("generator", 1, 1), new Placed("cargo", 1, 2) });
            Assert.That(most.Stats.Shield, Is.GreaterThanOrEqualTo(start.Stats.Shield));
            Assert.That(most.Stats.Cargo, Is.GreaterThanOrEqualTo(start.Stats.Cargo));
            Assert.That(most.Energy, Is.GreaterThanOrEqualTo(start.Energy));
            var allShields = rules.Report("nano", new List<Placed> { new Placed("shield", 2, 0), new Placed("shield", 1, 2) });   // an M2 shield (1 x 2) and an M1: every cell a shield
            Assert.That(most.Stats.Shield, Is.EqualTo(3 * 50 * 2.5f / 2).Within(1e-3), "three cells at the best per cell that fits a 1-wide grid: M2, 2.5 x 50 over two cells");
            Assert.That(allShields.Stats.Shield, Is.LessThanOrEqualTo(most.Stats.Shield + 1e-3));
            Assert.That(FitLimits.Most(rules, "maxf").Stats.Shield, Is.GreaterThan(most.Stats.Shield), "a bigger grid holds more");
        }
    }
}

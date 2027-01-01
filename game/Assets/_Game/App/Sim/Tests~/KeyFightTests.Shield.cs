using System;
using GD.Features.Fit.Sim;
using GD.Features.Keys.Sim;
using GD.Core.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Leech shots and the shield cell.</summary>
    public partial class KeyFightTests
    {
        // ---- leech shots

        [TestCase("tesk_warship"), TestCase("wenna_warship"), TestCase("oolm_warship")]
        public void LeechShotsPutHalfOfTheShieldTheyTakeIntoYoursForSixSeconds(string kind)
        {
            Game(Kit("mids", 2, "laser", ("shield", 1)), kind, ("leech", 2));
            float mine = 0f, taken = 0f, late = 0f;
            void Before() { Me.Hp = Me.HpMax; Me.Shield = 0f; Me.ShieldDown = 999; It.Shield = It.ShieldMax; It.Gel = It.Silk = false; It.Regen = 0f; It.Dps = 0f; }
            Fire();
            Step(Cycle, Before, () => late += Me.Shield);
            Assert.That(late, Is.Zero, "not without the key");
            Press("leech");
            Step(6 * 30 + 1, Before, () => { mine += Me.Shield; taken += It.ShieldMax - It.Shield; });
            Assert.That(taken, Is.GreaterThan(100f));
            Assert.That(mine, Is.EqualTo(taken / 2f).Within(taken * .02f));
            Step(2 * Cycle, Before, () => late += Me.Shield);
            Assert.That((late, Count("leech")), Is.EqualTo((0f, 1)), "over after six seconds, for one charge");
        }

        [Test]
        public void LeechShotsGiveNothingFromHullAndNeverMoreThanTheMaximum()
        {
            Game(Kit("mids", 2, "laser", ("shield", 1)), "krett_warship", ("leech", 2));
            var most = 0f;
            Fire(); Press("leech");
            Step(3 * Cycle, () => { Me.Shield = 0f; Me.ShieldDown = 999; It.Hp = It.HpMax; It.Dps = 0f; }, () => most = Math.Max(most, Me.Shield));
            Assert.That(most, Is.Zero, "bare hull");
            Game(Kit("mids", 2, "laser", ("shield", 1)), "tesk_warship", ("leech", 2));
            Fire(); Press("leech");
            Step(3 * Cycle, () => { Me.Shield = Me.ShieldMax - 1f; It.Shield = It.ShieldMax; It.Dps = 0f; }, () => most = Math.Max(most, Me.Shield));
            Assert.That(most, Is.EqualTo(Me.ShieldMax));
        }

        // ---- the shield cell

        [Test]
        public void AShieldCellFillsFortyPercentInThreeSecondsUnderFireWithAnEmptyBattery()
        {
            float Play(bool cell)
            {
                Game(Kit("mids", 2, "laser", ("shield", 2)), "krett_warship", ("cell", 2));
                var most = Me.ShieldMax;
                void Before() { Charge = 0f; Hunts(); It.Dps = 5f; Me.Hp = Me.HpMax; Me.ShieldDown = 999; }
                Me.Shield = most * .3f;
                if (cell) sim.Send(new Command(KeysFeature.PressOf("cell"), player));
                Step(92, Before);
                Assert.That(Me.Hits, Is.GreaterThan(60), "it is under fire");
                Assert.That(Charge, Is.LessThan(1f));
                Assert.That(Count("cell"), Is.EqualTo(cell ? 1 : 2));
                return Me.Shield / most;
            }
            Assert.That(Play(true) - Play(false), Is.EqualTo(.4f).Within(.002f));
        }

        [Test]
        public void AShieldCellNeverFillsOverTheMaximumAndAWholeShieldKeepsIt()
        {
            Game(Kit("mids", 2, "laser", ("shield", 2)), "krett_warship", ("cell", 3));
            Me.Shield = Me.ShieldMax;
            Press("cell"); Step(3);
            Assert.That((Count("cell"), KeysFeature.Answer(sim.World, player).Message), Is.EqualTo((3, "There is no shield to fill.")));
            Me.Shield = Me.ShieldMax * .9f;
            Press("cell"); Step(90, () => It.Dps = 0f, () => Assert.That(Me.Shield, Is.LessThanOrEqualTo(Me.ShieldMax)));
            Assert.That((Me.Shield, Count("cell")), Is.EqualTo((Me.ShieldMax, 2)));
            Game(Kit("mids", 1), "krett_warship", ("cell", 3));
            Assert.That(Me.ShieldMax, Is.Zero);
            Press("cell"); Step(3);
            Assert.That(Count("cell"), Is.EqualTo(3), "a ship without a shield");
        }
    }
}

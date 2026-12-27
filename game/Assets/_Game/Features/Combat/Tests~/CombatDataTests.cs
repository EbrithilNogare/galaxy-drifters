using GD.App.Sim.Tests;
using GD.Features.Combat.Sim;
using NUnit.Framework;

namespace GD.Features.Combat.Tests
{
    /// <summary>What an angry enemy keeps away and how wide a wreck is are data (data/combat.json, task data-audit), with the numbers the code had.</summary>
    public class CombatDataTests
    {
        [Test]
        public void EveryEnemyShipHasALootTableOfSalvageSmallOnesPayOneToThreeBigOnesAndBossesTenToFifteenAndTierFiveComesOnlyFromBosses()
        {
            var data = AppSimTests.RepoData();
            var tables = new System.Collections.Generic.Dictionary<string, LootTable>();
            foreach (var l in data.Get(LootTable.Topic())) tables[l.Id] = l;
            var bosses = new System.Collections.Generic.HashSet<string>();
            var lasting = new System.Collections.Generic.HashSet<string>();   // who cannot be killed (the Hush) leaves some of the ore it lives on too
            foreach (var foe in data.Get(Foe.Topic())) { if (foe.Mends > 0f) lasting.Add(foe.Id); Assert.That(tables.ContainsKey(foe.Id), Is.True, foe.Id + " has a table"); if (foe.Boss) bosses.Add(foe.Id); }
            foreach (var l in tables.Values)
            {
                int min = 0, max = 0, top = 0;
                foreach (var d in l.Drops)
                {
                    var r = GD.Core.Sim.Resource.Find(data, d.Resource);
                    if (!lasting.Contains(l.Id) || r.Src != GD.Core.Sim.Resource.Asteroid) Assert.That(r.Src, Is.EqualTo(GD.Core.Sim.Resource.Salvage).Or.EqualTo(GD.Core.Sim.Resource.Drop), l.Id);
                    top = System.Math.Max(top, r.Tier);
                    min += d.Min; max += d.Max;
                }
                var big = (min, max) == (10, 15);
                if (bosses.Contains(l.Id)) { Assert.That(min, Is.EqualTo(max).And.InRange(10, 15), l.Id + ": a named boss pays the same every time, 10 to 15 pieces"); continue; }
                Assert.That(big || (min, max) == (1, 3), Is.True, l.Id + " pays " + min + " to " + max + ": 1 to 3, or 10 to 15");
                var ship = GD.Core.Sim.Ships.Find(data, l.Id);   // the Hive is not in the game yet: only its table is
                if (ship != null) Assert.That(big, Is.EqualTo(ship.Size == "Big" || ship.Size == "Max"), l.Id + ": the size of the class says which table");
                if (top == 5) Assert.That(big, Is.True, l.Id + ": tier 5 only from big ships and bosses (the boss flag is in design/gdd-data.js, checked by tools/ship-rules.test.js)");
            }
        }

        [Test]
        public void TheFightsOwnNumbersAreInTheData()
        {
            var t = CombatTuning.Of(AppSimTests.RepoData());
            Assert.That((t.KeepShare, t.WreckPerCell, t.WreckSize), Is.EqualTo((0.6f, 2f, 6f)));
        }
    }
}

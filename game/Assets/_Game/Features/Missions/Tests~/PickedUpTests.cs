using System.Collections.Generic;
using GD.App.Sim.Tests;
using GD.Data;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.Features.Missions.Tests
{
    /// <summary>The first half of a collect order: what is picked up for it.</summary>
    public class PickedUpTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();

        static MainMission Copper()
        {
            foreach (var m in Data.Get(MainMission.Topic())) if (m.Id == "copper") return m;
            throw new KeyNotFoundException("copper");
        }

        static Orders Taken(string track, int progress, params Job[] jobs) => new Orders { MainDone = new List<string>(), Offers = new List<Job>(), Active = new List<Job>(jobs), Track = track, Progress = progress };

        static int Picked(in Orders o, string order, int copper) => PickedUp.Of(Copper(), o, order, res => res == "copper" ? copper : 0);

        [Test]
        public void EveryPieceTakenCountsAtOnceAndWhatWasHandedInStays()
        {
            var o = Taken(MissionsFeature.Main, 0);
            Assert.That((Picked(o, "m", 0), Picked(o, "m", 5), Picked(o, "m", 5000)), Is.EqualTo((0, 5, Copper().N)));
            o.Progress = 100;
            Assert.That((Picked(o, "m", 0), Picked(o, "m", 30)), Is.EqualTo((100, 130)), "sold or handed in: the hold's part goes");
        }

        [Test]
        public void APieceCountsForOneOrderOnlyAndTheTrackedOneIsFirst()
        {
            var a = new Job { Resource = "copper", N = 50, Done = 10 };
            var b = new Job { Resource = "copper", N = 50 };
            var iron = new Job { Resource = "iron", N = 50 };
            var all = Copper().N;
            var o = Taken(MissionsFeature.Contract(1), 0, a, b, iron);
            Assert.That((Picked(o, "c1", 60), Picked(o, "m", 60), Picked(o, "c0", 60), Picked(o, "c2", 60)), Is.EqualTo((50, 10, 10, 0)), "tracked, then the main mission, then the list");
            Assert.That(Picked(o, "c0", 50 + all + 7), Is.EqualTo(17));
            o.Track = null;
            Assert.That((Picked(o, "m", 60), Picked(o, "c0", 60)), Is.EqualTo((60, 10)));
        }
    }
}

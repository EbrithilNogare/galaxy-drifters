using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Data;
using GD.Features.Map.Sim;
using NUnit.Framework;

namespace GD.Features.Map.Tests
{
    /// <summary>The chart's data files are read strictly and fit each other; the plan finds the neighbours, the links and the tunnels the design says (docs/design/03-universe-zones.md).</summary>
    public class MapDataTests
    {
        static List<string> Problems(string file, string from, string to)
        {
            var files = AppSimTests.RepoFiles();
            Assert.That(files[file], Does.Contain(from), "the test's text is not in data/" + file + ".json");
            files[file] = files[file].Replace(from, to);
            return DataSet.Check(files, FeatureList.Topics());
        }

        static MapPlan Plan() => new MapPlan(AppSimTests.RepoData());

        [Test]
        public void TheFilesLoadAndAreInTheGamesTopics()
        {
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            Assert.That(MapFeature.Topics().Select(t => t.Name), Is.EqualTo(new[] { "galaxies", "starmap", "maptuning" }));
            var plan = Plan();
            Assert.That((plan.Galaxies.Length, plan.Systems.Length), Is.EqualTo((4, 31)));
        }

        [TestCase("galaxies", "\"shape\":\"ring\"", "\"shape\":\"cube\"", "must be spiral, barred, irregular or ring")]
        [TestCase("galaxies", "\"at\":[0.27,0.36]", "\"at\":[2,0.36]", "must be two numbers from 0 to 1")]
        [TestCase("galaxies", "\"holeTo\":\"ember\"", "\"holeTo\":\"nowhere\"", "nowhere")]
        [TestCase("starmap", "\"hex\":[2,1]", "\"hex\":[2]", "must be two whole numbers")]
        [TestCase("starmap", "\"zone\":\"haven\"", "\"zone\":\"nowhere\"", "nowhere")]
        [TestCase("starmap", "\"ores\":[\"iron\",\"cobalt\"],\"rich\":1.5,\"name\":\"Sol\"", "\"ores\":[\"iron\",\"unobtainium\"],\"rich\":1.5,\"name\":\"Sol\"", "unobtainium")]
        [TestCase("starmap", "\"rule\":\"heat\"", "\"rule\":\"cold\"", "must be radiation, dark or heat")]
        [TestCase("starmap", "\"kind\":\"hole\"", "\"kind\":\"core\"", "must be set on a system of kind hole")]
        [TestCase("maptuning", "\"dust\": 4200", "\"dust\": 20", "must be 200 to 8000")]
        [TestCase("maptuning", "\"twist\": 0.62", "\"twist\": 4", "must be 0 to 1.6 radians")]
        public void BadDataIsRefusedWithWhy(string file, string from, string to, string why) =>
            Assert.That(string.Join("\n", Problems(file, from, to)), Does.Contain(why));

        [Test]
        public void AnIslandSystemIsRefused()
        {
            var files = AppSimTests.RepoFiles();
            files["starmap"] = files["starmap"].Replace("\"hex\":[2,1]", "\"hex\":[5,5]");
            var e = Assert.Throws<DataException>(() => new MapPlan(DataSet.Load(files, FeatureList.Topics())));
            Assert.That(string.Join("\n", e.Problems), Does.Contain("not all joined"));
        }

        [Test]
        public void EverySideOfAHexagonLeadsToItsNeighbour()
        {
            var plan = Plan();
            var sol = plan.SystemIndex("sol");   // hex [2, 1]: Narrows is above-left (side 2: up-left = [2, 0]), Shallows below-left
            var n = plan.Neighbours(sol);
            Assert.That(n[2], Is.EqualTo(plan.SystemIndex("narrows")));
            Assert.That(n[4], Is.EqualTo(plan.SystemIndex("shallows")));
            Assert.That(n.Count(i => i >= 0), Is.EqualTo(2), "the arm's other sides are the galaxy's edge");
            var drain = plan.Neighbours(plan.SystemIndex("drain"));
            Assert.That(drain.Count(i => i >= 0), Is.EqualTo(2), "the black hole joins the two arms");
        }

        [Test]
        public void LinksCountOncePerPair()
        {
            var plan = Plan();
            Assert.That(plan.Links("milky").Length, Is.EqualTo(8), "two arms of four, each joined to the Drain: a chain of nine");
            Assert.That(plan.Links("halo").Length, Is.EqualTo(6), "a ring of six");
            foreach (var g in plan.Galaxies)
                foreach (var l in plan.Links(g.Id)) Assert.That(l.A, Is.LessThan(l.B));
        }

        [Test]
        public void TunnelsRunFromBlackHoleToBlackHole()
        {
            var plan = Plan();
            var t = plan.Tunnels();
            Assert.That(t.Length, Is.EqualTo(3), "Milky Way - Ember - Shroud - Halo");
            Assert.That(t.All(l => l.Tunnel), Is.True);
            Assert.That(plan.Systems[t[0].A].Id, Is.EqualTo("drain"));
            Assert.That(plan.Systems[t[0].B].Id, Is.EqualTo("swallow"));
            Assert.That(plan.Systems[t[2].B].Id, Is.EqualTo("threshold"));
        }

        [Test]
        public void ArmsCurlAroundTheBlackHoleAndRingsKeepTheirHexagons()
        {
            var plan = Plan();
            Assert.That(plan.Position(plan.SystemIndex("drain")), Is.EqualTo((0f, 0f)), "the black hole is the middle");
            var fence = plan.Position(plan.SystemIndex("fence")); var sieve = plan.Position(plan.SystemIndex("sieve"));
            Assert.That((sieve.x, sieve.y), Is.EqualTo((-fence.x, -fence.y)).Within(1e-3f), "two arms, half a turn apart");
            float Dist((float x, float y) p) => (float)System.Math.Sqrt(p.x * p.x + p.y * p.y);
            float last = 0f;
            foreach (var id in new[] { "fence", "narrows", "sol", "shallows" })
            {
                var d = Dist(plan.Position(plan.SystemIndex(id)));
                Assert.That(d, Is.GreaterThan(last), id + " is further out than the star before it");
                last = d;
            }
            var angleOfFence = System.Math.Atan2(fence.y, fence.x);
            var sol = plan.Position(plan.SystemIndex("sol"));
            Assert.That(System.Math.Atan2(sol.y, sol.x), Is.GreaterThan(angleOfFence + 1.0), "the arm turns on");
            var threshold = plan.Position(plan.SystemIndex("threshold"));
            Assert.That(threshold.x, Is.EqualTo(-1.7320508f).Within(1e-4f), "the Halo's ring stays on the hexagon grid");
            var (x0, y0, x1, y1) = plan.Bounds("milky");
            Assert.That(x0, Is.LessThan(-3f)); Assert.That(x1, Is.GreaterThan(3f)); Assert.That(y0, Is.LessThan(-3f)); Assert.That(y1, Is.GreaterThan(3f));
        }

        [Test]
        public void DustIsTheSameEveryTimeAndStaysNearTheSystems()
        {
            var plan = Plan();
            var a = plan.Dust("milky", 800);
            var b = plan.Dust("milky", 800);
            Assert.That(a.Length, Is.EqualTo(800));
            for (var i = 0; i < a.Length; i++) Assert.That((a[i].X, a[i].Y, a[i].Bright), Is.EqualTo((b[i].X, b[i].Y, b[i].Bright)));
            var (x0, y0, x1, y1) = plan.Bounds("milky");
            var inside = a.Count(s => s.X > x0 - 4 && s.X < x1 + 4 && s.Y > y0 - 4 && s.Y < y1 + 4);
            Assert.That(inside, Is.GreaterThan(780), "the dust is the galaxy, not a spray over the sky");
            Assert.That(a.All(s => s.Bright > 0f && s.Bright <= 1f), Is.True);
            Assert.That(plan.Dust("halo", 800)[5].X, Is.Not.EqualTo(a[5].X), "every galaxy has its own");
        }
    }
}

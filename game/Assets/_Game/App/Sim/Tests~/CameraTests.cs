using GD.Core.Sim;
using GD.Data;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>data/camera.json: the furthest zoom, the share of the screen the flown ship fills at the closest zoom, and how that closest zoom follows the ship's length.</summary>
    public class CameraTests
    {
        const float Fov = 40f, Height = 68f, Back = 30f;

        [Test]
        public void TheClosestZoomFollowsTheShipsLength()
        {
            var data = AppSimTests.RepoData();
            var tuning = CameraTuning.Of(data);
            var player = HeightTuning.Of(data).Player;
            Assert.That(tuning.ZoomMax, Is.EqualTo(1.8f), "the furthest zoom stays 1.8");
            float last = 0f;
            foreach (var c in data.Get(Ships.Topic()))
            {
                var near = tuning.ZoomMinFor(c.Length, player, Fov, Height, Back);
                Assert.That(near, Is.InRange(0.05f, 1f), c.Id);
                Assert.That(near, Is.LessThan(tuning.ZoomMax), c.Id);
                if (c.Length > 0) last = System.Math.Max(last, near);
            }
            var nano = tuning.ZoomMinFor(Length(data, "nano"), player, Fov, Height, Back);
            var biggest = tuning.ZoomMinFor(Length(data, "maxt"), player, Fov, Height, Back);
            Assert.That(nano, Is.LessThan(biggest), "the Nano comes closer than the largest ship");
            Assert.That(last, Is.EqualTo(biggest).Within(1e-5f), "maxt is the longest");
            // a ship twice as long stands twice as far from the camera: depth doubles
            var n = (float)System.Math.Sqrt(Height * Height + Back * Back);
            Assert.That(tuning.ZoomMinFor(20f, 0f, Fov, Height, Back) * 2f, Is.EqualTo(tuning.ZoomMinFor(40f, 0f, Fov, Height, Back)).Within(1e-5f));
            Assert.That(tuning.ZoomMinFor(10f, 0f, Fov, Height, Back) * n, Is.EqualTo(10f / (2f * (float)System.Math.Tan(20.0 * System.Math.PI / 180.0) * tuning.Fill)).Within(1e-3f), "length / (2 tan(fov/2) fill) is the distance");
        }

        static float Length(DataSet data, string id)
        {
            foreach (var c in data.Get(Ships.Topic())) if (c.Id == id) return c.Length;
            throw new System.Exception(id);
        }

        [Test]
        public void AFillOutOfRangeOrMissingIsRefusedAndTheOldFixedMinimumIsGone()
        {
            var files = AppSimTests.RepoFiles();
            var text = files["camera"];
            Assert.That(text, Does.Contain("\"fill\": "), "the test changes this field of data/camera.json");
            Assert.That(text, Does.Not.Contain("zoomMin"), "the closest zoom is computed, not fixed");
            foreach (var bad in new[] { "0", "0.1", "1.5", "-1" })
            {
                files["camera"] = System.Text.RegularExpressions.Regex.Replace(text, "\"fill\": [0-9.]+", "\"fill\": " + bad);
                Assert.Throws<DataException>(() => DataSet.Load(files, FeatureList.Topics()), "fill " + bad);
            }
            files["camera"] = System.Text.RegularExpressions.Regex.Replace(text, "\"fill\": [0-9.]+,", "");
            Assert.Throws<DataException>(() => DataSet.Load(files, FeatureList.Topics()), "no fill");
        }
    }
}

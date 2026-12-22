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

        [TestCase("nano")]
        [TestCase("maxt")]
        public void FiveNotchesGoFromFullyOutToFullyInWhateverTheShip(string ship)
        {
            var data = AppSimTests.RepoData();
            var tuning = CameraTuning.Of(data);
            var min = tuning.ZoomMinFor(Length(data, ship), HeightTuning.Of(data).Player, Fov, Height, Back);
            var want = tuning.ZoomMax;
            for (int i = 0; i < (int)tuning.Notches - 1; i++) want = ZoomWheel.Step(want, 1f, min, tuning.ZoomMax, tuning);
            Assert.That(want, Is.GreaterThan(min * 1.02f));
            want = ZoomWheel.Step(want, 1f, min, tuning.ZoomMax, tuning);
            Assert.That(want, Is.EqualTo(min).Within(1e-4f));
            Assert.That(ZoomWheel.Step(want, -tuning.Notches, min, tuning.ZoomMax, tuning), Is.EqualTo(tuning.ZoomMax).Within(1e-4f), "and back");
            Assert.That(ZoomWheel.Step(1f, 3f, 1.8f, 1.8f, tuning), Is.EqualTo(1.8f), "no range, no zoom");
        }

        [Test]
        public void BothKindsOfWheelNumbersAreNotches()
        {
            Assert.That(ZoomWheel.Notches(1f), Is.EqualTo(1f), "the Input System's default: one a notch");
            Assert.That(ZoomWheel.Notches(-1f), Is.EqualTo(-1f));
            Assert.That(ZoomWheel.Notches(120f), Is.EqualTo(1f), "Windows' own range");
            Assert.That(ZoomWheel.Notches(-240f), Is.EqualTo(-2f));
            Assert.That(ZoomWheel.Notches(100f), Is.InRange(0.8f, 1f), "a browser's own pixels");
            Assert.That(ZoomWheel.Notches(0.1f), Is.EqualTo(0.1f), "a trackpad's small step stays small");
        }

        [Test]
        public void TheWheelCountsEveryNotchButAStreamStaysInHand()
        {
            var tuning = CameraTuning.Of(AppSimTests.RepoData());
            var mouse = new ZoomWheel();
            var taken = 0f;
            for (int frame = 0; frame < 60; frame++) taken += mouse.Take(frame % 6 == 0 ? 1f : 0f, 1f / 60f, tuning);   // ten notches in a second
            Assert.That(taken, Is.EqualTo(10f).Within(1e-3f));
            var pad = new ZoomWheel();
            var first = pad.Take(0.1f, 1f / 60f, tuning);
            Assert.That(first, Is.EqualTo(0.1f));
            taken = 0f;
            for (int frame = 0; frame < 30; frame++) taken += pad.Take(-4f, 1f / 60f, tuning);   // a web trackpad's flood, half a second
            Assert.That(-taken, Is.InRange(tuning.WheelRate * 0.4f, tuning.WheelBurst + tuning.WheelRate * 0.5f));
        }

        [Test]
        public void AHalfSecondSwipeCanBeStoppedHalfwayAndFiveQuickNotchesStillGoEndToEnd()
        {
            var data = AppSimTests.RepoData();
            var tuning = CameraTuning.Of(data);
            var min = tuning.ZoomMinFor(Length(data, "nano"), HeightTuning.Of(data).Player, Fov, Height, Back);
            float Way(float zoom) => (float)(System.Math.Log(tuning.ZoomMax / zoom) / System.Math.Log(tuning.ZoomMax / min));   // 0 fully out, 1 fully in

            var pad = new ZoomWheel();   // a web trackpad: 60 events a second, one notch each
            float want = tuning.ZoomMax;
            var ways = new float[30];
            for (int frame = 0; frame < 30; frame++)
            {
                want = ZoomWheel.Step(want, pad.Take(1f, 1f / 60f, tuning), min, tuning.ZoomMax, tuning);
                ways[frame] = Way(want);
            }
            NUnit.Framework.TestContext.Progress.WriteLine($"swipe: {ways[5]:P0} of the way after 0.1 s, {ways[14]:P0} after 0.25 s, {ways[29]:P0} after 0.5 s");
            Assert.That(ways[5], Is.InRange(0.35f, 0.65f), "stopped after 0.1 s the zoom is about halfway");
            Assert.That(ways[14], Is.LessThan(0.9f), "halfway through the swipe the closest zoom is not reached yet");

            var mouse = new ZoomWheel();
            want = tuning.ZoomMax;
            for (int i = 0; i < 5; i++) want = ZoomWheel.Step(want, mouse.Take(1f, 0.08f, tuning), min, tuning.ZoomMax, tuning);   // five notches in 0.4 s
            Assert.That(want, Is.EqualTo(min).Within(1e-4f));
            for (int i = 0; i < 5; i++) want = ZoomWheel.Step(want, mouse.Take(-1f, i == 0 ? 0.5f : 0.08f, tuning), min, tuning.ZoomMax, tuning);   // the hand turns back after half a second
            Assert.That(want, Is.EqualTo(tuning.ZoomMax).Within(1e-4f), "and back");
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void ANotchSettlesInTheDataTimeAtAnyFrameRate(int fps)
        {
            var tuning = CameraTuning.Of(AppSimTests.RepoData());
            Assert.That(tuning.Settle, Is.LessThanOrEqualTo(0.15f));
            float zoom = 1.8f, want = 1.2f;
            for (int i = 0; i < (int)System.Math.Ceiling(tuning.Settle * fps); i++) zoom = ZoomWheel.Glide(zoom, want, 1f / fps, tuning);
            Assert.That(zoom - want, Is.InRange(0f, (1.8f - want) * 0.06f));
            for (int i = 0; i < fps; i++) zoom = ZoomWheel.Glide(zoom, want, 1f / fps, tuning);
            Assert.That(zoom, Is.EqualTo(want), "and arrives");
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

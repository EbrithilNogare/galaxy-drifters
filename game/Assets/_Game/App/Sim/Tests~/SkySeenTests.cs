using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Every sun and planet of data/systems.json can be seen: from somewhere inside the system's circle its whole disc is on the screen, fully zoomed out, on a 16:9 desktop
    /// and on a 667x375 phone. The picture is placed with the game's own numbers, as Sol's View does it (<see cref="Sky.Place"/>, <see cref="SkyPlace.Pushed"/>, <see cref="CameraRig"/>).
    /// A planet without x and y is on its orbit, so it is checked on many days.</summary>
    public class SkySeenTests
    {
        const int Days = 3000;
        const double Step = 29.7;   // together 244 years: every angle of the slowest orbit

        /// <summary>Sol's outer planets go round the Earth's picture on a circle wider than the screen, so on some days they are off it: each has to be seen on some days only.</summary>
        static readonly string[] Circling = { "sol jupiter", "sol saturn", "sol uranus", "sol neptune", "sol pluto" };

        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly float[] Screens = { 1920f / 1080f, 667f / 375f };

        static SkyPlace Pushed(Backdrop b, Vec2 at)
        {
            var layer = SpaceLayer.Find(Data, b.Layer);
            return new SkyPlace(at, b.Depth, b.Size, layer.Parallax).Pushed(layer.Push, CameraTuning.Of(Data).ZoomMax, HeightTuning.Of(Data).Player);
        }

        /// <summary>The places the camera is tried at: the middle of the circle and three rings out to the rim.</summary>
        static List<Vec2> Flown(StarSystem system)
        {
            var radius = Chart.Radius(Data, system);
            var places = new List<Vec2> { system.Middle };
            foreach (var ring in new[] { 1f, 0.66f, 0.33f })
                for (int k = 0; k < 24; k++)
                    places.Add(system.Middle + new Vec2((float)Math.Cos(k * Math.PI / 12), (float)Math.Sin(k * Math.PI / 12)) * (ring * radius * 0.999f));
            return places;
        }

        static bool Seen(SkyPlace p, List<Vec2> flown, float aspect)
        {
            var zoom = CameraTuning.Of(Data).ZoomMax;
            var lift = CameraRig.Lift(HeightTuning.Of(Data).Player);
            var tan = (float)Math.Tan(CameraRig.Fov * Math.PI / 360.0);
            foreach (var at in flown)
            {
                var eye = CameraRig.Eye(at.X, at.Y, zoom, lift);
                var (x, z) = p.Position(at.X, at.Y);
                var on = CameraRig.Project(eye, x, -p.Depth, z);
                var radius = p.Size / 2f / (on.depth * tan);   // in half screen heights
                if (on.depth > 0f && Math.Abs(on.x) + radius <= aspect && Math.Abs(on.y) + radius <= 1f) return true;
            }
            return false;
        }

        /// <summary>The suns and planets of the system that are off the screen wherever the player flies (on any day; a <see cref="Circling"/> one: on every day), each once.</summary>
        static List<string> Unseen(StarSystem system)
        {
            var flown = Flown(system);
            var days = system.Backdrop.Any(b => b.Orbits) ? Days : 1;
            var planets = system.Backdrop.Where(b => b.Sun != null || b.Body != null && system.BodyNamed(b.Body).Type != "moon").ToList();
            var seen = new HashSet<string>();
            var missed = new HashSet<string>();
            for (int d = 0; d < days; d++)
            {
                var sky = Sky.Place(system, d * Step, CameraRig.Height);
                foreach (var b in planets)
                {
                    var name = $"{system.Id} {b.Id}";
                    if (Circling.Contains(name) ? seen.Contains(name) : missed.Contains(name)) continue;
                    var place = Pushed(b, b.Orbits ? sky[b.Id] : b.At);
                    (Screens.All(a => Seen(place, flown, a)) ? seen : missed).Add(name);
                }
            }
            return planets.Select(b => $"{system.Id} {b.Id}").Where(n => Circling.Contains(n) ? !seen.Contains(n) : missed.Contains(n)).ToList();
        }

        [Test]
        public void EverySunAndPlanetCanBeSeenFromSomewhereInItsSystem()
        {
            var bad = Data.Get(StarSystem.Topic()).SelectMany(Unseen).ToList();
            Assert.That(bad, Is.Empty, "never wholly on the screen: " + string.Join(", ", bad));
        }

        [Test]
        public void ASunMovedFarOutIsNotSeen()
        {
            var system = StarSystem.Find(Data, "sol");
            var sun = system.Backdrop.First(b => b.Sun != null);
            Assert.That(Seen(Pushed(sun, sun.At), Flown(system), Screens[0]), Is.True);
            Assert.That(Seen(Pushed(sun, sun.At + new Vec2(1000f, 0f)), Flown(system), Screens[0]), Is.False);
        }
    }
}

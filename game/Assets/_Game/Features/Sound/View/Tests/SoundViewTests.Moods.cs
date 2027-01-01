using System.Linq;
using GD.Core.Sim;
using NUnit.Framework;

namespace GD.Features.Sound.View.Tests
{
    /// <summary>The music follows what goes on (docs/design/14-sound.md).</summary>
    public partial class SoundViewTests
    {
        /// <summary>In a dark system the music goes down slowly, and comes back in the light.</summary>
        [Test]
        public void TheMusicTurnsDownInTheDark()
        {
            Game();
            var music = view.Player.Loops.First(l => l.Sound.Id == "music");
            for (var i = 0; i < 60; i++) view.Flow(.1f);
            var world = root.Driver.Sim.World;
            world.Bodies.Get(1) = Body.At(new Vec2(0f, 420f));
            var light = world.Conditions.Has(1) ? world.Conditions.Get(1) : default;
            world.Conditions.Set(1, new Conditions { View = 500f });
            for (var i = 0; i < 20; i++) view.Flow(.1f);
            Assert.That(music.Level, Is.GreaterThan(.7f).And.LessThan(.95f), "slowly");
            for (var i = 0; i < 100; i++) view.Flow(.1f);
            Assert.That(view.Mood, Is.EqualTo(GD.Features.Sound.Sim.Mood.Dark));
            Assert.AreEqual(music.Sound.Moods[(int)GD.Features.Sound.Sim.Mood.Dark], music.Level, .01f);
            world.Conditions.Set(1, light);
            for (var i = 0; i < 120; i++) view.Flow(.1f);
            Assert.AreEqual(1f, music.Level, .01f);
        }
    }
}

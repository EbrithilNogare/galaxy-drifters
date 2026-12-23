using System.Linq;
using System.Reflection;
using GD.Core.View;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Hud.View.Tests
{
    /// <summary>Phones ask for 60 frames a second before the first scene; without it Unity holds them at 30.</summary>
    public class FrameRateTests
    {
        [TestCase(RuntimePlatform.Android, 60)] [TestCase(RuntimePlatform.IPhonePlayer, 60)] [TestCase(RuntimePlatform.WebGLPlayer, -1)] [TestCase(RuntimePlatform.WindowsPlayer, -1)]
        public void OnlyPhoneBuildsAskForARate(RuntimePlatform platform, int rate) => Assert.AreEqual(rate, FrameRate.For(platform));

        [Test]
        public void ItIsAskedForBeforeTheFirstScene()
        {
            var ask = typeof(FrameRate).GetMethods(BindingFlags.Static | BindingFlags.NonPublic).SelectMany(m => m.GetCustomAttributes<RuntimeInitializeOnLoadMethodAttribute>()).Single();
            Assert.AreEqual(RuntimeInitializeLoadType.BeforeSceneLoad, ask.loadType);
        }
    }
}

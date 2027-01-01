using System;
using System.Collections.Generic;
using GD.Core.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Reading game data copies nothing (DataSet.Get): a topic's typed list is made once, returned on every call, and cannot be changed.</summary>
    public class DataListTests
    {
        [NonParallelizable] [Test]
        public void EveryCallGivesTheSameReadOnlyListAndAllocatesNothing()
        {
            var data = AppSimTests.RepoData();
            var topic = Resource.Topic();
            var first = data.Get(topic);
            Assert.That(data.Get(topic), Is.SameAs(first));
            Assert.That(data.Get(Resource.Topic()), Is.SameAs(first), "by the topic's name, whoever asks");
            Assert.Throws<NotSupportedException>(() => ((IList<Resource>)first)[0] = first[1]);
            Assert.Throws<NotSupportedException>(() => ((IList<Resource>)first).Add(first[0]));
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) data.Get(topic);
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(512), "bytes allocated by 1000 calls");
        }
    }
}

using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Data;
using NUnit.Framework;

namespace GD.Features.Missions.Tests
{
    /// <summary>What the loader of data/missions.json takes beside the story (<see cref="Sim.MainMission.Side"/>).</summary>
    public class SideDataTests
    {
        /// <summary>"more" keeps a story from counting as finished: only its last mission says it, so whoever adds the next one has to take it off there.</summary>
        [Test]
        public void OnlyTheLastOfASideStorySaysThatItGoesOn()
        {
            foreach (var story in AppSimTests.RepoData().Get(Sim.MainMission.Topic()).Where(m => m.Side).GroupBy(m => m.Arc))
                foreach (var m in story.Take(story.Count() - 1)) Assert.That(m.More, Is.False, m.Id + " is not the last of its story: take \"more\" off");
        }

        [Test]
        public void TheLoaderTakesNoOtherKindBesideTheStory()
        {
            void Bad(string from, string to, string says)
            {
                var files = AppSimTests.RepoFiles();
                Assert.That(files["missions"], Does.Contain(from), from);
                files["missions"] = files["missions"].Replace(from, to);
                Assert.That(Assert.Throws<DataException>(() => DataSet.Load(files, FeatureList.Topics()), to).Message, Does.Contain(says), to);
            }
            const string harbour = "\"name\": \"Their harbour\", \"kind\": \"find\",", listener = "\"name\": \"The Listener\", \"kind\": \"hunt\",", sun = "\"name\": \"A missing sun\", \"kind\": \"find\",";
            const string says = "a side mission is a collect, a find with one place (no trail), or a hunt";
            Bad(harbour, harbour + " \"trail\": [[-190, -90], [0, 0]],", "only a find with one place is flown quietly");
            Bad(sun, sun + " \"trail\": [[-70, 270], [0, 0]],", says);
            Bad(sun, "\"name\": \"A missing sun\", \"kind\": \"deliver\", \"cargo\": \"a lamp\", \"station\": \"Earth Station\",", says);
            Bad(listener, "\"name\": \"The Listener\", \"kind\": \"sell\", \"station\": \"Earth Station\", \"resource\": \"iron\", \"place\": { \"system\": \"uloh\", \"where\": \"Uloh\" },", says);
            Bad(listener, "\"name\": \"The Listener\", \"kind\": \"escape\", \"goal\": \"get out\", \"place\": { \"system\": \"uloh\", \"where\": \"Uloh\" },", says);
            Bad("\"n\": 1, \"drives\": true", "\"n\": 2, \"drives\": true", says);
            Bad(harbour, harbour + " \"steps\": [{ \"id\": \"a\", \"do\": \"Go\", \"say\": \"Go.\", \"check\": {} }],", "only a main one teaches");
            Bad("\"name\": \"Night shift\",", "\"name\": \"Night shift\", \"more\": true,", "it says of a side story that it goes on");
        }
    }
}

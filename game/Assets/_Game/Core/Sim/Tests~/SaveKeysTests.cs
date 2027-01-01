using System;
using System.Linq;
using GD.Core.Sim;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    /// <summary>The fight keys in the save (docs/design/12-save.md, version 23).</summary>
    public class SaveKeysTests
    {
        static readonly SaveRules Rules = SaveSamples.Rules();

        [Test]
        public void TheFightKeysComeBackInTheirOrderAndAVersion22SaveHasNone()
        {
            var text = SaveSamples.RichText.Substring(0, SaveSamples.RichText.Length - 1) + ",\"keys\":\"boost1,cell 3,normal 0,boost1 57\"}";
            var keys = Save.Read(text, Rules).Keys;
            Assert.That((keys.Shot, string.Join(" ", keys.Held.Select(h => h.Id + h.N))), Is.EqualTo(("boost1", "cell3 normal0 boost157")));
            Assert.That(Save.Write(Save.Read(text, Rules), Rules), Is.EqualTo(text));
            Assert.That(Save.Write(GameSave.Copy(Save.Read(text, Rules)), Rules), Is.EqualTo(text), "a copy has them too");
            Assert.That(Save.Read(SaveSamples.RichText, Rules).Keys.IsEmpty, Is.True, "no key: none");
            Assert.That(Assert.Throws<FormatException>(() => Save.Read(text.Replace("{\"v\":24,", "{\"v\":22,"), Rules)).Message, Does.Contain("came in version 23"));
            foreach (var bad in new[] { "", "boost1", "boost1,", "boost1,cell", "boost1,cell -1", "boost1,cell 1.5", "boost1,cell 10000001", "boost1,cell 1,cell 2", "boost1,Cell 1", ",cell 1", "boost1" + string.Concat(Enumerable.Range(0, 25).Select(i => ",k" + i + " 1")) })
                Assert.Throws<FormatException>(() => Save.Read(text.Replace("boost1,cell 3,normal 0,boost1 57", bad), Rules), bad);
        }
    }
}

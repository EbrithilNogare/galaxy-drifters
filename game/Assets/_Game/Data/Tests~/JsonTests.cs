using System;
using System.Globalization;
using System.Linq;
using System.Text;
using GD.Data;
using NUnit.Framework;

namespace GD.Data.Tests
{
    public class JsonTests
    {
        // Single quotes stand for double quotes.
        static string Q(string s) => s.Replace('\'', '"');

        [Test]
        public void ReadsEveryKindAndWritesItBackTheSame()
        {
            const string text = "{'a':[1,-2,3.5,1e3,1E-2,0],'b':{'c':true,'d':false,'e':null},'f':'x\\ny\\\"z\\\\','g':[],'h':{}}";
            var json = Json.Parse(Q(text));
            Assert.That(json.Kind, Is.EqualTo(JsonKind.Object));
            Assert.That(json.Need("a").Items.Select(i => i.Kind), Is.All.EqualTo(JsonKind.Number));
            Assert.That(json.Need("a").Items[2].AsFloat(), Is.EqualTo(3.5f));
            Assert.That(json.Need("b").Need("c").AsBool(), Is.True);
            Assert.That(json.Need("b").Need("e").Kind, Is.EqualTo(JsonKind.Null));
            Assert.That(json.Need("f").AsString(), Is.EqualTo("x\ny\"z\\"));
            Assert.That(json.ToString(), Is.EqualTo(Q(text)), "numbers keep their own text, keys their order");
        }

        [Test]
        public void WhitespaceBetweenTokensIsFineAndKeysKeepTheirOrder()
        {
            var json = Json.Parse(Q(" \t\r\n{ 'z' : 1 ,\n 'a' : [ 2 , 3 ] } \n"));
            Assert.That(json.Keys, Is.EqualTo(new[] { "z", "a" }));
            Assert.That(json.ToString(), Is.EqualTo(Q("{'z':1,'a':[2,3]}")));
        }

        [Test]
        public void WritesNumbersTheSameInEveryCulture()
        {
            var saved = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("cs-CZ");   // decimal comma
                Assert.That(Json.Of(1.5f).ToString(), Is.EqualTo("1.5"));
                Assert.That(Json.Of(-0.25f).ToString(), Is.EqualTo("-0.25"));
                Assert.That(Json.Of(1234567).ToString(), Is.EqualTo("1234567"));
                Assert.That(Json.Parse("[2.5]").Items[0].AsFloat(), Is.EqualTo(2.5f));
            }
            finally { CultureInfo.CurrentCulture = saved; }
        }

        [TestCase(2f, "2.0")]
        [TestCase(0f, "0.0")]
        [TestCase(-0.5f, "-0.5")]
        [TestCase(40.123993f, "40.123993")]
        [TestCase(1e20f, "1E+20")]
        public void AFloatIsWrittenShortestAndAlwaysAsADecimal(float value, string text)
        {
            Assert.That(Json.Of(value).ToString(), Is.EqualTo(text));
            Assert.That(Json.Parse(text).AsFloat(), Is.EqualTo(value));
        }

        // What CoreCLR's "R" printed for every save so far (tests/saves/ keep it): the writer must give exactly that text, with ".0" added
        // to a plain integer, on every runtime. The same seeded floats are checked on Unity's Mono (Editor/Tests/JsonRuntimeTests.cs) by checksum.
        static string Reference(float v)
        {
            var r = v.ToString("R", CultureInfo.InvariantCulture);
            return r.Contains(".") || r.Contains("E") ? r : r + ".0";
        }

        [Test]
        public void FloatsAreWrittenAsCoreClrsShortestRoundTripTextWithAPointAdded()
        {
            var random = new Random(20261210);
            var bytes = new byte[4];
            for (int i = 0; i < 300_000; i++)
            {
                random.NextBytes(bytes);
                var v = BitConverter.ToSingle(bytes, 0);
                if (!float.IsNaN(v) && !float.IsInfinity(v)) Assert.That(Json.Of(v).ToString(), Is.EqualTo(Reference(v)), $"bits {BitConverter.SingleToInt32Bits(v):x8}");
            }
            for (int exponent = -45; exponent <= 38; exponent++)
                foreach (var m in new[] { 1f, 1.5f, 9.99999f, 123456.789f })
                {
                    var v = m * MathF.Pow(10, exponent);
                    if (float.IsInfinity(v)) continue;
                    Assert.That(Json.Of(v).ToString(), Is.EqualTo(Reference(v)), $"{m}e{exponent}");
                    Assert.That(Json.Of(-v).ToString(), Is.EqualTo(Reference(-v)));
                }
            for (int bits = 0x00000001; bits < 0x7F800000; bits += 0x00800000 / 2)   // the edges of every binade: a power of two and its neighbours, where the gap below is half the gap above
                foreach (var edge in new[] { bits & 0x7F800000, (bits & 0x7F800000) - 1, (bits & 0x7F800000) + 1 })
                    if (edge > 0) Assert.That(Json.Of(BitConverter.Int32BitsToSingle(edge)).ToString(), Is.EqualTo(Reference(BitConverter.Int32BitsToSingle(edge))), $"bits {edge:x8}");
            for (int bits = 1; bits < 0x00800000; bits += 977)   // every denormal, thinly
                Assert.That(Json.Of(BitConverter.Int32BitsToSingle(bits)).ToString(), Is.EqualTo(Reference(BitConverter.Int32BitsToSingle(bits))), $"bits {bits:x8}");
            foreach (var v in new[] { 0.0001f, 0.00001f, 99999999f, 123456792f, 1e9f, 1e15f, 1e14f, 16777216f, float.Epsilon, float.MaxValue, float.MinValue, -0f })
                Assert.That(Json.Of(v).ToString(), Is.EqualTo(Reference(v)), $"{v:R}");
        }

        [Test]
        public void TheSeededFloatsHaveOneChecksumOnEveryRuntime()
        {
            // The same number is asserted in Editor/Tests/JsonRuntimeTests.cs, which runs on Unity's Mono.
            Assert.That(SeededChecksum(), Is.EqualTo(3310545162u));
        }

        /// <summary>FNV-1a over the text of 7000 seeded floats (every bit pattern, and positions and speeds). Copied in JsonRuntimeTests.</summary>
        static uint SeededChecksum()
        {
            var random = new Random(20261210);
            var bytes = new byte[4];
            uint hash = 2166136261;
            for (int i = 0; i < 7000; i++)
            {
                float v;
                if (i < 6000) { random.NextBytes(bytes); v = BitConverter.ToSingle(bytes, 0); if (float.IsNaN(v) || float.IsInfinity(v)) continue; }
                else v = (float)(random.NextDouble() * 2000 - 1000);
                foreach (var c in Json.Of(v).ToString()) hash = (hash ^ c) * 16777619;
            }
            return hash;
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void ANumberThatIsNotAFloatCannotBeWritten(float value) => Assert.Throws<ArgumentException>(() => Json.Of(value));

        [Test]
        public void StringsAreEscapedAndReadBack()
        {
            var tricky = "quote\" slash\\ tab\t nl\n cr\r bell\u0007 é ☃ \u2028 end";
            var text = Json.Of(tricky).ToString();
            Assert.That(text.IndexOfAny(new[] { (char)10, (char)9, (char)7, (char)0x2028 }), Is.EqualTo(-1), "control characters are escaped");
            Assert.That(Json.Parse(text).AsString(), Is.EqualTo(tricky));
            Assert.That(Json.Parse("'\\u00e9\\u0041\\/'".Replace('\'', '"')).AsString(), Is.EqualTo("éA/"));
        }

        [Test]
        public void ALoneSurrogateIsEscapedSoUtf8CannotTurnItIntoAReplacementCharacter()
        {
            var lone = "a" + (char)0xD800 + "b" + (char)0xDC00 + "c";
            var text = Json.Of(lone).ToString();
            Assert.That(text, Is.EqualTo("\"a\\ud800b\\udc00c\""));
            Assert.That(Json.Parse(text).AsString(), Is.EqualTo(lone));
            var pair = "\U0001F680 ship";   // a rocket: a valid pair stays as it is
            Assert.That(Json.Of(pair).ToString(), Is.EqualTo("\"" + pair + "\""));
            Assert.That(Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(text)), Is.EqualTo(text), "survives UTF-8 storage");
        }

        [Test]
        public void ALeadingByteOrderMarkIsSkippedButNoOtherOne()
        {
            Assert.That(Json.Parse("\uFEFF[1]").Items.Count, Is.EqualTo(1));
            Assert.Throws<JsonException>(() => Json.Parse("[1]\uFEFF"));
            Assert.Throws<JsonException>(() => Json.Parse("\uFEFF\uFEFF[1]"));
        }

        // The text is hostile: every one must be refused with a JsonException (a FormatException) that says where.
        [TestCase("", "ends too soon")]
        [TestCase("   ", "ends too soon")]
        [TestCase("{", "ends too soon")]
        [TestCase("[1,", "ends too soon")]
        [TestCase("[1,]", "unexpected ']'")]
        [TestCase("{'a':1,}", "a name in quotes")]
        [TestCase("{'a' 1}", "':' expected")]
        [TestCase("{a:1}", "a name in quotes")]
        [TestCase("{'a':1 'b':2}", "',' or '}' expected")]
        [TestCase("[1 2]", "',' or ']' expected")]
        [TestCase("{'a':1,'a':2}", "twice in one object")]
        [TestCase("[1] 2", "more text after the value")]
        [TestCase("[1]]", "more text after the value")]
        [TestCase("'abc", "a string is not closed")]
        [TestCase("'a\\", "ends too soon")]
        [TestCase("'a\\x'", "not an escape")]
        [TestCase("'a\\u12G4'", "four hex digits")]
        [TestCase("'a\\u12'", "four hex digits")]
        [TestCase("'a\\u'", "four hex digits")]
        [TestCase("'a\nb'", "control character")]
        [TestCase("'a\tb'", "control character")]
        [TestCase("NaN", "unexpected 'N'")]
        [TestCase("Infinity", "unexpected 'I'")]
        [TestCase("-Infinity", "digit expected")]
        [TestCase("[-]", "digit expected")]
        [TestCase("01", "more text after the value")]
        [TestCase("1.", "digit expected")]
        [TestCase(".5", "unexpected '.'")]
        [TestCase("+1", "unexpected '+'")]
        [TestCase("1e", "digit expected")]
        [TestCase("0x10", "more text after the value")]
        [TestCase("tru", "unexpected text")]
        [TestCase("nul", "unexpected text")]
        [TestCase("truex", "more text after the value")]
        [TestCase("// c\n[1]", "unexpected '/'")]
        [TestCase("[1] /* c */", "more text after the value")]
        [TestCase("{'a':1}\u00a0", "more text after the value")]
        [TestCase("\u00a0[1]", "unexpected")]
        public void HostileOrBrokenTextIsRefused(string text, string says)
        {
            var e = Assert.Throws<JsonException>(() => Json.Parse(Q(text)));
            Assert.That(e.Message, Does.Contain(says).And.Contain("(line 1, column "));
        }

        [Test]
        public void TheErrorNamesTheLineAndColumn()
        {
            var e = Assert.Throws<JsonException>(() => Json.Parse("{\n  \"a\": 1,\n  \"b\": oops\n}"));
            Assert.That(e.Message, Does.Contain("line 3, column 8"));
        }

        [Test]
        public void ANumberTooLongOrTooBigIsRefusedBeforeItCanHurt()
        {
            var digits = new string('9', 41);
            Assert.Throws<JsonException>(() => Json.Parse(digits));
            Assert.Throws<JsonException>(() => Json.Parse("[1." + new string('0', 100000) + "]"));
            var big = Json.Parse("[1e999,99999999999,2147483648,-2147483649,1.5,1e3,2147483647,-2147483648]").Items;
            Assert.Throws<JsonException>(() => big[0].AsFloat());
            Assert.Throws<JsonException>(() => big[0].AsInt());
            Assert.Throws<JsonException>(() => big[1].AsInt());
            Assert.Throws<JsonException>(() => big[2].AsInt());
            Assert.Throws<JsonException>(() => big[3].AsInt());
            Assert.Throws<JsonException>(() => big[4].AsInt(), "a fraction is not a whole number");
            Assert.Throws<JsonException>(() => big[5].AsInt(), "an exponent is not a whole number");
            Assert.That(big[6].AsInt(), Is.EqualTo(int.MaxValue));
            Assert.That(big[7].AsInt(), Is.EqualTo(int.MinValue));
            Assert.That(big[1].AsFloat(), Is.EqualTo(99999999999f));
        }

        [Test]
        public void DeepNestingStopsAtTheLimitAndNeverOverflowsTheStack()
        {
            Assert.That(Json.Parse(new string('[', Json.MaxDepth) + new string(']', Json.MaxDepth)).Kind, Is.EqualTo(JsonKind.Array));
            var e = Assert.Throws<JsonException>(() => Json.Parse(new string('[', Json.MaxDepth + 1) + new string(']', Json.MaxDepth + 1)));
            Assert.That(e.Message, Does.Contain("nested deeper"));
            Assert.Throws<JsonException>(() => Json.Parse(new string('[', 1_000_000)));
            Assert.Throws<JsonException>(() => Json.Parse(string.Concat(Enumerable.Repeat("{\"a\":", 100_000))));
            Assert.Throws<JsonException>(() => Json.Parse("[[[1]]]", maxDepth: 2));
        }

        [Test]
        public void TooMuchTextIsRefusedWithoutReadingIt()
        {
            Assert.Throws<JsonException>(() => Json.Parse("[1,2,3]", maxLength: 6));
            Assert.That(Json.Parse("[1,2,3]", maxLength: 7).Count, Is.EqualTo(3));
            Assert.Throws<JsonException>(() => Json.Parse(new string(' ', Json.MaxLength + 1)));
            Assert.Throws<JsonException>(() => Json.Parse(null));
        }

        [Test]
        public void ABigObjectIsFastAndAllItsKeysAreFound()
        {
            var sb = new StringBuilder("{");
            for (int i = 0; i < 50_000; i++) sb.Append(i > 0 ? "," : "").Append("\"k").Append(i).Append("\":").Append(i);
            var json = Json.Parse(sb.Append('}').ToString());
            Assert.That(json.Count, Is.EqualTo(50_000));
            Assert.That(json.Need("k49999").AsInt(), Is.EqualTo(49999));
            Assert.That(json["nope"], Is.Null);
            Assert.Throws<JsonException>(() => Json.Parse(sb.ToString().Replace("\"k7\":7,", "\"k8\":7,")), "a duplicate among 50 000 keys is found");
        }

        [Test]
        public void ErrorsNameThePlaceInTheTree()
        {
            var json = Json.Parse(Q("{'entities':[{'id':1},{'id':'x'}]}"));
            var e = Assert.Throws<JsonException>(() => json.Need("entities").Items[1].Need("id").AsInt());
            Assert.That(e.Message, Is.EqualTo("entities[1].id: expected a number, found a string"));
            e = Assert.Throws<JsonException>(() => json.Need("entities").Items[0].Need("body"));
            Assert.That(e.Message, Is.EqualTo("entities[0].body is missing"));
            e = Assert.Throws<JsonException>(() => json.AsString());
            Assert.That(e.Message, Is.EqualTo("the top level: expected a string, found an object"));
        }

        [Test]
        public void ATreeIsEditedAndAValueHasOneParent()
        {
            var json = Json.Parse(Q("{'ticks':5,'x':[1]}"));
            json.Set("tick", json.Remove("ticks"));
            json.Set("x", Json.Of("new"));
            Assert.That(json.ToString(), Is.EqualTo(Q("{'x':'new','tick':5}")));
            Assert.That(json.Remove("none"), Is.Null);
            Assert.Throws<ArgumentException>(() => json.Add("x", Json.Null()), "a key is added once; Set replaces");
            var item = Json.Of(1);
            var a = Json.Arr().Add(item);
            Assert.Throws<InvalidOperationException>(() => Json.Arr().Add(item));
            Assert.Throws<InvalidOperationException>(() => a.Add(a));
            Assert.Throws<JsonException>(() => a.Add("k", item), "an array has no keys");
        }
    }
}

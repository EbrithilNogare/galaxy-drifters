using System.Globalization;
using GD.Data;

namespace GD.DevTools.Scenarios
{
    /// <summary>Reads and checks the <c>expect</c> of a step.</summary>
    static class Expectations
    {
        public const float DefaultTolerance = 0.001f;

        public static Expectation Read(Json e)
        {
            e.Expect(JsonKind.Object);
            bool path = e["path"] != null, evt = e["event"] != null;
            if (path == evt) throw new ScenarioException($"{e.Path}: needs exactly one of path (a value in the state) or event (events seen)");
            if (evt)
            {
                Scenario.Only(e, e.Path, "event", "entity", "count", "min", "max");
                var count = e["count"] == null ? (int?)null : e["count"].AsInt();
                if (count != null && (e["min"] != null || e["max"] != null)) throw new ScenarioException($"{e.Path}: count cannot go with min or max");
                int min = count ?? (e["min"] != null ? e["min"].AsInt() : (e["max"] != null ? 0 : 1)), max = count ?? (e["max"] != null ? e["max"].AsInt() : -1);
                if (min < 0 || (max >= 0 && max < min)) throw new ScenarioException($"{e.Path}: the counts must be 0 or more, and min at most max");
                return new Expectation { Event = e["event"].AsString(), Entity = e["entity"] == null ? 0 : e["entity"].AsInt(), MinCount = min, MaxCount = max };
            }
            Scenario.Only(e, e.Path, "path", "value", "tolerance", "min", "max");
            var text = e["path"].AsString();
            var value = e["value"];
            if (value == null && e["min"] == null && e["max"] == null) throw new ScenarioException($"{e.Path}: needs a value, or min and/or max");
            if (value != null && (e["min"] != null || e["max"] != null)) throw new ScenarioException($"{e.Path}: value cannot go with min or max");
            if (value != null && (value.Kind == JsonKind.Array || value.Kind == JsonKind.Object)) throw new ScenarioException($"{value.Path}: a value is a number, text, true/false or null (expect each part on its own path)");
            if (value != null && value.Kind == JsonKind.Number) value.AsFloat();   // a number the game cannot hold (1e40) is an error here, not a crash later
            if (e["tolerance"] != null && (value == null || value.Kind != JsonKind.Number)) throw new ScenarioException($"{e.Path}.tolerance: only a number value has a tolerance");
            float tolerance = e["tolerance"] == null ? DefaultTolerance : e["tolerance"].AsFloat();
            if (tolerance < 0) throw new ScenarioException($"{e.Path}.tolerance: must be 0 or more");
            return new Expectation
            {
                Path = text, Parsed = StatePath.Parse(text), Value = value, Tolerance = tolerance,
                Min = e["min"] == null ? (float?)null : e["min"].AsFloat(), Max = e["max"] == null ? (float?)null : e["max"].AsFloat(),
            };
        }

        /// <summary>Null when the state meets the expectation, else what is wrong, with the values.</summary>
        public static string Check(Expectation x, Json state)
        {
            if (!x.Parsed.TryGet(state, out var actual, out var why)) return $"{x.Path}: {why}";
            var shown = actual.ToString();
            if (x.Value != null)
            {
                bool ok = x.Value.Kind == JsonKind.Number
                    ? actual.Kind == JsonKind.Number && System.Math.Abs(actual.AsFloat() - x.Value.AsFloat()) <= x.Tolerance
                    : x.Value.Kind == actual.Kind && (x.Value.Kind == JsonKind.Null || x.Value.ToString() == shown);
                return ok ? null : $"{x.Path} is {shown}, expected {x.Value}{(x.Value.Kind == JsonKind.Number ? " ± " + x.Tolerance.ToString("R", CultureInfo.InvariantCulture) : "")}";
            }
            if (actual.Kind != JsonKind.Number) return $"{x.Path} is {shown}, not a number";
            var n = actual.AsFloat();
            if (x.Min != null && n < x.Min) return $"{x.Path} is {shown}, expected at least {x.Min.Value.ToString("R", CultureInfo.InvariantCulture)}";
            if (x.Max != null && n > x.Max) return $"{x.Path} is {shown}, expected at most {x.Max.Value.ToString("R", CultureInfo.InvariantCulture)}";
            return null;
        }
    }
}

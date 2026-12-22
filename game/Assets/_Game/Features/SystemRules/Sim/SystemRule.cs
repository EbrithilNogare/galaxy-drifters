using GD.Data;

namespace GD.Features.SystemRules.Sim
{
    /// <summary>What one rule of a whole system does, one entry of data/systemrules.json, keyed by the value of "rule" in data/starmap.json. A key that is left out changes nothing.</summary>
    public sealed class SystemRule : IEntry
    {
        public string Id { get; }
        public float Speed { get; }
        public float ShieldDrain { get; }
        public float Sensors { get; }
        public float Forgets { get; }
        public float View { get; }
        public float Clear { get; }

        public SystemRule(Fields f)
        {
            Id = f.String("id");
            Speed = Read(f, "speed", 1f, 0.1f, 1f);
            ShieldDrain = Read(f, "shieldDrain", 0f, 0f, 1f);
            Sensors = Read(f, "sensors", 1f, 0.1f, 1f);
            Forgets = Read(f, "forgets", 1f, 0.1f, 1f);
            View = Read(f, "view", 0f, 0f, 10000f);
            Clear = Read(f, "clear", 0f, 0f, 10000f);
            if (View > 0f && Clear >= View) throw f.Bad("clear", $"is {Clear}, must be less than view, {View}");
        }

        static float Read(Fields f, string name, float normal, float min, float max)
        {
            if (!f.Has(name)) return normal;
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        public static Topic<SystemRule> Topic() => new Topic<SystemRule>("systemrules", f => new SystemRule(f));
    }
}

using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Map.Sim;
using GD.Features.Paints.Sim;
using GD.Features.Sol.Sim;

namespace GD.App.Sim
{
    /// <summary>What no single feature can check because it takes two (features know no other feature, so a topic of one cannot link to a topic of another): the enemies of a system's cast and encounters against data/foes.json, the room the lone
    /// enemies need against the foes' sensors and the stations' safe zones, the paints of data/crews.json against data/paints.json, and the galaxy a paint is sold in against data/galaxies.json. <see cref="FeatureList.Systems"/> refuses data with a problem, and a test reads the repo's data through it.
    /// Which part goes with which feature (delete it with that feature, with the <c>using</c> of its assembly): the foe checks (the first loop over the cast, the encounters' sensor room) are Combat's with Sol's cast; the paints checks are Paints', the galaxy one with the Map's too. Without Sol all but the paints checks go; without Combat or Paints, delete the lines that name it; without all three, the file.</summary>
    public static class CastChecks
    {
        public static List<string> Problems(DataSet data)
        {
            var found = new List<string>();
            var foes = new Dictionary<string, Foe>();
            foreach (var f in data.Get(Foe.Topic())) foes[f.Id] = f;
            var combat = CombatTuning.Of(data);
            PilotTuning tuning = null;
            foreach (var p in data.Get(PilotTuning.Topic())) if (p.Id == PilotTuning.Default) tuning = p;
            foreach (var system in data.Get(StarSystem.Topic()))
            {
                foreach (var member in system.AllCast())
                {
                    if (member.Kind != CastKind.Crew) continue;
                    if (!foes.TryGetValue(member.FoeId, out var foe)) { found.Add($"systems.json: {system.Id} has a crew or lone enemy of the foe \"{member.FoeId}\", which is not in foes.json"); continue; }
                    if (foe.ClassId != member.Class) found.Add($"systems.json: {system.Id}: the foe \"{foe.Id}\" flies the class \"{foe.ClassId}\", but its entry says the class \"{member.Class}\"");
                }
                foreach (var e in system.Encounters)
                {
                    if (tuning == null || !foes.TryGetValue(e.FoeId, out var lone)) continue;
                    var need = (lone.Sensors > 0 ? lone.Sensors : combat.SensorRange) / Ships.PixelsPerCell + combat.SafeMargin / Ships.PixelsPerCell + tuning.LoneHome;
                    if (need > tuning.LoneStation)
                        found.Add($"pilotflight.json: loneStation {tuning.LoneStation:0} is less than {need:0} cells ({lone.Id}'s sensors + a station's safe zone + the home's radius): its home would reach into the station's calm");
                }
            }
            var galaxies = new HashSet<string>();
            foreach (var g in data.Get(Galaxy.Topic())) galaxies.Add(g.Id);
            var paints = new HashSet<string>();
            foreach (var p in data.Get(Paint.Topic()))
            {
                paints.Add(p.Id);
                if (p.Galaxy != null && !galaxies.Contains(p.Galaxy)) found.Add($"paints.json: {p.Id} is sold only in the galaxy \"{p.Galaxy}\", which is not in galaxies.json");
            }
            foreach (var c in data.Get(Crew.Topic()))
                if (c.Paint != null && !paints.Contains(c.Paint)) found.Add($"crews.json: {c.Id} wears the paint \"{c.Paint}\", which is not in paints.json");
            return found;
        }
    }
}

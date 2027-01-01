using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Data;
using GD.EditorTools;
using GD.Features.Missions.Sim;

namespace GD.Features.Missions.Editor
{
    /// <summary>Writes the model list of the Missions View (Features/Missions/View/Resources/MissionsModels.asset, a ModelSet): the holo table table_holo.glb (art/specs/table_holo.md) and what its hologram can
    /// show: every station of data/systems.json, the miners' ship and the rocks of data/holotable.json, the enemy classes of the systems' crews, the enemies of the Hunt contracts, the bosses the side missions hunt, the ships on the cards of the side finds and the named bounties' ships, with parts.glb. A model reaches a player only when something refers
    /// to it, so this asset is that reference. Safe to run again: <c>node tools/unity.js run GD.Features.Missions.Editor.MissionsSetup.Run</c> (ProjectSetup does not call it; an editmode test fails when the asset is
    /// out of date).</summary>
    public static class MissionsSetup
    {
        public const string Asset = "Assets/_Game/Features/Missions/View/Resources/MissionsModels.asset";
        public const string Table = "table_holo";

        public static List<string> Wanted()
        {
            var files = DataBake.Files();
            var data = DataSet.Load(files, FeatureList.Topics());
            var t = HoloTuning.Of(data);
            var ids = new List<string> { Table, t.Miner };
            var hunt = ContractTuning.Of(data).Hunt;
            var chart = TableChart.Read(files);
            foreach (var m in data.Get(MainMission.Topic()))
            {
                if (m.Model != null) ids.Add(m.Model);
                if (m.Side && m.Lair != null && TableChart.Find(chart, m.PlaceSystem)?.LairOf(m.Lair) is { } lair) ids.Add(lair.Model);
            }
            foreach (var system in chart)
            {
                ids.AddRange(system.Stations.Select(s => s.Model));
                if (system.FoeClass != null) ids.Add(system.FoeClass);
                if (hunt?.In(system.Id) is { } prey)
                    foreach (var p in prey.Foes) if (system.FoeOf(p.Foe) is { } foe) ids.Add(foe.Model);
            }
            foreach (var b in Bounties.Of(new Simulation(1, FeatureList.Systems(data, false)))) ids.Add(b.Model);
            foreach (var r in data.Get(Resource.Topic()))
                if (r.Look != null) ids.Add($"ore_{r.Look}_{t.OreCells}");
            ids.Add(HoloTuning.Cell);
            ids.AddRange(data.Get(Ships.Topic()).Select(c => c.Id));   // the player's own ship
            return ids.Distinct().ToList();
        }

        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Assets/_Game/Features/Missions/View/Resources");
            ModelSetups.Run(Asset, Wanted());
        }
    }
}

using GD.Data;

namespace GD.Features.Map.Sim
{
    /// <summary>The Map feature (task lab-map-screens; docs/design/03-universe-zones.md → Map): the chart of the galaxies and their star systems (data/galaxies.json, data/starmap.json, data/maptuning.json) and the rules a map
    /// needs from it (<see cref="MapPlan"/>: who borders whom, where the jump links and the black-hole tunnels run, the dust of a galaxy's shape). It has no system and no component: nothing in the world changes, and travel
    /// between systems comes with M6. Its line in App/Sim/FeatureList.cs is <see cref="Topics"/>; its View is the Map screen.</summary>
    public static class MapFeature
    {
        public static Topic[] Topics() => new Topic[] { Galaxy.Topic(), StarNode.Topic(), MapTuning.Topic() };
    }
}

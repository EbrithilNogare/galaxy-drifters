using GD.Data;

namespace GD.DevTools.Bot
{
    public sealed partial class AiPlayer
    {
        /// <summary>What a tick of the run went into.</summary>
        enum Doing { Mining, Flying, Fighting, Jumping, Station, Resting, Waiting }
        static string NameOf(Doing d) => d switch { Doing.Mining => "mining", Doing.Flying => "flying", Doing.Fighting => "fighting", Doing.Jumping => "jumping", Doing.Station => "station", Doing.Resting => "resting", _ => "waiting" };

        readonly int[] spent = new int[7];
        int restUntil, waitUntil;   // the pause after an action (what makes the bot a human); the wait for rocks to grow back
        int rocksTaken, piecesTaken, clicked;
        double gaps;   // cells from the ship to each rock it clicked
        long fromMarket, fromContracts, fromMissions, fromWrecks;

        /// <summary>Counts one tick for the report's "Where the time went": what the plan's formula (tools/balance.js) guesses, measured.</summary>
        void CountTick()
        {
            var doing = mode switch { Mode.Mining => Doing.Mining, Mode.ToDock => Doing.Flying, Mode.Fighting => Doing.Fighting, Mode.Jumping => Doing.Jumping, _ => Now < restUntil ? Doing.Resting : Now < waitUntil ? Doing.Waiting : Doing.Station };
            spent[(int)doing]++;
        }

        Json TimeSpent()
        {
            var ticks = Json.Obj();
            for (int i = 0; i < spent.Length; i++) ticks.Add(NameOf((Doing)i), Json.Of(spent[i]));
            return Json.Obj().Add("ticks", ticks).Add("rocks", Json.Of(rocksTaken)).Add("pieces", Json.Of(piecesTaken)).Add("gap", Json.Of(clicked == 0 ? 0f : (float)(gaps / clicked)))
                .Add("market", Json.Of((float)fromMarket)).Add("contracts", Json.Of((float)fromContracts)).Add("missions", Json.Of((float)fromMissions)).Add("wrecks", Json.Of((float)fromWrecks));
        }
    }
}

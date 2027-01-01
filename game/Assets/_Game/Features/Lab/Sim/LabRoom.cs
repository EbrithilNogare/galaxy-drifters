using System;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Lab.Sim
{
    /// <summary>The lab of one player, as plain data (docs/design/10-lab.md): levels of every part, the gas in the tanks, the cells and parts it made, the queue and what runs. <see cref="Advance"/> (LabRoom.Time.cs) moves all of it
    /// forward by any number of ticks, the commands (LabRoom.Commands.cs) change it. It knows nothing of the rest of the game: the system hands it the player's level and lode. Everything is whole numbers and ticks, so the same
    /// ticks give the same lab on every machine, and one call for n ticks gives what n calls for one tick give (a test holds this).</summary>
    public sealed partial class LabRoom
    {
        public readonly LabPlan Plan;
        /// <summary>The level of every part (collectors first, then crafter, desk, rack, store); a collector the player has not reached yet is 0.</summary>
        public readonly int[] Level;
        /// <summary>The gas in each tank, in sub-units of <see cref="LabPlan.Unit"/>.</summary>
        public readonly long[] Gas;
        /// <summary>The jobs of the queue (recipe numbers), the first one is crafting; <see cref="CraftLeft"/> is its ticks left.</summary>
        public readonly int[] Queue;
        public int QueueCount, CraftLeft;
        public int Cells, Parts;
        /// <summary>The upgrade that runs: the part (-1: none), the level it brings and the ticks left.</summary>
        public int UpPart = -1, UpTo, UpLeft;
        /// <summary>The research that runs (a topic number, -1: none) and its ticks left.</summary>
        public int ResTopic = -1, ResLeft;
        /// <summary>Per topic: done, and the book or drop for it that is owned (taken when the topic starts).</summary>
        public readonly bool[] Finished, Owned;
        /// <summary>The percent every collector gathers more, from the research that is done; the place the lab is in (a number of <see cref="LabPlan.PlaceId"/>).</summary>
        public int Place;
        /// <summary>How far the game's clock was ahead of its ticks when the lab last worked to it (<see cref="KeepUp"/>); <see cref="NoClock"/> while no time is known. Not saved: a load starts from the save's time.</summary>
        public long ClockAhead = NoClock;
        public const long NoClock = long.MinValue;
        /// <summary>The rule of the system the lab is in (data/systemrules.json, "" for none): a research may bring more gas there. Told by whoever made the lab, not part of its state.</summary>
        public string Rule = "";
        /// <summary>What the pilot's skills change, in percent (Core's <see cref="Perks"/>, read before every tick): not part of the lab's state.</summary>
        public int SkillGas, SkillTank, SkillCraft, SkillStudy, SkillUpgrade;
        /// <summary>The lab works this long while the game is closed: the data's hours, twice that with the skill.</summary>
        public int OfflineHours => LongShift ? 2 * Plan.OfflineHours : Plan.OfflineHours;
        public bool LongShift;
        /// <summary>Why the last command was refused (null when it worked), and how many were refused; grows with everything that changes the lab for the screen to redraw.</summary>
        public string Message;
        public int Refused, Version;
        /// <summary>What finished last, in a sentence, and how many things have finished (the screen's note and the dot on the Lab button).</summary>
        public string Done;
        public int DoneCount;

        public LabRoom(LabPlan plan)
        {
            Plan = plan;
            Level = new int[plan.Parts]; Gas = new long[plan.Gases]; Queue = new int[plan.MaxSlots];
            Finished = new bool[plan.Topics]; Owned = new bool[plan.Topics];
            Start();
        }

        /// <summary>A new lab: the collectors that open at level 1 and the machines at level 1, the start gas in the tanks (data/labgases.json start), the queue empty, nothing known.</summary>
        void Start()
        {
            Array.Clear(Gas, 0, Gas.Length); Array.Clear(Queue, 0, Queue.Length); Array.Clear(Finished, 0, Finished.Length); Array.Clear(Owned, 0, Owned.Length);
            for (int g = 0; g < Plan.Gases; g++) Level[g] = Plan.Opens[g] <= 1 ? 1 : 0;
            for (int m = 0; m < LabPlan.Machines; m++) Level[Plan.MachinePart(m)] = 1;
            for (int g = 0; g < Plan.Gases; g++) Gas[g] = Level[g] > 0 ? Math.Min((long)Plan.StartGas[g] * LabPlan.Unit, Capacity(g)) : 0;
            Cells = Parts = QueueCount = CraftLeft = UpTo = UpLeft = ResLeft = Refused = DoneCount = 0;
            UpPart = ResTopic = -1;
            Message = Done = null;
            Place = Plan.Haven;
            ClockAhead = NoClock;
            ForgetAway();
            Version++;
        }

        // ---- What the screen and the rules ask

        public int Machine(int machine) => Level[Plan.MachinePart(machine)];
        public int Slots => Plan.Slots(Machine(LabPlan.Rack));
        public int CellCapacity => Plan.StoreCapacity(Machine(LabPlan.Store));
        public long Capacity(int gas) => Level[gas] == 0 ? 0 : TankAt(gas, Level[gas]) * LabPlan.Unit;
        /// <summary>What the tank holds at a level, in whole units.</summary>
        public long TankAt(int gas, int level) => (long)Plan.Tank[gas][level - 1] * (100 + SkillTank) / 100;
        public int Units(int gas) => (int)(Gas[gas] / LabPlan.Unit);
        /// <summary>Sub-units one tick gathers into this tank: rate × place percent × (100 + the skills' percent).</summary>
        public long Gain(int gas) => Level[gas] == 0 ? 0 : (long)Plan.Rate[gas][Level[gas] - 1] * Plan.PlacePercent[Place] * (100 + SkillGas) * Times(gas);
        /// <summary>How many times as much of this gas the research that is done brings in this system; 1 with none.</summary>
        public int Times(int gas)
        {
            var times = 1;
            for (int t = 0; t < Finished.Length; t++) if (Finished[t] && Plan.TopicGas[t] == gas && Plan.TopicIn[t] == Rule) times *= Plan.TopicTimes[t];
            return times;
        }
        /// <summary>Ticks until this tank is full at the rate it gathers now (rounded up): 0 when it is full or shut, -1 when it gathers nothing (the Lab screen says "Full in ..." from it).</summary>
        public long TicksToFull(int gas)
        {
            var room = Capacity(gas) - Gas[gas];
            if (room <= 0) return 0;
            var gain = Gain(gas);
            return gain <= 0 ? -1 : (room + gain - 1) / gain;
        }
        /// <summary>The tank holds all it can, so its collector stands still (a shut collector has no tank).</summary>
        public bool Full(int gas) => Level[gas] > 0 && Gas[gas] >= Capacity(gas);
        /// <summary>Jobs in the queue that make this (<see cref="LabPlan.MakesCell"/> or <see cref="LabPlan.MakesParts"/>).</summary>
        public int Queued(int makes)
        {
            var n = 0;
            for (int i = 0; i < QueueCount; i++) if (Plan.Makes[Queue[i]] == makes) n++;
            return n;
        }
        public int CraftTicks(int recipe) => LabPlan.Ticks(Plan.RecipeMinutes[recipe], Plan.CrafterPercent, Machine(LabPlan.Crafter)) * (100 + SkillCraft) / 100;
        public int StudyTicks(int topic) => LabPlan.Ticks(Plan.TopicMinutes[topic], Plan.DeskPercent, Machine(LabPlan.Desk)) * (100 + SkillStudy) / 100;
        public int UpgradeTicks(int newLevel) => (int)((long)Plan.UpMinutes[newLevel - 2] * LabPlan.MinuteTicks * (100 + SkillUpgrade) / 100);

        // ---- Hash and state document

        public ulong Hash(ulong h)
        {
            foreach (var l in Level) h = SimHash.Mix(h, (ulong)(uint)l);
            foreach (var g in Gas) h = SimHash.Mix(h, (ulong)g);
            h = SimHash.Mix(SimHash.Mix(h, ((ulong)(uint)Cells << 32) | (uint)Parts), ((ulong)(uint)QueueCount << 32) | (uint)CraftLeft);
            for (int i = 0; i < QueueCount; i++) h = SimHash.Mix(h, (ulong)(uint)Queue[i]);
            h = SimHash.Mix(SimHash.Mix(h, ((ulong)(uint)UpPart << 32) | (uint)UpTo), ((ulong)(uint)UpLeft << 32) | (uint)ResTopic);
            h = SimHash.Mix(SimHash.Mix(h, ((ulong)(uint)ResLeft << 32) | (uint)SkillGas), ((ulong)(uint)Place << 32) | (uint)DoneCount);
            for (int t = 0; t < Finished.Length; t++) h = SimHash.Mix(h, (Finished[t] ? 1UL : 0UL) | (Owned[t] ? 2UL : 0UL));
            if (ClockAhead != NoClock) h = SimHash.Mix(h, (ulong)ClockAhead);   // a game that was never told the time hashes as before
            return SimHash.Text(SimHash.Text(SimHash.Mix(h, ((ulong)(uint)Refused << 32) | (uint)Version), Message), Done);
        }

        public Json Describe()
        {
            var levels = Json.Obj();
            for (int p = 0; p < Plan.Parts; p++) levels.Add(Plan.PartId(p), Json.Of(Level[p]));
            var gas = Json.Obj();
            for (int g = 0; g < Plan.Gases; g++) gas.Add(Plan.GasId[g], Json.Of(Units(g)));
            var queue = Json.Arr();
            for (int i = 0; i < QueueCount; i++) queue.Add(Json.Of(Plan.RecipeId[Queue[i]]));
            var done = Json.Arr();
            var owned = Json.Arr();
            for (int t = 0; t < Plan.Topics; t++)
            {
                if (Finished[t]) done.Add(Json.Of(Plan.TopicId[t]));
                if (Owned[t]) owned.Add(Json.Of(Plan.TopicId[t]));
            }
            return Json.Obj().Add("levels", levels).Add("gas", gas).Add("queue", queue).Add("craftLeft", Json.Of(QueueCount > 0 ? CraftLeft : 0))
                .Add("upgrade", UpPart < 0 ? Json.Null() : Json.Obj().Add("part", Json.Of(Plan.PartId(UpPart))).Add("to", Json.Of(UpTo)).Add("left", Json.Of(UpLeft)))
                .Add("research", ResTopic < 0 ? Json.Null() : Json.Obj().Add("topic", Json.Of(Plan.TopicId[ResTopic])).Add("left", Json.Of(ResLeft)))
                .Add("done", done).Add("owned", owned).Add("gather", Json.Of(SkillGas)).Add("place", Json.Of(Plan.PlaceId[Place]))
                .Add("note", Json.Of(Done ?? "")).Add("noted", Json.Of(DoneCount)).Add("refused", Json.Of(Refused)).Add("message", Json.Of(Message ?? ""));
        }
    }

    /// <summary>The lab as a component of the ship that flies (the lab belongs to the player, not to the ship: it is the same lab in every ship the player flies, and the player has one ship that flies).</summary>
    public struct Laboratory
    {
        public LabRoom Room;

        internal static ulong Hash(ulong h, in Laboratory l) => l.Room.Hash(h);

        internal static void State(in Laboratory l, Json e) => e.Add("lab", l.Room.Describe());
    }
}

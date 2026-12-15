using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GD.UI;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>The one moment every Lab menu design shows, worked out from data/lab*.json and the room picture's JSON (out/lab-r5): the player is level 16 in the Frontier (×1.2), Faster collecting I is done (+15 %),
    /// the collectors stand at the room's levels (7, 5, 3, 1) and its tanks as full as the room's glass; the neon collector is being upgraded 3 → 4, Module parts craft with two fuel cells waiting, Faster collecting II
    /// is at 58 %, and the player was away 1 H 13 M. Levels over the data's 5 (hydrogen at 7) have stand-in numbers: the data's last step repeated (levels 1-10 are decided, not yet in data).</summary>
    public static partial class LabMenuR5
    {
        [System.Serializable] class GasJ { public string id, name, symbol, color; public int opens; public int[] rate, tank; }
        [System.Serializable] class Cost { public int hydrogen, helium, neon, xenon; }
        [System.Serializable] class RecipeJ { public string id, name; public int minutes, level; public Cost cost; }
        [System.Serializable] class TopicJ { public string id, name, from, after; public int minutes, level, gather; }
        [System.Serializable] class MachineJ { public string id, name; public float timeFactor; public int[] holds; }
        [System.Serializable] class Up { public int[] lode, gas, minutes, level; }
        [System.Serializable] class Places { public float haven, frontier, badlands; }
        [System.Serializable] class TuningJ { public int queue, offlineHours, maxLevel, partsMax; public Up upgrade; public Places places; }
        [System.Serializable] class Wrap<T> { public T[] items; }

        public sealed class Gas
        {
            public string Id, Name, Symbol; public Color32 Colour; public int Level, Amount, Cap, PerHour, Away; public float Fill; public bool StandIn;
            public string FullIn => Amount >= Cap ? "Full" : Time((Cap - Amount) * 3600L / Mathf.Max(1, PerHour));
        }

        public sealed class Job { public string Name; public long Seconds, Left; public float Share => Seconds <= 0 ? 0f : 1f - (float)Left / Seconds; }

        public sealed class Topic { public string Name, State; public bool Running, Done, Locked; }

        /// <summary>Everything a design may say.</summary>
        public sealed class Moment
        {
            public int PlayerLevel = 16; public string Place = "Frontier"; public float PlaceX; public int Gather; public long Lode = 128400;
            public Gas[] Gases;
            public Gas UpGas; public int UpFrom, UpTo, UpGasCost, UpLode, UpNeeds; public long UpSeconds, UpLeft;
            public int NextGas, NextLode, NextNeeds; public long NextSeconds;
            public int Crafter = 2, Rack = 2, Store = 2, Desk = 2, Slots, Cells = 6, CellCap, Parts = 3, PartsMax;
            public List<Job> Queue = new List<Job>();
            public string[] Recipe = new string[2], RecipeCost = new string[2]; public long[] RecipeSeconds = new long[2];
            public string Study; public long StudySeconds, StudyLeft; public int StudyGives, AwayFrom; public List<Topic> Topics = new List<Topic>();
            public long Away = 73 * 60;
            public string Made = "1 module parts, 2 fuel cells";
            public float UpShare => 1f - (float)UpLeft / UpSeconds;
            public float StudyShare => 1f - (float)StudyLeft / StudySeconds;
            public int StudyPercent => Mathf.RoundToInt(StudyShare * 100f);
            public Gas G(string id) { foreach (var g in Gases) if (g.Id == id) return g; return null; }
        }

        static T[] Load<T>(string file) => JsonUtility.FromJson<Wrap<T>>("{\"items\":" + File.ReadAllText(Path.GetFullPath("../data/" + file)) + "}").items;

        /// <summary>The value of a level-indexed list (level 1 = entry 0); past its end the last step's ratio repeats, rounded to tens (a stand-in).</summary>
        static int At(int[] list, int level, out bool standIn)
        {
            standIn = level > list.Length;
            if (!standIn) return list[level - 1];
            double v = list[list.Length - 1], r = (double)list[list.Length - 1] / list[list.Length - 2];
            for (var l = list.Length; l < level; l++) v *= r;
            return (int)System.Math.Round(v / 10.0) * 10;
        }

        static Moment Make(Room room)
        {
            var m = new Moment();
            var tuning = Load<TuningJ>("labtuning.json")[0];
            var machines = Load<MachineJ>("labmachines.json");
            m.PlaceX = tuning.places.frontier;
            var topics = Load<TopicJ>("labresearch.json");
            m.Gather = topics[0].gather;   // Faster collecting I is done
            var gases = Load<GasJ>("labgases.json");
            m.Gases = new Gas[gases.Length];
            for (var i = 0; i < gases.Length; i++)
            {
                var j = gases[i]; var tanks = room.Get("tanks-" + j.id);
                var g = m.Gases[i] = new Gas { Id = j.id, Name = j.name, Symbol = j.symbol, Colour = Palette.Hex(j.color), Level = tanks.level, Fill = tanks.fill };
                g.Cap = At(j.tank, g.Level, out var s1);
                var rate = At(j.rate, g.Level, out var s2);
                g.StandIn = s1 || s2;
                g.Amount = Mathf.RoundToInt(g.Cap * g.Fill);
                g.PerHour = Mathf.RoundToInt(rate * m.PlaceX * (100 + m.Gather) / 100f);
                g.Away = (int)(g.PerHour * m.Away / 3600);
            }
            // the upgrade that runs: the neon collector 3 → 4 (the step to level n is entry n - 2), 47 minutes left
            m.UpGas = m.G("neon"); m.UpFrom = m.UpGas.Level; m.UpTo = m.UpFrom + 1;
            var u = tuning.upgrade; var step = m.UpTo - 2;
            m.UpGasCost = u.gas[step]; m.UpLode = u.lode[step]; m.UpNeeds = u.level[step]; m.UpSeconds = u.minutes[step] * 60L; m.UpLeft = 47 * 60;
            m.NextGas = u.gas[step + 1]; m.NextLode = u.lode[step + 1]; m.NextNeeds = u.level[step + 1]; m.NextSeconds = u.minutes[step + 1] * 60L;
            // the crafter (level 2: × 0.85), the rack (level 2: one more slot), the store (level 2)
            float craftX = Mathf.Pow(machines[0].timeFactor, m.Crafter - 1), deskX = Mathf.Pow(machines[1].timeFactor, m.Desk - 1);
            m.Slots = tuning.queue + (m.Rack - 1); m.CellCap = machines[3].holds[m.Store - 1]; m.PartsMax = tuning.partsMax;
            var recipes = Load<RecipeJ>("labrecipes.json");
            for (var r = 0; r < 2; r++)
            {
                m.Recipe[r] = recipes[r].name; m.RecipeSeconds[r] = (long)System.Math.Round(recipes[r].minutes * 60 * craftX);
                var c = recipes[r].cost; var parts = new List<string>();
                if (c.hydrogen > 0) parts.Add(c.hydrogen + " H2"); if (c.helium > 0) parts.Add(c.helium + " He"); if (c.neon > 0) parts.Add(c.neon + " Ne"); if (c.xenon > 0) parts.Add(c.xenon + " Xe");
                m.RecipeCost[r] = string.Join(" + ", parts);
            }
            m.Queue.Add(new Job { Name = m.Recipe[1], Seconds = m.RecipeSeconds[1], Left = 400 });
            m.Queue.Add(new Job { Name = m.Recipe[0], Seconds = m.RecipeSeconds[0], Left = m.RecipeSeconds[0] });
            m.Queue.Add(new Job { Name = m.Recipe[0], Seconds = m.RecipeSeconds[0], Left = m.RecipeSeconds[0] });
            // research: Faster collecting II at 58 % (the desk at level 2: × 0.8)
            var study = topics[1];
            m.Study = study.name; m.StudyGives = study.gather; m.StudySeconds = (long)System.Math.Round(study.minutes * 60 * deskX);
            m.StudyLeft = (long)System.Math.Round(m.StudySeconds * 0.42 / 60.0) * 60;
            m.AwayFrom = Mathf.RoundToInt((m.StudyShare - (float)m.Away / m.StudySeconds) * 100f);
            foreach (var t in topics)
            {
                var tp = new Topic { Name = t.name };
                if (t.id == topics[0].id) { tp.Done = true; tp.State = "Done"; }
                else if (t.id == study.id) { tp.Running = true; tp.State = Time(m.StudyLeft) + " left"; }
                else if (m.PlayerLevel < t.level) { tp.Locked = true; tp.State = "Needs level " + t.level; }
                else if (!string.IsNullOrEmpty(t.after)) { tp.Locked = true; tp.State = "After " + study.name.Substring(study.name.LastIndexOf(' ') + 1); }
                else if (t.from == "book") { tp.Locked = true; tp.State = "Needs a book"; }
                else if (t.from == "drop") { tp.Locked = true; tp.State = "Needs a drop"; }
                m.Topics.Add(tp);
            }
            return m;
        }

        /// <summary>A time in seconds as LabText writes it: "1 H 20 M", "6 M 40 S", "5 S".</summary>
        public static string Time(long s)
        {
            long h = s / 3600, mi = s % 3600 / 60;
            if (h > 0) return mi == 0 ? h + " H" : h + " H " + mi + " M";
            if (mi > 0) return s % 60 == 0 ? mi + " M" : mi + " M " + s % 60 + " S";
            return s + " S";
        }

        /// <summary>A number with a space between thousands: "40 000".</summary>
        public static string Num(long n) => n.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", " ");
    }
}

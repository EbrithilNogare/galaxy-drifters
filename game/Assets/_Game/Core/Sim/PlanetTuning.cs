using System;
using System.Collections.Generic;
using System.Linq;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>How the ground of a kind of planet is made: bare rock, bands of gas, or the model's own land and sea under a sky.</summary>
    public enum PlanetGround { Rock = 0, Gas = 1, Land = 2 }

    /// <summary>The look of the planets of some models (data/light.json → paint.planets; drawn by Core/View/Resources/Planet.shader): soft pale ground in a dusty haze, almost no relief,
    /// and thin clouds on Earth. A system tints it (data/systems.json tint, mute).</summary>
    public sealed class PlanetTuning
    {
        /// <summary>One colour and its place: on rock 0 is the dark plains and 1 the pale dust, on gas 0 is the south pole and 1 the north pole.</summary>
        public sealed class Stop
        {
            public float At { get; }
            public string Colour { get; }

            public Stop(Fields f) { At = LightTuning.Unit(f, "at"); Colour = LightTuning.Colour(f, "colour"); }
        }

        /// <summary>The thick moving clouds: how much of the sky they fill, how dark their shadow is and how many seconds they take round the planet.</summary>
        public sealed class Sky
        {
            public string Colour { get; }
            public float Cover { get; }
            public float Shadow { get; }

            public Sky(Fields f) { Colour = LightTuning.Colour(f, "colour"); Cover = LightTuning.Unit(f, "cover"); Shadow = LightTuning.Unit(f, "shadow"); }
        }

        /// <summary>The colour of one of the model's materials, and whether it is land (relief, more tone) or sea.</summary>
        public sealed class Patch
        {
            public string Material { get; }
            public string Colour { get; }
            public bool Land { get; }

            public Patch(Fields f) { Material = f.String("material"); Colour = LightTuning.Colour(f, "colour"); Land = f.Bool("land"); }
        }

        /// <summary>The models (or the parts of one) that have this look.</summary>
        public string[] Models { get; }
        public PlanetGround Ground { get; }
        /// <summary>The model's materials that are the planet's ground; any other (rings) keeps its own look.</summary>
        public string[] Materials { get; }
        /// <summary>The materials whose faces are not drawn: the shader draws the clouds.</summary>
        public string[] Hidden { get; }
        /// <summary>The way to the pole with the cap, in the model's own space.</summary>
        public float[] Axis { get; }
        public Stop[] Ramp { get; }
        public Patch[] Patches { get; }
        public float Relief { get; }
        public int Craters { get; }
        /// <summary>The craters' places the shader holds.</summary>
        public const int MostCraters = 12;
        /// <summary>How much of the shadow's light the night side gets.</summary>
        public float Night { get; }
        /// <summary>How far the day reaches past the edge of the light, 0 to 1.</summary>
        public float Dusk { get; }
        /// <summary>How strong the air's rim is; 0: no air.</summary>
        public float Air { get; }
        /// <summary>How misty the planet is, 0 to 1: its colours go toward one pale dust, its clouds are thin and its rim fades into space.</summary>
        public float Haze { get; }
        /// <summary>The seconds clouds or bands take round the planet.</summary>
        public float Turn { get; }
        /// <summary>The pole cap's or the storm's colour (null: none) and where it is along the axis, -1 to 1: the cap's edge, the storm's middle.</summary>
        public string Cap { get; }
        public float CapAt { get; }
        /// <summary>How far the storm reaches to each side, radians.</summary>
        public float Storm { get; }
        public Sky Clouds { get; }

        public PlanetTuning(Fields f)
        {
            Models = f.Strings("models");
            var ground = f.String("ground");
            Ground = ground == "rock" ? PlanetGround.Rock : ground == "gas" ? PlanetGround.Gas : ground == "land" ? PlanetGround.Land : throw f.Bad("ground", $"is \"{ground}\", must be rock, gas or land");
            Axis = PaintTuning.Way(f, "axis");
            Relief = LightTuning.Range(f, "relief", 0f, 4f); Night = LightTuning.Unit(f, "night"); Dusk = LightTuning.Unit(f, "dusk"); Air = LightTuning.Range(f, "air", 0f, 4f); Turn = LightTuning.Range(f, "turn", 10f, 100000f); Haze = LightTuning.Unit(f, "haze");
            Craters = f.Has("craters") ? f.Int("craters") : 0;
            if (Craters < 0 || Craters > MostCraters) throw f.Bad("craters", $"is {Craters}, must be 0 to {MostCraters}");
            if (f.Has("cap")) { Cap = LightTuning.Colour(f, "cap"); CapAt = LightTuning.Range(f, "capAt", -1f, 1f); }
            if (Ground == PlanetGround.Gas) Storm = LightTuning.Range(f, "storm", 0.1f, 3f);
            if (f.Has("clouds")) Clouds = f.Object("clouds", c => new Sky(c));
            Hidden = f.Has("hidden") ? f.Strings("hidden") : Array.Empty<string>();
            if (Ground == PlanetGround.Land)
            {
                Ramp = Array.Empty<Stop>();
                Patches = f.Records("patches", p => new Patch(p));
                Materials = Patches.Select(p => p.Material).ToArray();
                return;
            }
            Patches = Array.Empty<Patch>();
            Materials = f.Strings("materials");
            Ramp = f.Records("ramp", s => new Stop(s));
            if (Ramp.Length < 2) throw f.Bad("ramp", $"has {Ramp.Length} colours, needs two or more");
            for (var i = 1; i < Ramp.Length; i++) if (Ramp[i].At <= Ramp[i - 1].At) throw f.Bad("ramp", $"must go up: {Ramp[i].At} comes after {Ramp[i - 1].At}");
        }

        /// <summary>The look of that model, or null.</summary>
        public static PlanetTuning Of(IEnumerable<PlanetTuning> all, string model) => all.FirstOrDefault(p => Array.IndexOf(p.Models, model) >= 0);
    }
}

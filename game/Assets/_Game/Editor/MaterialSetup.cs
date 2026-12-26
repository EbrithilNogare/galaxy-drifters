using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GD.DebugMenu;
using UnityEditor;
using UnityEngine;

namespace GD.EditorTools
{
    /// <summary>The material family's table and what is made from it: node tools/unity.js run GD.EditorTools.MaterialSetup.Run (DebugMenuSetup, which ProjectSetup runs, calls it). One .mat per row in Art/Materials, a copy of its
    /// shader's defaults with the row's numbers on top (so the table is the only place to change a number: never edit a .mat), and the catalog the viewer's Materials page lists. Safe to run again.
    /// Values: "#rrggbb" or "#rrggbbaa" a colour as typed in the inspector; "r g b" a glow colour above 1 as it is; a number a number.
    /// The shaders (Art/Shaders/Materials) are the rules of the family: docs/design/06-art-style.md → Materials. To remove them: delete Art/Materials, Art/Shaders/Materials, DebugMenu/Material*.cs, this file and its test, and the Materials tab of the viewer.</summary>
    public static class MaterialSetup
    {
        public const string Folder = "Assets/_Game/Art/Materials";
        public const string CatalogPath = "Assets/_Game/DebugMenu/MaterialCatalog.asset";
        public const string ShaderFolder = "Assets/_Game/Art/Shaders/Materials";

        public sealed class Def
        {
            public string Id, Name, Group, Note, Shader;
            public Dictionary<string, string> Props = new();
        }

        static Def D(string id, string name, string group, string note, string shader, string props)
        {
            var d = new Def { Id = id, Name = name, Group = group, Note = note, Shader = "GD/Mat/" + shader };
            foreach (var pair in props.Split(';', System.StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = pair.Split('=');
                d.Props[kv[0].Trim()] = kv[1].Trim();
            }
            return d;
        }

        /// <summary>The family, in list order.</summary>
        public static readonly Def[] Table =
        {
            D("hull_plating", "Hull Plating", "Paint", "light painted plates, seams, rivets, a little chipping", "Panel",
                "_Color=#8b919b;_Under=#9b9ea3;_Scale=1.4;_SeamW=0.04;_Seam=0.6;_Vary=0.12;_Rivet=0.7;_Wear=0.15;_Metal=0.1;_Smooth=0.45;_Bump=1"),
            D("worn_paint", "Worn Paint", "Paint", "red paint chipped to bare steel along the edges", "Panel",
                "_Color=#b5502f;_Under=#9b9ea3;_Scale=1.1;_SeamW=0.035;_Seam=0.5;_Vary=0.14;_Rivet=0.4;_Wear=0.6;_Metal=0.05;_Smooth=0.35;_Bump=1"),
            D("hazard_stripes", "Hazard Stripes", "Paint", "yellow and black warning plates, scuffed", "Panel",
                "_Color=#f0b323;_Stripe=#141416;_Stripes=1;_Under=#9b9ea3;_Scale=1.6;_SeamW=0.04;_Seam=0.4;_Vary=0.04;_Rivet=0.3;_Wear=0.4;_Metal=0.05;_Smooth=0.4;_Bump=1"),
            D("scorched_hull", "Scorched Hull", "Paint", "plates burnt black in patches, chipped at the edges", "Panel",
                "_Color=#7b8088;_Under=#8a8c90;_Scale=1.3;_SeamW=0.04;_Seam=0.6;_Vary=0.12;_Rivet=0.6;_Wear=0.45;_Scorch=0.9;_Metal=0.15;_Smooth=0.4;_Bump=1.2"),

            D("station_plates", "Station Plates", "Paint", "dark station plates, thin seams, few rivets", "Panel",
                "_Color=#2b2e33;_Under=#3a3d42;_Scale=2.5;_SeamW=0.08;_Seam=0.55;_Vary=0.12;_Rivet=0.45;_RivetR=0.08;_Wear=0.2;_Metal=0.1;_Smooth=0.45;_Bump=0.9"),

            D("brushed_steel", "Brushed Steel", "Metal", "fine streaks, the light in the polish", "Metal",
                "_Color=#c9cdd2;_Metal=1;_Smooth=0.78;_Brush=1;_BrushScale=16"),
            D("brass", "Brass", "Metal", "warm yellow metal, lightly brushed", "Metal",
                "_Color=#e0aa45;_Metal=1;_Smooth=0.72;_Brush=0.45;_BrushScale=14"),
            D("chrome", "Chrome", "Metal", "a mirror: shows the light and nothing of its own", "Metal",
                "_Color=#eef1f4;_Metal=1;_Smooth=0.97;_Brush=0"),
            D("oil_slick", "Oil-slick Alloy", "Metal", "dark metal, colour shifts with the angle (alien parts)", "Metal",
                "_Color=#3a3a46;_Metal=1;_Smooth=0.9;_Brush=0.25;_BrushScale=18;_Iri=0.7;_IriScale=1.2"),
            D("heavy_armour", "Heavy Armour", "Metal", "thick dark steel plates, deep seams, big bolts", "Panel",
                "_Color=#555b64;_Under=#7d8187;_Scale=2.2;_SeamW=0.08;_Seam=0.85;_Vary=0.08;_Rivet=1;_RivetR=0.11;_Wear=0.1;_Metal=0.92;_Smooth=0.5;_Bump=2"),

            D("basalt", "Basalt", "Stone", "dark rock, grit and relief", "Rock",
                "_ColorA=#4a4b52;_ColorB=#26272c;_MetalA=0;_MetalB=0;_Smooth=0.1;_Scale=0.9;_Contrast=0.22;_Bump=1.2;_Vein=0"),
            D("rust", "Rust", "Stone", "soft orange corrosion over hard dark steel", "Rock",
                "_ColorA=#9a5324;_ColorB=#3b3d42;_MetalA=0.05;_MetalB=0.85;_Smooth=0.25;_Scale=1.6;_Contrast=0.12;_Bump=0.5;_Vein=0"),
            D("ore_vein", "Ore Vein", "Stone", "dark rock cut by glowing mineral veins", "Rock",
                "_ColorA=#3a3b43;_ColorB=#1d1e24;_MetalA=0;_MetalB=0;_Smooth=0.12;_Scale=0.9;_Contrast=0.22;_Bump=1.2;_Accent=#38d8ff;_Vein=1;_VeinW=0.05;_VeinGlow=3;_VeinMetal=0.5"),
            D("gilded_white", "Gilded White", "Stone", "pure white stone with a few thin golden veins", "Rock",
                "_ColorA=#f3f1ec;_ColorB=#dedbd3;_MetalA=0;_MetalB=0;_Smooth=0.45;_Scale=0.7;_Contrast=0.3;_Bump=0.25;_Accent=#e0aa3c;_Vein=1;_VeinW=0.018;_VeinGlow=0.15;_VeinMetal=1"),
            D("regolith", "Regolith", "Stone", "pale dusty planet soil, grit and small lumps", "Rock",
                "_ColorA=#b99d76;_ColorB=#8a7355;_MetalA=0;_MetalB=0;_Smooth=0.04;_Scale=1.4;_Contrast=0.3;_Bump=1.6;_Vein=0"),
            D("organic_stone", "Organic Stone", "Stone", "grown stone: wandering flutes, lumps, a stain of patina", "Organic", "_Relief=0.9"),

            D("lava", "Lava", "Energy", "cracked crust over molten rock that drifts and pulses", "Lava", ""),
            D("circuitry", "Circuitry", "Energy", "dark plate, winding traces, travelling light", "Circuit", ""),
            D("force_field", "Force Field", "Energy", "shield: pulsing hexagon grid, bright rim", "Glass",
                "_Color=#00000000;_Smooth=0.5;_Refl=0;_Fres=2.2;_Rim=0.05 0.35 0.6;_Hex=1;_HexColor=0.15 0.9 1.4;_HexScale=2;_Speed=1;_SrcBlend=1;_DstBlend=1;_ZWrite=0"),
            D("void", "Void", "Energy", "a black mirror with a sky of its own (the Hush)", "Void", ""),
            D("plasma_beam", "Plasma Beam", "Energy", "streaming energy, brighter in the middle of the tube", "Plasma", "_Cull=2"),

            D("red_lit_dark", "Red-lit Dark", "Lights", "dark body, red lamps that breathe in the surface", "Circuit",
                "_Base=#17171c;_Glow=2.6 0.1 0.06;_Scale=1.5;_Lines=0;_Pads=0.4;_PadSize=1.6;_Density=0.7;_Idle=0.3;_Speed=0.5"),
            D("night_windows", "Night Windows", "Lights", "dark facade, rows of lit windows (stations, cities)", "Windows", ""),

            D("carbon_fibre", "Carbon Fibre", "Weave", "twill weave under a clear coat", "Weave",
                "_ColorA=#1e1e22;_ColorB=#2b2b30;_Sheen=0.02 0.03 0.05;_Scale=16;_Twill=1;_Smooth=0.75;_Gloss=0.55;_Relief=1"),
            D("canvas", "Canvas", "Weave", "coarse matte weave, soft edge sheen (seats, crew gear)", "Weave",
                "_ColorA=#a08c66;_ColorB=#917e5b;_Sheen=0.14 0.11 0.07;_Scale=9;_Twill=0;_Smooth=0.06;_Gloss=0;_Relief=1.3"),
            D("wool", "Wool", "Weave", "wool: soft clumps and fuzz, no shine", "Fluffy", ""),

            D("ice_crystal", "Ice Crystal", "Gem and glass", "every facet its own depth, glints in the sun", "Crystal", ""),
            D("quartz", "Quartz", "Gem and glass", "smoky quartz: facets, milky veils, light in the polish", "Quartz", ""),
            D("cockpit_glass", "Cockpit Glass", "Gem and glass", "dark tinted glass, clear in the middle, bright edge", "Glass",
                "_Color=#1c3a5240;_Smooth=0.95;_Refl=1;_Fres=3;_Rim=0 0 0;_Hex=0;_SrcBlend=5;_DstBlend=10;_ZWrite=0"),

            D("toon_bands", "Toon Bands", "Stylised", "flat light bands, a highlight and a rim; plain colour", "Toon", ""),

            // ore rocks (art/ores.py): a model's material of the same name becomes this one (LookSetup.Materials); one ore each, in its colour
            D("ore_lava", "Molten Iron", "Ore", "Iron: a black crust over red-hot metal that slowly moves", "Lava", "_Crust=#17151a;_Hot=1.750 0.132 0.005;_Core=2.402 0.774 0.425;_Scale=0.9;_Width=0.18;_Pools=0.5;_Speed=0.4"),
            D("ore_copper", "Native Copper", "Ore", "bare copper, grown like a tree", "Metal", "_Color=#c9794a;_Metal=0.85;_Smooth=0.7;_Brush=0.3;_BrushScale=8;_Iri=0;_IriScale=1.3"),
            D("ore_comb", "Comb Rim", "Ore", "the dull gold rims of Aurelite's cells", "Metal", "_Color=#6e5a34;_Metal=0.85;_Smooth=0.4;_Brush=0.2;_BrushScale=8;_Iri=0;_IriScale=1.3"),
            D("ore_ice", "Blue Ice", "Ore", "Cryonite: frosted ice, every facet its own depth", "Crystal", "_Light=#53acfb;_Deep=#034075;_Glint=0.483 0.979 1.559;_Facets=2;_Frost=0.75"),
            D("ore_glass", "Fire Glass", "Ore", "Pyrax: black volcanic glass with green sparks in it", "Void", "_Body=#080c06;_Star=0.996 2.379 0.355;_Nebula=0.115 0.694 0.000;_Rim=0.196 1.190 0.000;_Density=0.25;_Speed=1"),
            D("ore_void", "Void Glass", "Ore", "Voidglass: black glass with stars in it", "Void", "_Body=#0a0612;_Star=1.549 0.554 2.379;_Nebula=0.359 0.004 0.885;_Rim=0.599 0.007 1.474;_Density=0.25;_Speed=1"),
            D("ore_quartz", "Rose Quartz", "Ore", "pink crystal leaves, every facet its own depth", "Crystal", "_Light=#ff9bd8;_Deep=#a02a72;_Glint=1.559 0.640 1.200;_Facets=1.4;_Frost=0.6"),
            D("ore_rutile", "Rutile", "Ore", "Titanium: bright pale metal blades", "Metal", "_Color=#dfe6ee;_Metal=0.9;_Smooth=0.8;_Brush=0.6;_BrushScale=9;_Iri=0;_IriScale=1.3"),
            D("ore_core", "Nexium Core", "Ore", "the light that holds a Nexium rock together", "Plasma", "_Inner=0.191 1.800 0.466;_Outer=0.001 0.725 0.056;_Scale=1.3;_Speed=1.2;_Core=0.8;_SrcBlend=1;_DstBlend=0;_ZWrite=1"),
        };

        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Game/Art", "Materials");
            var wanted = new HashSet<string>();
            foreach (var d in Table) { Make(d); wanted.Add(d.Id); }
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { Folder }))   // a row that is gone takes its material with it
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (!wanted.Contains(Path.GetFileNameWithoutExtension(p))) AssetDatabase.DeleteAsset(p);
            }
            AssetDatabase.SaveAssets();
            WriteCatalog();
            Debug.Log($"MaterialSetup: {Table.Length} materials");
        }

        /// <summary>The family's material for a model's material of that name, or null.</summary>
        public static Material Of(string id) => !Table.Any(d => d.Id == id) ? null
            : AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/{id}.mat") is { } m && m ? m : throw new System.InvalidOperationException($"MaterialSetup: {id} is in the table but not made: run MaterialSetup.Run first");

        public static string PathOf(Def d) => $"{Folder}/{d.Id}.mat";

        static void Make(Def d)
        {
            var shader = Shader.Find(d.Shader);
            if (!shader) throw new System.InvalidOperationException($"MaterialSetup: no shader {d.Shader}");
            var path = PathOf(d);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(shader) { name = d.Id }; AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            var fresh = new Material(shader);
            m.CopyPropertiesFromMaterial(fresh);   // the shader's own defaults first: the row is the whole truth
            m.renderQueue = d.Props.TryGetValue("_ZWrite", out var solid) && solid == "1" ? 2000 : fresh.renderQueue;   // a glow drawn solid sorts with the solid things
            Object.DestroyImmediate(fresh);
            foreach (var (key, value) in d.Props)
            {
                if (!m.HasProperty(key)) throw new System.InvalidOperationException($"MaterialSetup: {d.Id}: {d.Shader} has no property {key}");
                if (value.StartsWith("#", System.StringComparison.Ordinal)) m.SetColor(key, Hex(value));
                else if (value.Contains(' ')) { var v = value.Split(' '); m.SetColor(key, new Color(F(v[0]), F(v[1]), F(v[2]), 1f)); }
                else m.SetFloat(key, F(value));
            }
            EditorUtility.SetDirty(m);
        }

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        static Color Hex(string h)
        {
            if (!ColorUtility.TryParseHtmlString(h, out var c)) throw new System.InvalidOperationException("MaterialSetup: bad colour " + h);
            return c;
        }

        public static void WriteCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<MaterialCatalog>(CatalogPath);
            if (!catalog)
            {
                catalog = ScriptableObject.CreateInstance<MaterialCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.entries = Table.Select(d => new MaterialCatalog.Entry { group = d.Group, name = d.Name, note = d.Note, material = AssetDatabase.LoadAssetAtPath<Material>(PathOf(d)) }).ToArray();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }
    }
}

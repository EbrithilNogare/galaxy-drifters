namespace GD.Features.Map.View
{
    /// <summary>The words of the map in the game's voice (docs/design/09-world.md → Voice): short, plain, never a spoiler. What the data calls a thing, said to the player.</summary>
    static class MapText
    {
        public static string Kind(string kind) => kind switch
        {
            "hole" => "Black hole",
            "core" => "Core system",
            "border" => "Border system",
            "wild" => "Wild space",
            "domain" => "Alien home",
            "shared" => "Shared system",
            "battlefield" => "Battlefield",
            "dark" => "Dark system",
            "built" => "Built system",
            _ => kind,
        };

        public static string Owner(string own) => own switch
        {
            "people" => "Earth's people",
            "nobody" => "Nobody",
            _ => char.ToUpperInvariant(own[0]) + own.Substring(1),
        };

        /// <summary>What a system's rule does to you (data/gdd-data.js universe.rules), in a sentence.</summary>
        public static string Rule(string rule) => rule switch
        {
            "radiation" => "Radiation eats your shield. The hull is safe.",
            "dark" => "Dark: you see little, and so do they.",
            "heat" => "Heat: your engines run slower here.",
            _ => "",
        };

        public static string Shape(string shape) => shape switch
        {
            "spiral" => "Spiral galaxy",
            "barred" => "Barred galaxy",
            "irregular" => "Irregular galaxy",
            "ring" => "Ring galaxy",
            _ => shape,
        };

        /// <summary>How hard the enemies are in a galaxy, from data/galaxies.json enemies (a multiplier of their health and damage).</summary>
        public static string Danger(float enemies) => enemies <= 0.5f ? "Quiet" : enemies <= 1.5f ? "Rough" : enemies <= 4f ? "Deadly" : "Worse than deadly";
    }
}

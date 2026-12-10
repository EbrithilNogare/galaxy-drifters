// Every dotnet test runs with a culture that writes 1.5 as "1,5", so text that depends on the machine's culture fails on every machine,
// GitHub's included, not only on a Czech one. Saves, data and messages must read and write the same everywhere.
[assembly: NUnit.Framework.SetCulture("cs-CZ")]

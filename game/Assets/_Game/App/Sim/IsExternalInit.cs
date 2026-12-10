namespace System.Runtime.CompilerServices
{
    /// <summary>Lets C# 9 records compile on netstandard2.1 (Unity's profile and ours). Each assembly with records needs its own:
    /// the one in GD.Data is internal.</summary>
    static class IsExternalInit { }
}

namespace System.Runtime.CompilerServices
{
    /// <summary>Lets C# 9 `init` members compile on netstandard2.1 (Unity's profile and ours). Each assembly that uses them needs its own.</summary>
    static class IsExternalInit { }
}

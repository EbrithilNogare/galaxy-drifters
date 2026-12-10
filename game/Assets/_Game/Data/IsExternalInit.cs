namespace System.Runtime.CompilerServices
{
    /// <summary>Lets C# 9 records compile on netstandard2.1 (Unity's profile and ours), which lacks this marker type.</summary>
    static class IsExternalInit { }
}

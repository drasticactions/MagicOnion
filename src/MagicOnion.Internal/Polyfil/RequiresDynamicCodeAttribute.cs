#if !NET7_0_OR_GREATER
namespace System.Diagnostics.CodeAnalysis;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Constructor | AttributeTargets.Class, Inherited = false)]
internal class RequiresDynamicCodeAttribute : Attribute
{
    public string Message { get; }
    public string? Url { get; set; }

    public RequiresDynamicCodeAttribute(string message)
    {
        Message = message;
    }
}
#endif

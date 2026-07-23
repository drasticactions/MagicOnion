namespace MagicOnion.Server;

/// <summary>
/// Marker attribute for generating service method providers on the server.
/// The source generator scans the specified assemblies for Service/StreamingHub implementations and generates
/// method binders and StreamingHub receiver proxies that do not require runtime code generation.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public class MagicOnionServerGenerationAttribute : Attribute
{
    /// <summary>
    /// Gets or sets whether to disable automatically calling `Register` during start-up.
    /// </summary>
    public bool DisableAutoRegistration { get; set; }

    /// <summary>
    /// Gets or set the serializer used for message serialization. The default value is <see cref="GenerateSerializerType.MessagePack"/>.
    /// </summary>
    public GenerateSerializerType Serializer { get; set; } = GenerateSerializerType.MessagePack;

    public string GenerateFileHintNamePrefix { get; set; } = string.Empty;

    public Type[] TypesContainedInTargetAssembly { get; }

    /// <param name="typesContainedInTargetAssembly">Types contained in the scan target assembly. If no types are specified, the assembly containing the attributed class is scanned.</param>
    public MagicOnionServerGenerationAttribute(params Type[] typesContainedInTargetAssembly)
    {
        TypesContainedInTargetAssembly = typesContainedInTargetAssembly;
    }

    // This enum must be mirror of `SerializerType` (MagicOnion.Client.SourceGenerator)
    public enum GenerateSerializerType
    {
        MessagePack = 0,
        MemoryPack = 1,
    }
}

/// <summary>
/// Specifies the options for generating server-side method providers of MagicOnion.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class MagicOnionServerGenerationOptionAttribute : Attribute
{
    /// <summary>
    /// Gets or sets the key of the option.
    /// </summary>
    public string Key { get; set; }

    /// <summary>
    /// Gets or sets the value of the option.
    /// </summary>
    public object? Value { get; set; }

    public MagicOnionServerGenerationOptionAttribute(string key, object? value)
    {
        Key = key;
        Value = value;
    }
}

using System.Diagnostics.CodeAnalysis;

namespace MagicOnion.Server.Internal;

internal static class MagicOnionDynamicallyAccessedMemberTypes
{
    // MagicOnion inspects service/hub implementation types at runtime:
    // - Public/NonPublic methods and Interfaces: MethodHandlerMetadataFactory (GetMethods, GetInterfaces, GetInterfaceMap)
    // - Public constructors: instantiation of the service by the gRPC service activator
    public const DynamicallyAccessedMemberTypes ServiceImplementation =
        DynamicallyAccessedMemberTypes.PublicConstructors |
        DynamicallyAccessedMemberTypes.PublicMethods |
        DynamicallyAccessedMemberTypes.NonPublicMethods |
        DynamicallyAccessedMemberTypes.Interfaces;
}

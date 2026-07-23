using System.Diagnostics.CodeAnalysis;

namespace MagicOnion.Server.Internal;

internal static class MagicOnionDynamicallyAccessedMemberTypes
{
    public const DynamicallyAccessedMemberTypes ServiceImplementation =
        DynamicallyAccessedMemberTypes.PublicConstructors |
        DynamicallyAccessedMemberTypes.PublicMethods |
        DynamicallyAccessedMemberTypes.NonPublicMethods |
        DynamicallyAccessedMemberTypes.Interfaces;

    public const DynamicallyAccessedMemberTypes GrpcServiceAccessibility =
        DynamicallyAccessedMemberTypes.PublicConstructors |
        DynamicallyAccessedMemberTypes.PublicMethods |
        DynamicallyAccessedMemberTypes.NonPublicMethods;
}

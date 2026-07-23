using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using MagicOnion.Server.Internal;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace MagicOnion.Server.Binder;

public interface IMagicOnionGrpcMethodProvider
{
    void MapAllSupportedServiceTypes(MagicOnionGrpcServiceMappingContext context);

    IReadOnlyList<IMagicOnionGrpcMethod> GetGrpcMethods<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService>() where TService : class;

    IReadOnlyList<IMagicOnionStreamingHubMethod> GetStreamingHubMethods<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService>() where TService : class;
}

public class MagicOnionGrpcServiceMappingContext(IEndpointRouteBuilder builder) : IEndpointConventionBuilder
{
    readonly List<MagicOnionServiceEndpointConventionBuilder> innerBuilders = new();
    readonly HashSet<Type> mappedTypes = new();

    public void Map<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] T>()
        where T : class, IServiceMarker
    {
        if (!mappedTypes.Add(typeof(T))) return;

        innerBuilders.Add(new MagicOnionServiceEndpointConventionBuilder(builder.MapGrpcService<T>()));
    }

    [RequiresUnreferencedCode("This method uses reflection to map the service type at runtime and is incompatible with trimming. Use 'Map<T>' instead.")]
    [RequiresDynamicCode("This method may require dynamic code generation to map the service type at runtime. Use 'Map<T>' instead.")]
    public void Map(Type t)
    {
        VerifyServiceType(t);

        if (!mappedTypes.Add(t)) return;

        var methodMapGrpcServiceOfT = typeof(GrpcEndpointRouteBuilderExtensions)
            .GetMethod(nameof(GrpcEndpointRouteBuilderExtensions.MapGrpcService), BindingFlags.Static | BindingFlags.Public, [typeof(IEndpointRouteBuilder)])!;

        innerBuilders.Add(new MagicOnionServiceEndpointConventionBuilder(
            (GrpcServiceEndpointConventionBuilder)methodMapGrpcServiceOfT.MakeGenericMethod(t).Invoke(null, [builder])!));
    }

    static void VerifyServiceType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] Type type)
    {
        if (!typeof(IServiceMarker).IsAssignableFrom(type))
        {
            throw new InvalidOperationException($"Type '{type.FullName}' is not marked as MagicOnion service or hub.");
        }
        if (!type.GetInterfaces().Any(x => x.IsGenericType && (x.GetGenericTypeDefinition() == typeof(IService<>) || x.GetGenericTypeDefinition() == typeof(IStreamingHub<,>))))
        {
            throw new InvalidOperationException($"Type '{type.FullName}' has no implementation for Service or StreamingHub");
        }
        if (type.IsAbstract)
        {
            throw new InvalidOperationException($"Type '{type.FullName}' is abstract. A service type must be non-abstract class.");
        }
        if (type.IsInterface)
        {
            throw new InvalidOperationException($"Type '{type.FullName}' is interface. A service type must be class.");
        }
        if (type.IsGenericType && type.IsGenericTypeDefinition)
        {
            throw new InvalidOperationException($"Type '{type.FullName}' is generic type definition. A service type must be plain or constructed-generic class.");
        }
    }

    void IEndpointConventionBuilder.Add(Action<EndpointBuilder> convention)
    {
        foreach (var innerBuilder in innerBuilders)
        {
            innerBuilder.Add(convention);
        }
    }
}

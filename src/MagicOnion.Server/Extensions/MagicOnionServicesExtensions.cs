using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using Cysharp.Runtime.Multicast;
using Cysharp.Runtime.Multicast.InMemory;
using Cysharp.Runtime.Multicast.Remoting;
using Grpc.AspNetCore.Server.Model;
using MagicOnion.Server;
using MagicOnion.Server.Binder;
using MagicOnion.Server.Binder.Internal;
using MagicOnion.Server.Diagnostics;
using MagicOnion.Server.Hubs.Internal;
using MagicOnion.Server.Internal;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

public static class MagicOnionServicesExtensions
{
    public static IMagicOnionServerBuilder AddMagicOnion(this IServiceCollection services, Action<MagicOnionOptions>? configureOptions = null)
        => services.AddMagicOnionCore(configureOptions);

    [Obsolete("Use MapMagicOnionService(Assembly[]) instead.", error: true)]
    public static IMagicOnionServerBuilder AddMagicOnion(this IServiceCollection services, Assembly[] searchAssemblies, Action<MagicOnionOptions>? configureOptions = null)
        => throw new NotSupportedException();

    [Obsolete("Use MapMagicOnionService(Type[]) instead.", error: true)]
    public static IMagicOnionServerBuilder AddMagicOnion(this IServiceCollection services, IEnumerable<Type> searchTypes, Action<MagicOnionOptions>? configureOptions = null)
        => throw new NotSupportedException();

    // NOTE: `internal` is required for unit tests.
    internal static IMagicOnionServerBuilder AddMagicOnionCore(this IServiceCollection services, Action<MagicOnionOptions>? configureOptions = null)
    {
        // Return if the services are already registered.
        if (services.Any(x => x.ServiceType == typeof(MagicOnionServiceMarker)))
        {
            return new MagicOnionServerBuilder(services);
        }

        var configName = Options.Options.DefaultName;

        // Required services (ASP.NET Core, gRPC)
        services.AddLogging();
        services.AddGrpc();
        services.AddMetrics();

        // MagicOnion: Core services
        services.AddSingleton<MagicOnionServiceMarker>();
        services.AddSingleton(typeof(StreamingHubRegistry<>));
        services.AddSingleton(typeof(IServiceMethodProvider<>), typeof(MagicOnionGrpcServiceMethodProvider<>));
        if (RuntimeFeature.IsDynamicCodeSupported)
        {
            AddDynamicMagicOnionMethodProvider(services);
        }
        foreach (var methodProvider in MagicOnionGeneratedServiceRegistry.GetRegisteredMethodProviders())
        {
            services.AddSingleton<IMagicOnionGrpcMethodProvider>(methodProvider);
        }

        // MagicOnion: Metrics
        services.TryAddSingleton<MagicOnionMetrics>();

        // MagicOnion: Options
        services.AddOptions<MagicOnionOptions>(configName)
            .Configure<IConfiguration>((o, configuration) =>
            {
                configuration.GetSection(string.IsNullOrWhiteSpace(configName) ? "MagicOnion" : configName).Bind(o);
                configureOptions?.Invoke(o);
            });

        // Add: Multicaster
        var generatedProxyFactories = MagicOnionGeneratedServiceRegistry.GetRegisteredProxyFactories();
        if (RuntimeFeature.IsDynamicCodeSupported && generatedProxyFactories.Length == 0)
        {
            services.TryAddSingleton<IInMemoryProxyFactory>(DynamicInMemoryProxyFactory.Instance);
            services.TryAddSingleton<IRemoteProxyFactory>(DynamicRemoteProxyFactory.Instance);
        }
        else
        {
            IInMemoryProxyFactory? fallbackInMemoryProxyFactory = null;
            IRemoteProxyFactory? fallbackRemoteProxyFactory = null;
            if (RuntimeFeature.IsDynamicCodeSupported)
            {
                fallbackInMemoryProxyFactory = DynamicInMemoryProxyFactory.Instance;
                fallbackRemoteProxyFactory = DynamicRemoteProxyFactory.Instance;
            }
            services.TryAddSingleton<IInMemoryProxyFactory>(new MagicOnionGeneratedInMemoryProxyFactory(generatedProxyFactories, fallbackInMemoryProxyFactory));
            services.TryAddSingleton<IRemoteProxyFactory>(new MagicOnionGeneratedRemoteProxyFactory(generatedProxyFactories, fallbackRemoteProxyFactory));
        }
        services.TryAddSingleton<IRemoteSerializer, MagicOnionRemoteSerializer>();
        services.TryAddSingleton<IMulticastGroupProvider, RemoteGroupProvider>();
        services.TryAddSingleton<MagicOnionManagedGroupProvider>();
        services.TryAddTransient<IRemoteClientResultPendingTaskRegistry>( // We need to create the instance per request.
            sp => new RemoteClientResultPendingTaskRegistry(
                sp.GetRequiredService<IOptions<MagicOnionOptions>>().Value.ClientResultsDefaultTimeout));

        return new MagicOnionServerBuilder(services);
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "The dynamic method provider is only registered when RuntimeFeature.IsDynamicCodeSupported is true.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "The dynamic method provider is only registered when RuntimeFeature.IsDynamicCodeSupported is true.")]
    static void AddDynamicMagicOnionMethodProvider(IServiceCollection services)
    {
        services.TryAddSingleton<IMagicOnionGrpcMethodProvider, DynamicMagicOnionMethodProvider>();
    }
}

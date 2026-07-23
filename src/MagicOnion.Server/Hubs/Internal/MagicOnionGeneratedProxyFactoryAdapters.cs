using System.Collections.Immutable;
using Cysharp.Runtime.Multicast.InMemory;
using Cysharp.Runtime.Multicast.Remoting;
using MagicOnion.Server.Binder;

namespace MagicOnion.Server.Hubs.Internal;

internal sealed class MagicOnionGeneratedRemoteProxyFactory(IMagicOnionGeneratedProxyFactory[] factories, IRemoteProxyFactory? fallback) : IRemoteProxyFactory
{
    public T Create<T>(IRemoteReceiverWriter receiver, IRemoteSerializer serializer)
    {
        foreach (var factory in factories)
        {
            if (factory.TryCreateRemoteProxy<T>(receiver, serializer, out var proxy))
            {
                return proxy;
            }
        }

        if (fallback is not null)
        {
            return fallback.Create<T>(receiver, serializer);
        }

        throw new InvalidOperationException(
            $"A source-generated receiver proxy for '{typeof(T).FullName}' is not registered and the dynamic proxy factory is not available on this runtime. " +
            "Ensure the receiver interface is included in the assemblies scanned by [MagicOnionServerGeneration].");
    }
}

internal sealed class MagicOnionGeneratedInMemoryProxyFactory(IMagicOnionGeneratedProxyFactory[] factories, IInMemoryProxyFactory? fallback) : IInMemoryProxyFactory
{
    public T Create<TKey, T>(IReceiverHolder<TKey, T> receivers, ImmutableArray<TKey> excludes, ImmutableArray<TKey>? targets)
        where TKey : IEquatable<TKey>
    {
        foreach (var factory in factories)
        {
            if (factory.TryCreateInMemoryProxy(receivers, excludes, targets, out T? proxy))
            {
                return proxy;
            }
        }

        if (fallback is not null)
        {
            return fallback.Create(receivers, excludes, targets);
        }

        throw new InvalidOperationException(
            $"A source-generated receiver proxy for '{typeof(T).FullName}' is not registered and the dynamic proxy factory is not available on this runtime. " +
            "Ensure the receiver interface is included in the assemblies scanned by [MagicOnionServerGeneration].");
    }
}

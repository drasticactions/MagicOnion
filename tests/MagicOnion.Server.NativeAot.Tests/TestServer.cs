using Grpc.Net.Client;
using MagicOnion.Serialization;
using MagicOnion.Serialization.MessagePack;
using MessagePack.Resolvers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MagicOnion.Server.NativeAot.Tests;

public static class TestServer
{
    static readonly Lazy<Task<string>> LazyServerAddress = new(StartServerAsync, LazyThreadSafetyMode.ExecutionAndPublication);

    public static IMagicOnionSerializerProvider SerializerProvider { get; } = CreateSerializerProvider();

    static IMagicOnionSerializerProvider CreateSerializerProvider()
    {
        var resolver = CompositeResolver.Create(
            MagicOnionServerGeneratedInitializer.Resolver,
            MagicOnionClientGeneratedInitializer.Resolver,
            MessagePack.GeneratedMessagePackResolver.Instance,
            StandardResolver.Instance);
        return MessagePackMagicOnionSerializerProvider.Default.WithOptions(MessagePackSerializerOptions.Standard.WithResolver(resolver));
    }

    static async Task<string> StartServerAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddMagicOnion(options =>
        {
            options.MessageSerializer = SerializerProvider;
        });
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Listen(System.Net.IPAddress.Loopback, 0, listenOptions => listenOptions.Protocols = HttpProtocols.Http2);
        });

        var app = builder.Build();
        app.MapMagicOnionService();
        await app.StartAsync();

        return app.Urls.First();
    }

    public static async Task<GrpcChannel> CreateChannelAsync()
        => GrpcChannel.ForAddress(await LazyServerAddress.Value);
}

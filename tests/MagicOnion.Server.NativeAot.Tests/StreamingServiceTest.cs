using MagicOnion.Client;

namespace MagicOnion.Server.NativeAot.Tests;

public sealed class StreamingServiceTest
{
    static async Task<IAotStreamingService> CreateClientAsync()
        => MagicOnionClient.Create<IAotStreamingService>(await TestServer.CreateChannelAsync(), TestServer.SerializerProvider);

    [Test]
    public async Task ClientStreaming()
    {
        var client = await CreateClientAsync();

        var streaming = await client.SumAsync();
        await streaming.RequestStream.WriteAsync(1);
        await streaming.RequestStream.WriteAsync(2);
        await streaming.RequestStream.WriteAsync(3);
        await streaming.RequestStream.CompleteAsync();

        var result = await streaming.ResponseAsync.WaitAsync(TimeSpan.FromSeconds(10));
        await Assert.That(result).IsEqualTo(6);
    }

    [Test]
    public async Task ServerStreaming()
    {
        var client = await CreateClientAsync();

        var streaming = await client.CountdownAsync(3);
        var results = new List<int>();
        await foreach (var value in streaming.ResponseStream.ReadAllAsync())
        {
            results.Add(value);
        }

        await Assert.That(string.Join(",", results)).IsEqualTo("3,2,1,0");
    }

    [Test]
    public async Task DuplexStreaming()
    {
        var client = await CreateClientAsync();

        var streaming = await client.DoubleAsync();
        var results = new List<int>();
        var readTask = Task.Run(async () =>
        {
            await foreach (var value in streaming.ResponseStream.ReadAllAsync())
            {
                results.Add(value);
            }
        });

        await streaming.RequestStream.WriteAsync(1);
        await streaming.RequestStream.WriteAsync(2);
        await streaming.RequestStream.CompleteAsync();
        await readTask.WaitAsync(TimeSpan.FromSeconds(10));

        await Assert.That(string.Join(",", results)).IsEqualTo("2,4");
    }
}

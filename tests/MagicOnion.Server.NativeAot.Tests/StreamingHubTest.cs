using System.Threading.Channels;
using MagicOnion.Client;

namespace MagicOnion.Server.NativeAot.Tests;

public sealed class StreamingHubTest
{
    sealed class Receiver : IAotTestHubReceiver
    {
        public Channel<(string UserName, string Message)> Messages { get; } = Channel.CreateUnbounded<(string, string)>();

        public void OnMessage(string userName, string message)
            => Messages.Writer.TryWrite((userName, message));

        public Task<int> OnAskAsync(int value, CancellationToken cancellationToken)
            => Task.FromResult(value * 2);
    }

    static async Task<(IAotTestHub Hub, Receiver Receiver)> ConnectAsync()
    {
        var receiver = new Receiver();
        var hub = await StreamingHubClient.ConnectAsync<IAotTestHub, IAotTestHubReceiver>(
            await TestServer.CreateChannelAsync(),
            receiver,
            serializerProvider: TestServer.SerializerProvider);
        return (hub, receiver);
    }

    [Test]
    public async Task HubMethod_With_Response()
    {
        var (hub, _) = await ConnectAsync();
        var result = await hub.EchoAsync("Hello!").WaitAsync(TimeSpan.FromSeconds(10));
        await Assert.That(result).IsEqualTo("Hello!");
        await hub.DisposeAsync();
    }

    [Test]
    public async Task HubMethod_ValueTask_With_Response_ManyParameters()
    {
        var (hub, _) = await ConnectAsync();
        var result = await hub.AddAsync(12345, 67890).AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        await Assert.That(result).IsEqualTo(80235);
        await hub.DisposeAsync();
    }

    [Test]
    public async Task HubMethod_NoParameter_NoResponse()
    {
        var (hub, _) = await ConnectAsync();
        await hub.NoArgAsync().WaitAsync(TimeSpan.FromSeconds(10));
        await hub.DisposeAsync();
    }

    [Test]
    public async Task Broadcast_To_Group()
    {
        var (hub1, receiver1) = await ConnectAsync();
        var (hub2, receiver2) = await ConnectAsync();

        var roomName = $"Room-{Guid.NewGuid():N}";
        await hub1.JoinAsync(roomName, "Alice");
        await hub2.JoinAsync(roomName, "Bob");

        await hub1.SendMessageAsync("Hello, everyone!");

        var received1 = await receiver1.Messages.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        var received2 = await receiver2.Messages.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));

        await Assert.That(received1).IsEqualTo(("Alice", "Hello, everyone!"));
        await Assert.That(received2).IsEqualTo(("Alice", "Hello, everyone!"));

        await hub1.DisposeAsync();
        await hub2.DisposeAsync();
    }

    [Test]
    public async Task ClientResult()
    {
        var (hub, _) = await ConnectAsync();
        var result = await hub.AskClientAsync(12345).WaitAsync(TimeSpan.FromSeconds(10));
        await Assert.That(result).IsEqualTo(24690);
        await hub.DisposeAsync();
    }
}

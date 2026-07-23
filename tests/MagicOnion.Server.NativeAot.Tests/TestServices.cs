using Cysharp.Runtime.Multicast;
using MagicOnion.Server;
using MagicOnion.Server.Hubs;

namespace MagicOnion.Server.NativeAot.Tests;

public class AotUnaryService : ServiceBase<IAotUnaryService>, IAotUnaryService
{
    public UnaryResult<int> AddAsync(int x, int y)
        => UnaryResult.FromResult(x + y);

    public UnaryResult<string> EchoAsync(string message)
        => UnaryResult.FromResult(message);

    public UnaryResult<string> ConcatAsync(string a, string b, int count)
        => UnaryResult.FromResult(string.Join(",", Enumerable.Repeat(a + b, count)));

    public UnaryResult<int> NoParameterAsync()
        => UnaryResult.FromResult(12345);

    public UnaryResult FireAndForgetAsync(int value)
        => default;

    public UnaryResult<MyResponseObject> ComplexAsync(MyRequestObject request)
        => UnaryResult.FromResult(new MyResponseObject($"{request.Name} ({request.Age})"));

    public UnaryResult<MyEnumValue> EnumAsync(MyEnumValue value)
        => UnaryResult.FromResult(value);
}

public class AotStreamingService : ServiceBase<IAotStreamingService>, IAotStreamingService
{
    public async Task<ClientStreamingResult<int, int>> SumAsync()
    {
        var ctx = GetClientStreamingContext<int, int>();

        var sum = 0;
        await foreach (var item in ctx.ReadAllAsync())
        {
            sum += item;
        }

        return ctx.Result(sum);
    }

    public async Task<ServerStreamingResult<int>> CountdownAsync(int from)
    {
        var ctx = GetServerStreamingContext<int>();

        for (var i = from; i >= 0; i--)
        {
            await ctx.WriteAsync(i);
        }

        return ctx.Result();
    }

    public async Task<DuplexStreamingResult<int, int>> DoubleAsync()
    {
        var ctx = GetDuplexStreamingContext<int, int>();

        await foreach (var item in ctx.ReadAllAsync())
        {
            await ctx.WriteAsync(item * 2);
        }

        return ctx.Result();
    }
}

public class AotTestHub : StreamingHubBase<IAotTestHub, IAotTestHubReceiver>, IAotTestHub
{
    IGroup<IAotTestHubReceiver>? room;
    string userName = string.Empty;

    public async Task JoinAsync(string roomName, string userName)
    {
        this.userName = userName;
        this.room = await Group.AddAsync(roomName);
    }

    public Task<string> EchoAsync(string message)
        => Task.FromResult(message);

    public Task SendMessageAsync(string message)
    {
        room?.All.OnMessage(userName, message);
        return Task.CompletedTask;
    }

    public ValueTask<int> AddAsync(int x, int y)
        => new(x + y);

    public Task NoArgAsync()
        => Task.CompletedTask;

    public async Task<int> AskClientAsync(int value)
        => await Client.OnAskAsync(value, default);
}

using MagicOnion;

namespace MagicOnion.Server.NativeAot.Tests;

public interface IAotUnaryService : IService<IAotUnaryService>
{
    UnaryResult<int> AddAsync(int x, int y);
    UnaryResult<string> EchoAsync(string message);
    UnaryResult<string> ConcatAsync(string a, string b, int count);
    UnaryResult<int> NoParameterAsync();
    UnaryResult FireAndForgetAsync(int value);
    UnaryResult<MyResponseObject> ComplexAsync(MyRequestObject request);
    UnaryResult<MyEnumValue> EnumAsync(MyEnumValue value);
}

public interface IAotStreamingService : IService<IAotStreamingService>
{
    Task<ClientStreamingResult<int, int>> SumAsync();
    Task<ServerStreamingResult<int>> CountdownAsync(int from);
    Task<DuplexStreamingResult<int, int>> DoubleAsync();
}

public interface IAotTestHub : IStreamingHub<IAotTestHub, IAotTestHubReceiver>
{
    Task JoinAsync(string roomName, string userName);
    Task<string> EchoAsync(string message);
    Task SendMessageAsync(string message);
    ValueTask<int> AddAsync(int x, int y);
    Task NoArgAsync();
    Task<int> AskClientAsync(int value);
}

public interface IAotTestHubReceiver
{
    void OnMessage(string userName, string message);
    Task<int> OnAskAsync(int value, CancellationToken cancellationToken);
}

public enum MyEnumValue
{
    A,
    B,
    C,
}

[MessagePackObject]
public record MyRequestObject([property: Key(0)] string Name, [property: Key(1)] int Age);

[MessagePackObject]
public record MyResponseObject([property: Key(0)] string Message);

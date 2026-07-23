namespace MagicOnion.Server.SourceGenerator.Tests;

public class GenerateServerTest
{
    [Fact]
    public async Task Services()
    {
        var source = """
        using System;
        using System.Collections.Generic;
        using System.Threading.Tasks;
        using MagicOnion;
        using MagicOnion.Server;
        using MessagePack;

        namespace MyApplication1;

        public interface IGreeterService : IService<IGreeterService>
        {
            UnaryResult<string> HelloAsync(string name, int age);
            UnaryResult<int> AddAsync(int x, int y);
            UnaryResult<string> EchoAsync(string message);
            UnaryResult<int> NoParameterAsync();
            UnaryResult PingAsync();
            UnaryResult NotifyAsync(string message);
        }

        public class GreeterService : ServiceBase<IGreeterService>, IGreeterService
        {
            public UnaryResult<string> HelloAsync(string name, int age) => UnaryResult.FromResult($"Hello {name} ({age})!");
            public UnaryResult<int> AddAsync(int x, int y) => UnaryResult.FromResult(x + y);
            public UnaryResult<string> EchoAsync(string message) => UnaryResult.FromResult(message);
            public UnaryResult<int> NoParameterAsync() => UnaryResult.FromResult(0);
            public UnaryResult PingAsync() => default;
            public UnaryResult NotifyAsync(string message) => default;
        }

        [MagicOnionServerGeneration]
        partial class MagicOnionServerGeneratedInitializer { }
        """;

        await MagicOnionServerSourceGeneratorRunner.RunAndVerifyAsync(source);
    }

    [Fact]
    public async Task StreamingServices()
    {
        var source = """
        using System;
        using System.Collections.Generic;
        using System.Threading.Tasks;
        using MagicOnion;
        using MagicOnion.Server;
        using MessagePack;

        namespace MyApplication1;

        public interface IStreamingTestService : IService<IStreamingTestService>
        {
            Task<ClientStreamingResult<int, string>> ClientStreamingAsync();
            Task<ServerStreamingResult<string>> ServerStreamingAsync(string name, int count);
            Task<DuplexStreamingResult<int, string>> DuplexStreamingAsync();
        }

        public class StreamingTestService : ServiceBase<IStreamingTestService>, IStreamingTestService
        {
            public async Task<ClientStreamingResult<int, string>> ClientStreamingAsync()
            {
                var ctx = GetClientStreamingContext<int, string>();
                return ctx.Result("");
            }

            public async Task<ServerStreamingResult<string>> ServerStreamingAsync(string name, int count)
            {
                var ctx = GetServerStreamingContext<string>();
                return ctx.Result();
            }

            public async Task<DuplexStreamingResult<int, string>> DuplexStreamingAsync()
            {
                var ctx = GetDuplexStreamingContext<int, string>();
                return ctx.Result();
            }
        }

        [MagicOnionServerGeneration]
        partial class MagicOnionServerGeneratedInitializer { }
        """;

        await MagicOnionServerSourceGeneratorRunner.RunAndVerifyAsync(source);
    }

    [Fact]
    public async Task StreamingHub()
    {
        var source = """
        using System;
        using System.Collections.Generic;
        using System.Threading;
        using System.Threading.Tasks;
        using MagicOnion;
        using MagicOnion.Server;
        using MagicOnion.Server.Hubs;
        using MessagePack;

        namespace MyApplication1;

        public interface IChatHubReceiver
        {
            void OnMessage(string userName, string message);
            void OnNotify();
            Task<string> OnAskAsync(int value, CancellationToken cancellationToken);
            Task OnRequestAsync(string message);
        }

        public interface IChatHub : IStreamingHub<IChatHub, IChatHubReceiver>
        {
            Task JoinAsync(string roomName, string userName);
            Task LeaveAsync();
            Task SendMessageAsync(string message);
            Task<int> AddAsync(int x, int y);
            ValueTask<string> EchoAsync(string message);
            ValueTask NotifyAsync();
            void FireAndForget(int value);
        }

        public class ChatHub : StreamingHubBase<IChatHub, IChatHubReceiver>, IChatHub
        {
            public Task JoinAsync(string roomName, string userName) => Task.CompletedTask;
            public Task LeaveAsync() => Task.CompletedTask;
            public Task SendMessageAsync(string message) => Task.CompletedTask;
            public Task<int> AddAsync(int x, int y) => Task.FromResult(x + y);
            public ValueTask<string> EchoAsync(string message) => new(message);
            public ValueTask NotifyAsync() => default;
            public void FireAndForget(int value) { }
        }

        [MagicOnionServerGeneration]
        partial class MagicOnionServerGeneratedInitializer { }
        """;

        await MagicOnionServerSourceGeneratorRunner.RunAndVerifyAsync(source);
    }

    [Fact]
    public async Task Enums_And_ComplexTypes()
    {
        var source = """
        using System;
        using System.Collections.Generic;
        using System.Threading.Tasks;
        using MagicOnion;
        using MagicOnion.Server;
        using MessagePack;

        namespace MyApplication1;

        public enum MyEnum
        {
            A, B, C
        }

        [MessagePackObject]
        public class MyObject
        {
            [Key(0)]
            public int Value { get; set; }
        }

        public interface IEnumTestService : IService<IEnumTestService>
        {
            UnaryResult<MyEnum> EchoEnumAsync(MyEnum value);
            UnaryResult<MyObject> EchoObjectAsync(MyObject value, MyEnum enumValue);
        }

        public class EnumTestService : ServiceBase<IEnumTestService>, IEnumTestService
        {
            public UnaryResult<MyEnum> EchoEnumAsync(MyEnum value) => UnaryResult.FromResult(value);
            public UnaryResult<MyObject> EchoObjectAsync(MyObject value, MyEnum enumValue) => UnaryResult.FromResult(value);
        }

        [MagicOnionServerGeneration]
        partial class MagicOnionServerGeneratedInitializer { }
        """;

        await MagicOnionServerSourceGeneratorRunner.RunAndVerifyAsync(source);
    }

    [Fact]
    public async Task DisableAutoRegistration()
    {
        var source = """
        using System;
        using System.Threading.Tasks;
        using MagicOnion;
        using MagicOnion.Server;
        using MessagePack;

        namespace MyApplication1;

        public interface IGreeterService : IService<IGreeterService>
        {
            UnaryResult<string> HelloAsync(string name);
        }

        public class GreeterService : ServiceBase<IGreeterService>, IGreeterService
        {
            public UnaryResult<string> HelloAsync(string name) => UnaryResult.FromResult($"Hello {name}!");
        }

        [MagicOnionServerGeneration(DisableAutoRegistration = true)]
        partial class MagicOnionServerGeneratedInitializer { }
        """;

        var (runResult, _) = MagicOnionServerSourceGeneratorRunner.Run(source);
        var initializerSource = runResult.Results.SelectMany(x => x.GeneratedSources).Single(x => x.HintName == "MyApplication1_MagicOnionServerGeneratedInitializer.g.cs");
        Assert.DoesNotContain("ModuleInitializer", initializerSource.SourceText.ToString());
        Assert.Contains("public static bool TryRegister()", initializerSource.SourceText.ToString());
    }

    [Fact]
    public async Task Ignore_Service()
    {
        var source = """
        using System;
        using System.Threading.Tasks;
        using MagicOnion;
        using MagicOnion.Server;
        using MessagePack;

        namespace MyApplication1;

        public interface IGreeterService : IService<IGreeterService>
        {
            UnaryResult<string> HelloAsync(string name);
        }

        [Ignore]
        public class GreeterService : ServiceBase<IGreeterService>, IGreeterService
        {
            public UnaryResult<string> HelloAsync(string name) => UnaryResult.FromResult($"Hello {name}!");
        }

        [MagicOnionServerGeneration]
        partial class MagicOnionServerGeneratedInitializer { }
        """;

        var (runResult, _) = MagicOnionServerSourceGeneratorRunner.Run(source);
        var initializerSource = runResult.Results.SelectMany(x => x.GeneratedSources).Single(x => x.HintName == "MyApplication1_MagicOnionServerGeneratedInitializer.g.cs");
        Assert.DoesNotContain("GreeterService", initializerSource.SourceText.ToString());
    }

    [Fact]
    public async Task MemoryPack()
    {
        var source = """
        using System;
        using System.Threading.Tasks;
        using MagicOnion;
        using MagicOnion.Server;
        using MemoryPack;

        namespace MyApplication1;

        [MemoryPackable]
        public partial class MyObject
        {
            public int Value { get; set; }
        }

        public interface IGreeterService : IService<IGreeterService>
        {
            UnaryResult<string> HelloAsync(string name, int age);
            UnaryResult<MyObject> EchoAsync(MyObject value);
        }

        public class GreeterService : ServiceBase<IGreeterService>, IGreeterService
        {
            public UnaryResult<string> HelloAsync(string name, int age) => UnaryResult.FromResult($"Hello {name} ({age})!");
            public UnaryResult<MyObject> EchoAsync(MyObject value) => UnaryResult.FromResult(value);
        }

        [MagicOnionServerGeneration(Serializer = MagicOnionServerGenerationAttribute.GenerateSerializerType.MemoryPack)]
        partial class MagicOnionServerGeneratedInitializer { }
        """;

        await MagicOnionServerSourceGeneratorRunner.RunAndVerifyAsync(source);
    }
}

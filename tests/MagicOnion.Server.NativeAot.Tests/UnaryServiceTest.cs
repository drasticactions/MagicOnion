using MagicOnion.Client;

namespace MagicOnion.Server.NativeAot.Tests;

public sealed class UnaryServiceTest
{
    static async Task<IAotUnaryService> CreateClientAsync()
        => MagicOnionClient.Create<IAotUnaryService>(await TestServer.CreateChannelAsync(), TestServer.SerializerProvider);

    [Test]
    public async Task TwoValueTypeParameters()
    {
        var client = await CreateClientAsync();
        var result = await client.AddAsync(12345, 67890);
        await Assert.That(result).IsEqualTo(80235);
    }

    [Test]
    public async Task SingleReferenceTypeParameter()
    {
        var client = await CreateClientAsync();
        var result = await client.EchoAsync("Hello, Native AOT!");
        await Assert.That(result).IsEqualTo("Hello, Native AOT!");
    }

    [Test]
    public async Task ManyParameters()
    {
        var client = await CreateClientAsync();
        var result = await client.ConcatAsync("Foo", "Bar", 2);
        await Assert.That(result).IsEqualTo("FooBar,FooBar");
    }

    [Test]
    public async Task NoParameter()
    {
        var client = await CreateClientAsync();
        var result = await client.NoParameterAsync();
        await Assert.That(result).IsEqualTo(12345);
    }

    [Test]
    public async Task NonGenericResult()
    {
        var client = await CreateClientAsync();
        await client.FireAndForgetAsync(12345);
    }

    [Test]
    public async Task ComplexTypes()
    {
        var client = await CreateClientAsync();
        var result = await client.ComplexAsync(new MyRequestObject("Alice", 18));
        await Assert.That(result.Message).IsEqualTo("Alice (18)");
    }

    [Test]
    public async Task Enum()
    {
        var client = await CreateClientAsync();
        var result = await client.EnumAsync(MyEnumValue.C);
        await Assert.That(result).IsEqualTo(MyEnumValue.C);
    }
}

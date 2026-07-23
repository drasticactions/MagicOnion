using System.Diagnostics.CodeAnalysis;
using MagicOnion.Internal;
using MagicOnion.Server.Internal;

namespace MagicOnion.Server.Binder;

/// <summary>
/// Provides factory methods to create gRPC method binders for source-generated code.
/// The factory hides the internal raw-representation types (like boxed value types) from the generated code.
/// </summary>
public static class MagicOnionGrpcMethodFactory
{
    // Unary (with result)
    public static IMagicOnionGrpcMethod<TService> CreateUnary_RefType_RefType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest, TResponse>(string serviceName, string methodName, Func<TService, ServiceContext, TRequest, UnaryResult<TResponse>> invoker)
        where TService : class
        where TRequest : class
        where TResponse : class
        => new MagicOnionUnaryMethod<TService, TRequest, TResponse, TRequest, TResponse>(serviceName, methodName, invoker);

    public static IMagicOnionGrpcMethod<TService> CreateUnary_RefType_ValueType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest, TResponse>(string serviceName, string methodName, Func<TService, ServiceContext, TRequest, UnaryResult<TResponse>> invoker)
        where TService : class
        where TRequest : class
        where TResponse : struct
        => new MagicOnionUnaryMethod<TService, TRequest, TResponse, TRequest, Box<TResponse>>(serviceName, methodName, invoker);

    public static IMagicOnionGrpcMethod<TService> CreateUnary_ValueType_RefType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest, TResponse>(string serviceName, string methodName, Func<TService, ServiceContext, TRequest, UnaryResult<TResponse>> invoker)
        where TService : class
        where TRequest : struct
        where TResponse : class
        => new MagicOnionUnaryMethod<TService, TRequest, TResponse, Box<TRequest>, TResponse>(serviceName, methodName, invoker);

    public static IMagicOnionGrpcMethod<TService> CreateUnary_ValueType_ValueType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest, TResponse>(string serviceName, string methodName, Func<TService, ServiceContext, TRequest, UnaryResult<TResponse>> invoker)
        where TService : class
        where TRequest : struct
        where TResponse : struct
        => new MagicOnionUnaryMethod<TService, TRequest, TResponse, Box<TRequest>, Box<TResponse>>(serviceName, methodName, invoker);

    // Unary (without result; UnaryResult)
    public static IMagicOnionGrpcMethod<TService> CreateUnaryNonGeneric_RefType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest>(string serviceName, string methodName, Func<TService, ServiceContext, TRequest, UnaryResult> invoker)
        where TService : class
        where TRequest : class
        => new MagicOnionUnaryMethod<TService, TRequest, TRequest>(serviceName, methodName, invoker);

    public static IMagicOnionGrpcMethod<TService> CreateUnaryNonGeneric_ValueType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest>(string serviceName, string methodName, Func<TService, ServiceContext, TRequest, UnaryResult> invoker)
        where TService : class
        where TRequest : struct
        => new MagicOnionUnaryMethod<TService, TRequest, Box<TRequest>>(serviceName, methodName, invoker);

    // ClientStreaming
    public static IMagicOnionGrpcMethod<TService> CreateClientStreaming_RefType_RefType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest, TResponse>(string serviceName, string methodName, Func<TService, ServiceContext, Task<ClientStreamingResult<TRequest, TResponse>>> invoker)
        where TService : class
        where TRequest : class
        where TResponse : class
        => new MagicOnionClientStreamingMethod<TService, TRequest, TResponse, TRequest, TResponse>(serviceName, methodName, invoker);

    public static IMagicOnionGrpcMethod<TService> CreateClientStreaming_RefType_ValueType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest, TResponse>(string serviceName, string methodName, Func<TService, ServiceContext, Task<ClientStreamingResult<TRequest, TResponse>>> invoker)
        where TService : class
        where TRequest : class
        where TResponse : struct
        => new MagicOnionClientStreamingMethod<TService, TRequest, TResponse, TRequest, Box<TResponse>>(serviceName, methodName, invoker);

    public static IMagicOnionGrpcMethod<TService> CreateClientStreaming_ValueType_RefType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest, TResponse>(string serviceName, string methodName, Func<TService, ServiceContext, Task<ClientStreamingResult<TRequest, TResponse>>> invoker)
        where TService : class
        where TRequest : struct
        where TResponse : class
        => new MagicOnionClientStreamingMethod<TService, TRequest, TResponse, Box<TRequest>, TResponse>(serviceName, methodName, invoker);

    public static IMagicOnionGrpcMethod<TService> CreateClientStreaming_ValueType_ValueType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest, TResponse>(string serviceName, string methodName, Func<TService, ServiceContext, Task<ClientStreamingResult<TRequest, TResponse>>> invoker)
        where TService : class
        where TRequest : struct
        where TResponse : struct
        => new MagicOnionClientStreamingMethod<TService, TRequest, TResponse, Box<TRequest>, Box<TResponse>>(serviceName, methodName, invoker);

    // ServerStreaming
    public static IMagicOnionGrpcMethod<TService> CreateServerStreaming_RefType_RefType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest, TResponse>(string serviceName, string methodName, Func<TService, ServiceContext, TRequest, Task> invoker)
        where TService : class
        where TRequest : class
        where TResponse : class
        => new MagicOnionServerStreamingMethod<TService, TRequest, TResponse, TRequest, TResponse>(serviceName, methodName, invoker);

    public static IMagicOnionGrpcMethod<TService> CreateServerStreaming_RefType_ValueType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest, TResponse>(string serviceName, string methodName, Func<TService, ServiceContext, TRequest, Task> invoker)
        where TService : class
        where TRequest : class
        where TResponse : struct
        => new MagicOnionServerStreamingMethod<TService, TRequest, TResponse, TRequest, Box<TResponse>>(serviceName, methodName, invoker);

    public static IMagicOnionGrpcMethod<TService> CreateServerStreaming_ValueType_RefType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest, TResponse>(string serviceName, string methodName, Func<TService, ServiceContext, TRequest, Task> invoker)
        where TService : class
        where TRequest : struct
        where TResponse : class
        => new MagicOnionServerStreamingMethod<TService, TRequest, TResponse, Box<TRequest>, TResponse>(serviceName, methodName, invoker);

    public static IMagicOnionGrpcMethod<TService> CreateServerStreaming_ValueType_ValueType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest, TResponse>(string serviceName, string methodName, Func<TService, ServiceContext, TRequest, Task> invoker)
        where TService : class
        where TRequest : struct
        where TResponse : struct
        => new MagicOnionServerStreamingMethod<TService, TRequest, TResponse, Box<TRequest>, Box<TResponse>>(serviceName, methodName, invoker);

    // DuplexStreaming
    public static IMagicOnionGrpcMethod<TService> CreateDuplexStreaming_RefType_RefType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest, TResponse>(string serviceName, string methodName, Func<TService, ServiceContext, Task> invoker)
        where TService : class
        where TRequest : class
        where TResponse : class
        => new MagicOnionDuplexStreamingMethod<TService, TRequest, TResponse, TRequest, TResponse>(serviceName, methodName, invoker);

    public static IMagicOnionGrpcMethod<TService> CreateDuplexStreaming_RefType_ValueType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest, TResponse>(string serviceName, string methodName, Func<TService, ServiceContext, Task> invoker)
        where TService : class
        where TRequest : class
        where TResponse : struct
        => new MagicOnionDuplexStreamingMethod<TService, TRequest, TResponse, TRequest, Box<TResponse>>(serviceName, methodName, invoker);

    public static IMagicOnionGrpcMethod<TService> CreateDuplexStreaming_ValueType_RefType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest, TResponse>(string serviceName, string methodName, Func<TService, ServiceContext, Task> invoker)
        where TService : class
        where TRequest : struct
        where TResponse : class
        => new MagicOnionDuplexStreamingMethod<TService, TRequest, TResponse, Box<TRequest>, TResponse>(serviceName, methodName, invoker);

    public static IMagicOnionGrpcMethod<TService> CreateDuplexStreaming_ValueType_ValueType<[DynamicallyAccessedMembers(MagicOnionDynamicallyAccessedMemberTypes.ServiceImplementation)] TService, TRequest, TResponse>(string serviceName, string methodName, Func<TService, ServiceContext, Task> invoker)
        where TService : class
        where TRequest : struct
        where TResponse : struct
        => new MagicOnionDuplexStreamingMethod<TService, TRequest, TResponse, Box<TRequest>, Box<TResponse>>(serviceName, methodName, invoker);
}

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace MagicOnion.Server.Filters.Internal;

internal class InvokeHelper<TArg1, TDelegate>
    where TDelegate : Delegate
{
    public Func<TArg1, TDelegate, ValueTask> Invoke;
    public TDelegate Next;

    static readonly Func<InvokeHelper<TArg1, TDelegate>, TDelegate> InvokeNextFactory;

    static InvokeHelper()
    {
        // HACK: If the app is running on .NET Core 3.0 or later, the runtime hides `AggressiveInlining` method in the stack trace. (If the app is running on .NET Framework 4.x, This hack does not affect.)
        // https://github.com/dotnet/coreclr/blob/release/3.0/src/System.Private.CoreLib/shared/System/Diagnostics/StackTrace.cs#L343-L350
        InvokeNextFactory = (helper) =>
        {
            var invokeNext = new Func<TArg1, ValueTask>(helper.InvokeNext);
            return (TDelegate)Delegate.CreateDelegate(typeof(TDelegate), invokeNext.Target, invokeNext.Method);
        };
    }

    public InvokeHelper(Func<TArg1, TDelegate, ValueTask> invoke, TDelegate next)
    {
        Invoke = invoke;
        Next = next;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [DebuggerHidden]
    ValueTask InvokeNext(TArg1 arg1) => Invoke(arg1, Next);

    public TDelegate GetDelegate() => InvokeNextFactory(this);
}

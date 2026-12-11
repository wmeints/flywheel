using System.Reflection;

namespace Flywheel;

/// <summary>
/// Evaluates prop values: <see cref="InertiaProp"/>s, parameterless delegates (optionally taking a
/// <see cref="CancellationToken"/>) and tasks. Anything else is returned unchanged.
/// </summary>
internal static class ValueResolver
{
    public static Func<CancellationToken, ValueTask<object?>> Wrap(object? value) => ct => ResolveAsync(value, ct);

    public static async ValueTask<object?> ResolveAsync(object? value, CancellationToken cancellationToken)
    {
        while (true)
        {
            switch (value)
            {
                case InertiaProp prop:
                    value = await prop.ResolveAsync(cancellationToken).ConfigureAwait(false);
                    continue;
                case Delegate @delegate:
                    value = Invoke(@delegate, cancellationToken);
                    continue;
                case Task task:
                    await task.ConfigureAwait(false);
                    value = ResultOf(task);
                    continue;
                default:
                    return value;
            }
        }
    }

    private static object? Invoke(Delegate @delegate, CancellationToken cancellationToken)
    {
        var parameters = @delegate.Method.GetParameters();

        return parameters switch
        {
            [] => @delegate.DynamicInvoke(),
            [{ ParameterType: var type }] when type == typeof(CancellationToken) => @delegate.DynamicInvoke(cancellationToken),
            _ => throw new InvalidOperationException(
                $"Prop delegates must take no parameters or a single CancellationToken, but got '{@delegate.Method}'."),
        };
    }

    private static object? ResultOf(Task task)
    {
        var type = task.GetType();
        if (!type.IsGenericType)
        {
            return null;
        }

        var result = type.GetProperty(nameof(Task<object>.Result), BindingFlags.Public | BindingFlags.Instance);
        return result?.PropertyType.Name == "VoidTaskResult" ? null : result?.GetValue(task);
    }
}

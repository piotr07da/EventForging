using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;

namespace EventForging;

internal static class EventApplierActionsExtractor
{
    private static readonly ConcurrentDictionary<Type, IReadOnlyDictionary<Type, EventApplierAction>> _eventApplierActionsByAggregateType = new();

    public static IReadOnlyDictionary<Type, EventApplierAction> Extract(object extractionSource)
    {
        var extractionSourceType = extractionSource.GetType();
        if (string.IsNullOrEmpty(extractionSourceType.Assembly.FullName))
        {
            throw new EventForgingException("Empty type name of event-applier-actions extraction-source.");
        }

        if (extractionSourceType.Assembly.FullName.StartsWith(AggregateProxyGenerator.AggregateProxiesAssemblyName))
        {
            extractionSourceType = extractionSourceType.BaseType;
        }

        return _eventApplierActionsByAggregateType.GetOrAdd(extractionSourceType!, ExtractForType);
    }

    private static IReadOnlyDictionary<Type, EventApplierAction> ExtractForType(Type aggregateType)
    {
        var applyMethods = aggregateType
            .GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .Where(m => m.Name == "Apply");

        var extractedApplyDelegates = new Dictionary<Type, EventApplierAction>();

        foreach (var m in applyMethods)
        {
            if (m.ReturnType != typeof(void))
                throw new EventForgingException("All aggregate Apply methods must have void return type.");

            var parameters = m.GetParameters();

            if (parameters.Length != 1)
                throw new EventForgingException("All aggregate Apply methods must have exactly one argument.");

            var prm = parameters[0];

            extractedApplyDelegates.Add(prm.ParameterType, CompileApplyMethodCall(m, prm.ParameterType));
        }

        return extractedApplyDelegates;
    }

    private static EventApplierAction CompileApplyMethodCall(MethodInfo applyMethod, Type eventType)
    {
        var target = Expression.Parameter(typeof(object), "target");
        var @event = Expression.Parameter(typeof(object), "event");
        var applyMethodCall = Expression.Call(
            Expression.Convert(target, applyMethod.DeclaringType!),
            applyMethod,
            Expression.Convert(@event, eventType));

        return Expression.Lambda<EventApplierAction>(applyMethodCall, target, @event).Compile();
    }
}
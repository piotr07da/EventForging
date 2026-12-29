using System.Collections.Concurrent;
using System.Reflection;

namespace EventForging.Serialization;

public class DefaultEventTypeNameMapper : IEventTypeNameMapper
{
    private readonly Assembly[] _assemblies;
    private readonly ConcurrentDictionary<string, Type?> _typesByEventName = new();

    public DefaultEventTypeNameMapper(params Assembly[] assemblies)
    {
        _assemblies = assemblies ?? throw new ArgumentNullException(nameof(assemblies));
        if (_assemblies.Length == 0)
        {
            throw new ArgumentException("At least one assembly must be specified.", nameof(assemblies));
        }
    }

    public Type? TryGetType(string eventName)
    {
        return _typesByEventName.GetOrAdd(eventName, FindType);
    }

    private Type? FindType(string eventName)
    {
        foreach (var assembly in _assemblies)
        {
            var t = assembly.GetType(eventName);
            if (t != null)
            {
                return t;
            }
        }

        return null;
    }

    public string? TryGetName(Type eventType)
    {
        return eventType.FullName;
    }
}

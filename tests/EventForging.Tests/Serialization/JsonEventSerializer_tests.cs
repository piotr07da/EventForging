// ReSharper disable InconsistentNaming

using System.Text;
using System.Text.Json;
using EventForging.Serialization;
using Xunit;

namespace EventForging.Tests.Serialization;

public class JsonEventSerializer_tests
{
    private readonly JsonEventSerializer _sut;

    public JsonEventSerializer_tests()
    {
        var serializationConfiguration = new EventForgingSerializationConfiguration();
        serializationConfiguration.SetEventTypeNameMappers(new DefaultEventTypeNameMapper(typeof(JsonEventSerializer_tests).Assembly));
        _sut = new JsonEventSerializer(serializationConfiguration, new DefaultJsonSerializerOptionsProvider());
    }

    [Fact]
    public void shall_deserialize_event_serialized_to_bytes()
    {
        var serializedEventData = _sut.SerializeToBytes(new TextBeerBrewedEvent("EventForging ąęłóśżźćń"), out var eventName);

        var actualEvent = _sut.DeserializeFromBytes(eventName, serializedEventData);

        Assert.Equal("EventForging ąęłóśżźćń", Assert.IsType<TextBeerBrewedEvent>(actualEvent).Text);
    }

    [Fact]
    public void shall_throw_exception_containing_serialized_data_when_bytes_cannot_be_deserialized()
    {
        var ex = Assert.Throws<EventForgingException>(() =>
        {
            _sut.DeserializeFromBytes(typeof(TextBeerBrewedEvent).FullName!, Encoding.UTF8.GetBytes("{ not a json"));
        });

        Assert.Contains("{ not a json", ex.Message);
    }

    [Fact]
    public void shall_cache_resolved_event_type_from_custom_mapper()
    {
        var countingMapper = new CountingEventTypeNameMapper(new DefaultEventTypeNameMapper(typeof(JsonEventSerializer_tests).Assembly));
        var serializationConfiguration = new EventForgingSerializationConfiguration();
        serializationConfiguration.SetEventTypeNameMappers(countingMapper);
        var sut = new JsonEventSerializer(serializationConfiguration, new DefaultJsonSerializerOptionsProvider());
        var serializedEventData = sut.SerializeToBytes(new TextBeerBrewedEvent("cached"), out var eventName);

        sut.DeserializeFromBytes(eventName, serializedEventData);
        sut.DeserializeFromBytes(eventName, serializedEventData);

        Assert.Equal(1, countingMapper.TryGetTypeCalls);
    }

    private sealed class CountingEventTypeNameMapper : IEventTypeNameMapper
    {
        private readonly IEventTypeNameMapper _inner;

        public CountingEventTypeNameMapper(IEventTypeNameMapper inner)
        {
            _inner = inner;
        }

        public int TryGetTypeCalls { get; private set; }

        public Type? TryGetType(string eventName)
        {
            TryGetTypeCalls++;
            return _inner.TryGetType(eventName);
        }

        public string? TryGetName(Type eventType) => _inner.TryGetName(eventType);
    }

    private sealed class DefaultJsonSerializerOptionsProvider : IJsonSerializerOptionsProvider
    {
        private static readonly JsonSerializerOptions _options = new();

        public JsonSerializerOptions Get() => _options;
    }
}
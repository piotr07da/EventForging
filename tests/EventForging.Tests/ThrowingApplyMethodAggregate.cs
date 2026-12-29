namespace EventForging.Tests;

public class ThrowingApplyMethodAggregate : IEventForged
{
    public ThrowingApplyMethodAggregate()
    {
        Events = Events.CreateFor(this);
    }

    public Events Events { get; }

    public void DoSomething()
    {
        Events.Apply(new SomethingDoneEvent());
    }

    private void Apply(SomethingDoneEvent e)
    {
        throw new InvalidOperationException("Apply failed.");
    }
}

public class SomethingDoneEvent
{
}
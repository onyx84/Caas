namespace Caas.Tests.TestSupport;

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public static readonly DateTimeOffset DefaultNow = new(2026, 1, 15, 10, 30, 0, TimeSpan.Zero);

    public FixedTimeProvider() : this(DefaultNow) { }

    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}

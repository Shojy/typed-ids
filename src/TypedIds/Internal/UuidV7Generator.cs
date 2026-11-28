using System;

namespace TypedIds.Internal;

/// <summary>
/// Creates UUIDv7 values (RFC 9562) that are strictly increasing within one generator.
/// </summary>
/// <remarks>
/// Layout: 48-bit Unix millisecond timestamp, version 7, a 12-bit counter, variant 10, then 62 random bits.
/// The counter (RFC 9562 section 6.2, method 1) keeps IDs created in the same millisecond in order. When it runs
/// out, the timestamp moves forward by one millisecond instead of repeating. This is why <c>Guid.CreateVersion7()</c>
/// is not used: it does not order IDs created inside one millisecond.
/// </remarks>
internal sealed class UuidV7Generator
{
    private const int CounterMask = 0xFFF;
    private readonly Func<long> _clock;
    private readonly object _gate = new();
    private long _lastMilliseconds;
    private int _counter;

    public UuidV7Generator(Func<long>? clock = null)
    {
        _clock = clock ?? UnixClock.NowMilliseconds;
    }

    public static UuidV7Generator Shared { get; } = new();

    public Guid Next()
    {
        long milliseconds;
        int counter;

        lock (_gate)
        {
            var now = _clock();
            if (now > _lastMilliseconds)
            {
                _lastMilliseconds = now;
                _counter = NewCounterSeed();
            }
            else
            {
                // Same millisecond, or the clock went backwards. Keep the order by counting up.
                _counter++;
                if (_counter > CounterMask)
                {
                    _lastMilliseconds++;
                    _counter = NewCounterSeed();
                }
            }

            milliseconds = _lastMilliseconds;
            counter = _counter;
        }

        Span<byte> bytes = stackalloc byte[16];
        RandomSource.Fill(bytes.Slice(8));

        bytes[0] = (byte)(milliseconds >> 40);
        bytes[1] = (byte)(milliseconds >> 32);
        bytes[2] = (byte)(milliseconds >> 24);
        bytes[3] = (byte)(milliseconds >> 16);
        bytes[4] = (byte)(milliseconds >> 8);
        bytes[5] = (byte)milliseconds;
        bytes[6] = (byte)(0x70 | ((counter >> 8) & 0x0F));
        bytes[7] = (byte)counter;
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);

        return GuidBytes.FromBigEndian(bytes);
    }

    /// <summary>A random start below 2048, which leaves room to count up before the counter overflows.</summary>
    private static int NewCounterSeed()
    {
        Span<byte> random = stackalloc byte[2];
        RandomSource.Fill(random);
        return ((random[0] << 8) | random[1]) & 0x7FF;
    }
}

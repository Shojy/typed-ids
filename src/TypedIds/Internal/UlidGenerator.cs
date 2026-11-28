using System;

namespace TypedIds.Internal;

/// <summary>
/// Creates ULIDs: a 48-bit Unix millisecond timestamp followed by 80 random bits.
/// IDs created in the same millisecond are made strictly increasing by adding one to the random part,
/// as the ULID specification describes.
/// </summary>
internal sealed class UlidGenerator
{
    private readonly Func<long> _clock;
    private readonly object _gate = new();
    private long _lastMilliseconds;
    private ushort _randomHigh;
    private ulong _randomLow;

    public UlidGenerator(Func<long>? clock = null)
    {
        _clock = clock ?? UnixClock.NowMilliseconds;
    }

    public static UlidGenerator Shared { get; } = new();

    public Guid Next()
    {
        long milliseconds;
        ushort high;
        ulong low;

        lock (_gate)
        {
            var now = _clock();
            if (now > _lastMilliseconds)
            {
                _lastMilliseconds = now;
                Reseed();
            }
            else
            {
                unchecked
                {
                    _randomLow++;
                }

                if (_randomLow == 0)
                {
                    if (_randomHigh == ushort.MaxValue)
                    {
                        // 2^80 IDs in one millisecond is not going to happen. Move on rather than wrap.
                        _lastMilliseconds++;
                        Reseed();
                    }
                    else
                    {
                        _randomHigh++;
                    }
                }
            }

            milliseconds = _lastMilliseconds;
            high = _randomHigh;
            low = _randomLow;
        }

        Span<byte> bytes = stackalloc byte[16];
        bytes[0] = (byte)(milliseconds >> 40);
        bytes[1] = (byte)(milliseconds >> 32);
        bytes[2] = (byte)(milliseconds >> 24);
        bytes[3] = (byte)(milliseconds >> 16);
        bytes[4] = (byte)(milliseconds >> 8);
        bytes[5] = (byte)milliseconds;
        bytes[6] = (byte)(high >> 8);
        bytes[7] = (byte)high;
        for (var i = 0; i < 8; i++)
        {
            bytes[8 + i] = (byte)(low >> (56 - (8 * i)));
        }

        return GuidBytes.FromBigEndian(bytes);
    }

    private void Reseed()
    {
        Span<byte> random = stackalloc byte[10];
        RandomSource.Fill(random);
        _randomHigh = (ushort)((random[0] << 8) | random[1]);

        ulong low = 0;
        for (var i = 2; i < 10; i++)
        {
            low = (low << 8) | random[i];
        }

        _randomLow = low;
    }
}

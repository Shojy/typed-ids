using TypedIds.Internal;

namespace TypedIds.Tests.Internal;

public class UuidV7GeneratorTests
{
    [Fact]
    public void Sets_the_version_and_variant_bits()
    {
        for (var i = 0; i < 100; i++)
        {
            var text = TypedIdSupport.NewUuidV7().ToString("N");

            Assert.Equal('7', text[12]);
            Assert.Contains(text[16], "89ab");
        }
    }

    [Fact]
    public void Embeds_the_millisecond_timestamp_in_the_first_48_bits()
    {
        var generator = new UuidV7Generator(() => 1_700_000_000_123L);

        var text = generator.Next().ToString("N");

        Assert.Equal(1_700_000_000_123L, Convert.ToInt64(text.Substring(0, 12), 16));
    }

    [Fact]
    public void Real_clock_is_close_to_now()
    {
        var before = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        var timestamp = Convert.ToInt64(TypedIdSupport.NewUuidV7().ToString("N").Substring(0, 12), 16);

        Assert.InRange(timestamp, before, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 1);
    }

    [Fact]
    public void Ids_from_a_burst_are_strictly_increasing()
    {
        var previous = TypedIdSupport.NewUuidV7();
        for (var i = 0; i < 20_000; i++)
        {
            var next = TypedIdSupport.NewUuidV7();

            Assert.True(GuidBytes.Compare(previous, next) < 0, $"{previous:N} was not before {next:N} at {i}");
            previous = next;
        }
    }

    [Fact]
    public void Ids_stay_in_order_when_the_clock_stands_still_beyond_the_counter_range()
    {
        var generator = new UuidV7Generator(() => 5_000L);
        var previous = generator.Next();

        // More than 4096 IDs in one millisecond forces the counter to overflow into the timestamp.
        for (var i = 0; i < 10_000; i++)
        {
            var next = generator.Next();

            Assert.True(GuidBytes.Compare(previous, next) < 0);
            previous = next;
        }
    }

    [Fact]
    public void Ids_stay_in_order_when_the_clock_goes_backwards()
    {
        long now = 10_000;
        var generator = new UuidV7Generator(() => now);
        var first = generator.Next();

        now = 9_000;
        var second = generator.Next();

        Assert.True(GuidBytes.Compare(first, second) < 0);
    }

    [Fact]
    public void Ids_from_many_threads_are_unique_and_each_thread_sees_them_in_order()
    {
        const int threads = 8;
        const int perThread = 5_000;
        var results = new Guid[threads][];

        Parallel.For(0, threads, t =>
        {
            var ids = new Guid[perThread];
            for (var i = 0; i < perThread; i++)
            {
                ids[i] = TypedIdSupport.NewUuidV7();
            }

            results[t] = ids;
        });

        Assert.Equal(threads * perThread, results.SelectMany(r => r).Distinct().Count());
        foreach (var ids in results)
        {
            for (var i = 1; i < ids.Length; i++)
            {
                Assert.True(GuidBytes.Compare(ids[i - 1], ids[i]) < 0);
            }
        }
    }
}

public class UuidV4GeneratorTests
{
    [Fact]
    public void Sets_the_version_and_variant_bits()
    {
        for (var i = 0; i < 100; i++)
        {
            var text = TypedIdSupport.NewUuidV4().ToString("N");

            Assert.Equal('4', text[12]);
            Assert.Contains(text[16], "89ab");
        }
    }

    [Fact]
    public void Ids_do_not_repeat()
    {
        Assert.Equal(10_000, Enumerable.Range(0, 10_000).Select(_ => TypedIdSupport.NewUuidV4()).Distinct().Count());
    }
}

public class UlidGeneratorTests
{
    [Fact]
    public void Embeds_the_millisecond_timestamp_in_the_first_48_bits()
    {
        var generator = new UlidGenerator(() => 1_700_000_000_123L);

        var text = generator.Next().ToString("N");

        Assert.Equal(1_700_000_000_123L, Convert.ToInt64(text.Substring(0, 12), 16));
    }

    [Fact]
    public void Ids_in_the_same_millisecond_increase_by_exactly_one()
    {
        var generator = new UlidGenerator(() => 42L);
        var first = ToNumber(generator.Next());

        for (var i = 1; i <= 100; i++)
        {
            Assert.Equal(first + i, ToNumber(generator.Next()));
        }
    }

    [Fact]
    public void Ids_from_a_burst_are_strictly_increasing()
    {
        var previous = TypedIdSupport.NewUlid();
        for (var i = 0; i < 20_000; i++)
        {
            var next = TypedIdSupport.NewUlid();

            Assert.True(GuidBytes.Compare(previous, next) < 0);
            previous = next;
        }
    }

    [Fact]
    public void Ids_from_many_threads_are_unique()
    {
        var ids = new System.Collections.Concurrent.ConcurrentBag<Guid>();

        Parallel.For(0, 8, _ =>
        {
            for (var i = 0; i < 5_000; i++)
            {
                ids.Add(TypedIdSupport.NewUlid());
            }
        });

        Assert.Equal(40_000, ids.Distinct().Count());
    }

    [Fact]
    public void Ulid_text_round_trips_through_a_generated_id()
    {
        var id = TypedIdSupport.NewUlid();

        var text = TypedIdSupport.FormatUlid("evt_", id);

        Assert.Equal(4 + 26, text.Length);
        Assert.True(TypedIdSupport.TryParseUlid(text, "evt_", out var parsed));
        Assert.Equal(id, parsed);
    }

    /// <summary>The low 80 bits as a number, so "increases by exactly one" is easy to state.</summary>
    private static System.Numerics.BigInteger ToNumber(Guid id)
    {
        Span<byte> bytes = stackalloc byte[16];
        GuidBytes.WriteBigEndian(id, bytes);
        return TestHelpers.ToBigInteger(bytes.Slice(6));
    }
}

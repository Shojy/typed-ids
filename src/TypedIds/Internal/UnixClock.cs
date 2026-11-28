using System;

namespace TypedIds.Internal;

internal static class UnixClock
{
    public static long NowMilliseconds() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}

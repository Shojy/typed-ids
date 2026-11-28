using TypedIds;

namespace TypedIds.Consumers.NetStandard;

// Compile-only. If the generated code uses anything netstandard2.0 or netstandard2.1 cannot provide, this project fails to build.

[TypedId("usr_", BackingTypes.UUIDv7)]
public readonly partial record struct UserId;

[TypedId("ord_", BackingTypes.UUIDv4)]
public readonly partial record struct OrderId;

[TypedId("evt_", BackingTypes.ULID)]
public readonly partial record struct EventId;

[TypedId("ses_", BackingTypes.NanoID)]
public readonly partial record struct SessionId;

[TypedId]
public readonly partial struct PlainStruct { }

[TypedId("job_", BackingTypes.ULID)]
public partial struct MutableStruct { }

public static class Usage
{
    /// <summary>Touches every generated member, so a missing one is a compile error rather than a silent gap.</summary>
    public static string Exercise()
    {
        var user = UserId.New();
        var parsed = UserId.Parse(user.ToString());
        var ok = UserId.TryParse(user.ToString(), out var tried);
        var ordered = user.CompareTo(parsed) + (user < parsed ? 1 : 0) + (user == tried ? 1 : 0);
        var session = SessionId.New();
        return $"{ok}{ordered}{user.Value}{user.IsEmpty}{session.Value}{EventId.New()}{OrderId.Empty}{PlainStruct.New()}{MutableStruct.New()}";
    }
}

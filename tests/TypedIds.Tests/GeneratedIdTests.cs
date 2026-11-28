using TypedIds.Tests.Fixtures;

namespace TypedIds.Tests;

public class GeneratedIdTests
{
    private static readonly Guid Sample = new("c171ad2d-be95-4ebb-a0f8-ac3eabf88a51");

    // ---- Text format ------------------------------------------------------------------------------------------

    [Fact]
    public void Guid_backed_ids_are_the_prefix_then_lowercase_hex_without_hyphens()
    {
        Assert.Equal("usr_c171ad2dbe954ebba0f8ac3eabf88a51", new UserId(Sample).ToString());
    }

    [Fact]
    public void Default_backing_is_a_uuid_v7_and_default_prefix_is_empty()
    {
        var id = PlainId.New();

        Assert.Empty(PlainId.Prefix);
        Assert.Matches("^[0-9a-f]{32}$", id.ToString());
        Assert.Equal('7', id.ToString()[12]);
    }

    [Fact]
    public void Uuid_v7_ids_carry_version_7()
    {
        var text = UserId.New().ToString();

        Assert.Matches("^usr_[0-9a-f]{32}$", text);
        Assert.Equal('7', text[4 + 12]);
    }

    [Fact]
    public void Uuid_v4_ids_carry_version_4()
    {
        var text = OrderId.New().ToString();

        Assert.Matches("^ord_[0-9a-f]{32}$", text);
        Assert.Equal('4', text[4 + 12]);
    }

    [Fact]
    public void Ulid_ids_are_26_lowercase_crockford_characters()
    {
        Assert.Matches("^evt_[0-9a-hjkmnp-tv-z]{26}$", EventId.New().ToString());
    }

    [Fact]
    public void Nano_ids_are_21_url_safe_characters()
    {
        Assert.Matches("^ses_[A-Za-z0-9_-]{21}$", SessionId.New().ToString());
    }

    [Fact]
    public void Attribute_overloads_all_resolve()
    {
        Assert.Equal("acc_", AccountId.Prefix);
        Assert.Matches("^acc_[0-9a-f]{32}$", AccountId.New().ToString());           // [TypedId("acc_")]
        Assert.Matches("^[0-9a-hjkmnp-tv-z]{26}$", JobId.New().ToString());          // [TypedId(BackingTypes.ULID)]
        Assert.Matches("^[0-9a-f]{32}$", NamedArgumentId.New().ToString());          // [TypedId(backingType: ...)]
        Assert.Equal('4', NamedArgumentId.New().ToString()[12]);
    }

    [Fact]
    public void Ids_in_nested_internal_and_global_scope_all_work()
    {
        Assert.Matches("^nst_[0-9a-hjkmnp-tv-z]{26}$", Outer.Inner.NestedId.New().ToString());
        Assert.Matches("^int_[0-9a-f]{32}$", InternalId.New().ToString());
        Assert.Matches("^glb_[0-9a-f]{32}$", GlobalNamespaceId.New().ToString());
    }

    // ---- Parsing ----------------------------------------------------------------------------------------------

    [Fact]
    public void Every_backing_round_trips_through_text()
    {
        AssertRoundTrip(UserId.New(), UserId.Parse, UserId.TryParse);
        AssertRoundTrip(OrderId.New(), OrderId.Parse, OrderId.TryParse);
        AssertRoundTrip(EventId.New(), EventId.Parse, EventId.TryParse);
        AssertRoundTrip(SessionId.New(), SessionId.Parse, SessionId.TryParse);
        AssertRoundTrip(PlainId.New(), PlainId.Parse, PlainId.TryParse);
        AssertRoundTrip(AccountId.New(), AccountId.Parse, AccountId.TryParse);
        AssertRoundTrip(JobId.New(), JobId.Parse, JobId.TryParse);
        AssertRoundTrip(ApiKeyId.New(), ApiKeyId.Parse, ApiKeyId.TryParse);
    }

    private delegate bool TryParseDelegate<T>(string? text, out T result);

    private static void AssertRoundTrip<T>(T id, Func<string, T> parse, TryParseDelegate<T> tryParse)
        where T : struct, IEquatable<T>
    {
        var text = id.ToString()!;

        Assert.Equal(id, parse(text));
        Assert.True(tryParse(text, out var parsed));
        Assert.Equal(id, parsed);
    }

    [Fact]
    public void Parse_accepts_uppercase_hex()
    {
        Assert.Equal(new UserId(Sample), UserId.Parse("usr_C171AD2DBE954EBBA0F8AC3EABF88A51"));
    }

    [Fact]
    public void Parse_rejects_the_wrong_prefix_and_names_the_type()
    {
        var error = Assert.Throws<FormatException>(() => UserId.Parse("ord_c171ad2dbe954ebba0f8ac3eabf88a51"));

        Assert.Contains("UserId", error.Message);
        Assert.Contains("usr_", error.Message);
    }

    [Fact]
    public void Parse_rejects_null_with_an_argument_exception()
    {
        Assert.Throws<ArgumentNullException>(() => UserId.Parse(null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("usr_")]
    [InlineData("c171ad2dbe954ebba0f8ac3eabf88a51")]
    [InlineData("ord_c171ad2dbe954ebba0f8ac3eabf88a51")]
    [InlineData("usr_c171ad2d-be95-4ebb-a0f8-ac3eabf88a51")]
    [InlineData("usr_not-hex-at-all-not-hex-at-all-xx")]
    public void TryParse_returns_false_for_text_that_is_not_an_id(string? text)
    {
        Assert.False(UserId.TryParse(text, out var id));
        Assert.Equal(default, id);
    }

    [Fact]
    public void Nano_id_parsing_is_case_sensitive_and_length_checked()
    {
        Assert.True(SessionId.TryParse("ses_V1StGXR8_Z5jdHi6B-myT", out var id));
        Assert.Equal("V1StGXR8_Z5jdHi6B-myT", id.Value);
        Assert.False(SessionId.TryParse("SES_V1StGXR8_Z5jdHi6B-myT", out _));
        Assert.False(SessionId.TryParse("ses_V1StGXR8_Z5jdHi6B-my", out _));
    }

    [Fact]
    public void Nano_id_constructor_validates()
    {
        Assert.Throws<ArgumentNullException>(() => new SessionId(null!));
        Assert.Throws<ArgumentException>(() => new SessionId("too short"));
        Assert.Equal("V1StGXR8_Z5jdHi6B-myT", new SessionId("V1StGXR8_Z5jdHi6B-myT").Value);
    }

#if NET7_0_OR_GREATER
    [Fact]
    public void Ids_implement_IParsable_where_the_framework_has_it()
    {
        Assert.Equal(new UserId(Sample), ParseGeneric<UserId>("usr_c171ad2dbe954ebba0f8ac3eabf88a51"));
        Assert.Equal("V1StGXR8_Z5jdHi6B-myT", ParseGeneric<SessionId>("ses_V1StGXR8_Z5jdHi6B-myT").Value);
        Assert.False(TryParseGeneric<UserId>("nope").HasValue);
    }

    private static T ParseGeneric<T>(string text) where T : IParsable<T> => T.Parse(text, null);

    private static T? TryParseGeneric<T>(string text) where T : struct, IParsable<T>
        => T.TryParse(text, null, out var result) ? result : null;
#endif

    // ---- Empty and default ------------------------------------------------------------------------------------

    [Fact]
    public void Default_is_empty_and_reads_as_all_zeros()
    {
        Assert.True(default(UserId).IsEmpty);
        Assert.True(UserId.Empty.IsEmpty);
        Assert.Equal("usr_00000000000000000000000000000000", default(UserId).ToString());
        Assert.Equal("evt_00000000000000000000000000", default(EventId).ToString());
        Assert.Equal("ses_000000000000000000000", default(SessionId).ToString());
        Assert.False(UserId.New().IsEmpty);
        Assert.False(SessionId.New().IsEmpty);
    }

    [Fact]
    public void Default_round_trips_through_text()
    {
        Assert.Equal(default, UserId.Parse(default(UserId).ToString()));
        Assert.Equal(default, EventId.Parse(default(EventId).ToString()));
        Assert.Equal(default, SessionId.Parse(default(SessionId).ToString()));
    }

    [Fact]
    public void Default_nano_id_equals_one_built_from_its_empty_value()
    {
        Assert.Equal(default, new SessionId(default(SessionId).Value));
    }

    // ---- Equality, ordering ----------------------------------------------------------------------------------------

    [Fact]
    public void Equality_follows_the_value_for_records_and_plain_structs()
    {
        Assert.True(new UserId(Sample) == new UserId(Sample));
        Assert.True(new UserId(Sample) != UserId.New());
        Assert.True(new AccountId(Sample) == new AccountId(Sample));
        Assert.True(new AccountId(Sample) != AccountId.New());
        Assert.True(new AccountId(Sample).Equals((object)new AccountId(Sample)));
        Assert.False(new AccountId(Sample).Equals((object)new UserId(Sample)));
        Assert.Equal(new AccountId(Sample).GetHashCode(), new AccountId(Sample).GetHashCode());
        Assert.Equal(new UserId(Sample).GetHashCode(), new UserId(Sample).GetHashCode());
    }

    [Fact]
    public void Nano_id_equality_is_ordinal()
    {
        Assert.Equal(new SessionId("V1StGXR8_Z5jdHi6B-myT"), new SessionId("V1StGXR8_Z5jdHi6B-myT"));
        Assert.NotEqual(new SessionId("V1StGXR8_Z5jdHi6B-myT"), new SessionId("v1StGXR8_Z5jdHi6B-myT"));
    }

    [Fact]
    public void Ids_can_be_dictionary_keys()
    {
        var id = UserId.New();
        var dictionary = new Dictionary<UserId, string> { [id] = "found" };

        Assert.Equal("found", dictionary[UserId.Parse(id.ToString())]);
    }

    [Fact]
    public void Time_ordered_ids_sort_in_creation_order()
    {
        AssertSortsInCreationOrder(UserId.New);
        AssertSortsInCreationOrder(EventId.New);
        AssertSortsInCreationOrder(JobId.New);
        AssertSortsInCreationOrder(AccountId.New);
    }

    private static void AssertSortsInCreationOrder<T>(Func<T> create)
        where T : struct, IComparable<T>
    {
        var created = Enumerable.Range(0, 5000).Select(_ => create()).ToList();

        Assert.Equal(created, created.OrderBy(id => id).ToList());
    }

    [Fact]
    public void Ordering_matches_the_order_of_the_text()
    {
        var ids = Enumerable.Range(0, 200).Select(_ => OrderId.New()).ToList();

        Assert.Equal(
            ids.Select(id => id.ToString()).OrderBy(text => text, StringComparer.Ordinal),
            ids.OrderBy(id => id).Select(id => id.ToString()));
    }

    [Fact]
    public void Comparison_operators_and_IComparable_agree()
    {
        var first = UserId.New();
        var second = UserId.New();

        Assert.True(first < second);
        Assert.True(first <= second);
        Assert.True(second > first);
        Assert.True(second >= first);
        Assert.True(first.CompareTo(second) < 0);
        Assert.True(((IComparable)second).CompareTo(first) > 0);
        Assert.Equal(1, ((IComparable)first).CompareTo(null));
        Assert.Throws<ArgumentException>(() => ((IComparable)first).CompareTo("not an id"));
    }

    [Fact]
    public void Nano_ids_compare_ordinally()
    {
        var low = new SessionId("A1StGXR8_Z5jdHi6B-myT");
        var high = new SessionId("a1StGXR8_Z5jdHi6B-myT");

        Assert.True(low < high);
        Assert.True(high > low);
    }

    // ---- Interfaces and metadata ----------------------------------------------------------------------------------------

    [Fact]
    public void Ids_expose_their_raw_value_through_the_interface()
    {
        Assert.Equal(Sample, ValueOf<UserId, Guid>(new UserId(Sample)));
        Assert.Equal("V1StGXR8_Z5jdHi6B-myT", ValueOf<SessionId, string>(new SessionId("V1StGXR8_Z5jdHi6B-myT")));
        Assert.IsAssignableFrom<ITypedId>(new UserId(Sample));
    }

    private static TValue ValueOf<TId, TValue>(TId id)
        where TId : struct, ITypedId<TId, TValue>
        where TValue : notnull
        => id.Value;

    [Fact]
    public void Witness_members_create_and_parse_through_default()
    {
        // This is how the JSON and EF Core converters reach the generated code from generic code.
        var created = NewThroughWitness<UserId>();

        Assert.False(created.IsEmpty);
        Assert.True(TryParseThroughWitness<UserId>(created.ToString(), out var parsed));
        Assert.Equal(created, parsed);
        Assert.False(TryParseThroughWitness<UserId>("junk", out _));
    }

    private static T NewThroughWitness<T>()
        where T : struct, ITypedId<T>
        => default(T).NewId();

    private static bool TryParseThroughWitness<T>(string text, out T id)
        where T : struct, ITypedId<T>
        => default(T).TryParseId(text, out id);

    [Fact]
    public void Metadata_describes_each_id()
    {
        var user = TypedIdMetadata.Get(typeof(UserId));
        Assert.Equal("usr_", user.Prefix);
        Assert.Equal(BackingTypes.UUIDv7, user.BackingType);
        Assert.Equal(typeof(Guid), user.ValueType);
        Assert.Equal(32, user.ValueTextLength);
        Assert.Equal(36, user.TextLength);

        var ulid = TypedIdMetadata.Get(typeof(EventId));
        Assert.Equal(BackingTypes.ULID, ulid.BackingType);
        Assert.Equal(26, ulid.ValueTextLength);

        var nano = TypedIdMetadata.Get(typeof(SessionId));
        Assert.Equal(typeof(string), nano.ValueType);
        Assert.Equal(21, nano.ValueTextLength);

        Assert.Equal(string.Empty, TypedIdMetadata.Get(typeof(PlainId)).Prefix);
    }

    [Fact]
    public void Metadata_sees_through_nullable_and_ignores_other_types()
    {
        Assert.Same(TypedIdMetadata.Get(typeof(UserId)), TypedIdMetadata.Find(typeof(UserId?)));
        Assert.Null(TypedIdMetadata.Find(typeof(Guid)));
        Assert.Null(TypedIdMetadata.Find(typeof(string)));
        Assert.Throws<ArgumentException>(() => TypedIdMetadata.Get(typeof(int)));
    }

    [Fact]
    public void Prefix_constants_match_the_attribute()
    {
        Assert.Equal("usr_", UserId.Prefix);
        Assert.Equal(UserId.Prefix, TypedIdMetadata.Get(typeof(UserId)).Prefix);
        Assert.Equal(Outer.Inner.NestedId.Prefix, TypedIdMetadata.Get(typeof(Outer.Inner.NestedId)).Prefix);
        Assert.Matches("^[0-9a-z]{26}$", JobId.New().ToString());
    }
}

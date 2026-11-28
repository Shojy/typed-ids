using TypedIds.Internal;
using TypedIds.Tests.Fixtures;

namespace TypedIds.Tests;

public class ClassIdTests
{
    private static readonly Guid Sample = new("c171ad2d-be95-4ebb-a0f8-ac3eabf88a51");

    // ---- Text format --------------------------------------------------------------------------------------------

    [Fact]
    public void Guid_backed_classes_are_the_prefix_then_lowercase_hex_without_hyphens()
    {
        Assert.Equal("cus_c171ad2dbe954ebba0f8ac3eabf88a51", new CustomerId(Sample).ToString());
        Assert.Equal("shp_c171ad2dbe954ebba0f8ac3eabf88a51", new ShipmentId(Sample).ToString());
    }

    [Fact]
    public void Every_backing_writes_its_own_text_form_for_classes_and_record_classes()
    {
        Assert.Matches("^cus_[0-9a-f]{32}$", CustomerId.New().ToString());          // class, UUIDv7 by default
        Assert.Equal('7', CustomerId.New().ToString()[4 + 12]);
        Assert.Matches("^shp_[0-9a-f]{32}$", ShipmentId.New().ToString());          // record, UUIDv4
        Assert.Equal('4', ShipmentId.New().ToString()[4 + 12]);
        Assert.Matches("^inv_[0-9a-hjkmnp-tv-z]{26}$", InvoiceId.New().ToString()); // record, ULID
        Assert.Matches("^[0-9a-hjkmnp-tv-z]{26}$", UnprefixedClassId.New().ToString());
        Assert.Matches("^cpn_[A-Za-z0-9_-]{21}$", CouponId.New().ToString());       // class, Nano ID
        Assert.Matches("^tkn_[A-Za-z0-9_-]{21}$", TokenId.New().ToString());        // record, Nano ID
        Assert.Matches("^[0-9a-f]{32}$", InternalClassId.New().ToString());
        Assert.Matches("^ncl_[0-9a-f]{32}$", Outer.Holder.NestedClassId.New().ToString());
    }

    // ---- Parsing ----------------------------------------------------------------------------------------------------

    [Fact]
    public void Every_class_round_trips_through_text()
    {
        AssertRoundTrip(CustomerId.New(), CustomerId.Parse, CustomerId.TryParse);
        AssertRoundTrip(InvoiceId.New(), InvoiceId.Parse, InvoiceId.TryParse);
        AssertRoundTrip(ShipmentId.New(), ShipmentId.Parse, ShipmentId.TryParse);
        AssertRoundTrip(CouponId.New(), CouponId.Parse, CouponId.TryParse);
        AssertRoundTrip(TokenId.New(), TokenId.Parse, TokenId.TryParse);
        AssertRoundTrip(UnprefixedClassId.New(), UnprefixedClassId.Parse, UnprefixedClassId.TryParse);
    }

    private delegate bool TryParseDelegate<T>(string? text, out T? result);

    private static void AssertRoundTrip<T>(T id, Func<string, T> parse, TryParseDelegate<T> tryParse)
        where T : class, IEquatable<T>
    {
        var text = id.ToString()!;

        Assert.Equal(id, parse(text));
        Assert.True(tryParse(text, out var parsed));
        Assert.Equal(id, parsed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("cus_")]
    [InlineData("c171ad2dbe954ebba0f8ac3eabf88a51")]
    [InlineData("ord_c171ad2dbe954ebba0f8ac3eabf88a51")]
    [InlineData("cus_c171ad2d-be95-4ebb-a0f8-ac3eabf88a51")]
    public void TryParse_returns_false_and_null_for_text_that_is_not_an_id(string? text)
    {
        Assert.False(CustomerId.TryParse(text, out var id));
        Assert.Null(id);
    }

    [Fact]
    public void Parse_names_the_type_and_the_prefix_in_its_error()
    {
        var error = Assert.Throws<FormatException>(() => CustomerId.Parse("ord_c171ad2dbe954ebba0f8ac3eabf88a51"));

        Assert.Contains("CustomerId", error.Message);
        Assert.Contains("cus_", error.Message);
        Assert.Throws<ArgumentNullException>(() => CustomerId.Parse(null!));
    }

    [Fact]
    public void Nano_id_classes_validate_what_they_are_given()
    {
        Assert.Throws<ArgumentNullException>(() => new CouponId(null!));
        Assert.Throws<ArgumentException>(() => new CouponId("too short"));
        Assert.Equal("V1StGXR8_Z5jdHi6B-myT", new CouponId("V1StGXR8_Z5jdHi6B-myT").Value);
        Assert.False(CouponId.TryParse("cpn_V1StGXR8_Z5jdHi6B-my", out _));
        Assert.False(CouponId.TryParse("CPN_V1StGXR8_Z5jdHi6B-myT", out _));
    }

#if NET7_0_OR_GREATER
    [Fact]
    public void Classes_implement_IParsable_where_the_framework_has_it()
    {
        Assert.Equal(new CustomerId(Sample), ParseGeneric<CustomerId>("cus_c171ad2dbe954ebba0f8ac3eabf88a51"));
        Assert.Equal(new InvoiceId(new Guid("01565e7a-6a3f-64a5-5af0-bd6a6a1b3ca3")), ParseGeneric<InvoiceId>(new InvoiceId(new Guid("01565e7a-6a3f-64a5-5af0-bd6a6a1b3ca3")).ToString()));
        Assert.Equal("V1StGXR8_Z5jdHi6B-myT", ParseGeneric<CouponId>("cpn_V1StGXR8_Z5jdHi6B-myT").Value);
        Assert.Null(TryParseGeneric<CustomerId>("nope"));
        Assert.Throws<FormatException>(() => ParseGeneric<CustomerId>("nope"));
    }

    private static T ParseGeneric<T>(string text) where T : IParsable<T> => T.Parse(text, null);

    private static T? TryParseGeneric<T>(string text) where T : class, IParsable<T>
        => T.TryParse(text, null, out var result) ? result : null;
#endif

    // ---- Empty, and null --------------------------------------------------------------------------------------

    [Fact]
    public void Empty_is_the_all_zero_id_and_is_one_shared_instance()
    {
        Assert.True(CustomerId.Empty.IsEmpty);
        Assert.Same(CustomerId.Empty, CustomerId.Empty);
        Assert.Equal("cus_00000000000000000000000000000000", CustomerId.Empty.ToString());
        Assert.Equal("inv_00000000000000000000000000", InvoiceId.Empty.ToString());
        Assert.Equal("cpn_000000000000000000000", CouponId.Empty.ToString());
        Assert.Equal(Guid.Empty, CustomerId.Empty.Value);
        Assert.False(CustomerId.New().IsEmpty);
        Assert.False(CouponId.New().IsEmpty);
    }

    [Fact]
    public void Empty_round_trips_and_equals_an_id_built_from_zeros()
    {
        Assert.Equal(CustomerId.Empty, CustomerId.Parse(CustomerId.Empty.ToString()));
        Assert.Equal(CustomerId.Empty, new CustomerId(Guid.Empty));
        Assert.Equal(CouponId.Empty, CouponId.Parse(CouponId.Empty.ToString()));
        Assert.Equal(InvoiceId.Empty, new InvoiceId(Guid.Empty));
    }

    [Fact]
    public void Null_is_not_the_empty_id()
    {
        CustomerId? none = null;

        Assert.True(none != CustomerId.Empty);
        Assert.False(none == CustomerId.Empty);
        Assert.True(none == null);
    }

    // ---- Equality ----------------------------------------------------------------------------------------------------

    [Fact]
    public void Plain_classes_and_record_classes_compare_by_value()
    {
        Assert.True(new CustomerId(Sample) == new CustomerId(Sample));       // plain class
        Assert.True(new CustomerId(Sample) != CustomerId.New());
        Assert.True(new CustomerId(Sample).Equals((object)new CustomerId(Sample)));
        Assert.Equal(new CustomerId(Sample).GetHashCode(), new CustomerId(Sample).GetHashCode());

        Assert.True(new ShipmentId(Sample) == new ShipmentId(Sample));       // record class
        Assert.True(new ShipmentId(Sample) != ShipmentId.New());
        Assert.True(new ShipmentId(Sample).Equals((object)new ShipmentId(Sample)));
        Assert.Equal(new ShipmentId(Sample).GetHashCode(), new ShipmentId(Sample).GetHashCode());
    }

    [Fact]
    public void Equality_handles_null_on_either_side()
    {
        CustomerId? none = null;
        CustomerId some = CustomerId.New();
        ShipmentId? noRecord = null;
        ShipmentId someRecord = ShipmentId.New();

        Assert.False(some == none);
        Assert.False(none == some);
        Assert.True(some != none);
        Assert.False(some.Equals(null));
        Assert.False(someRecord == noRecord);
        Assert.True(noRecord != someRecord);
        Assert.False(someRecord.Equals(null));
    }

    [Fact]
    public void A_class_id_is_not_equal_to_another_type_with_the_same_value()
    {
        Assert.False(new CustomerId(Sample).Equals((object)new ShipmentId(Sample)));
        Assert.False(new ShipmentId(Sample).Equals((object)new CustomerId(Sample)));
    }

    [Fact]
    public void Nano_id_classes_compare_ordinally_by_value()
    {
        Assert.Equal(new CouponId("V1StGXR8_Z5jdHi6B-myT"), new CouponId("V1StGXR8_Z5jdHi6B-myT"));
        Assert.NotEqual(new CouponId("V1StGXR8_Z5jdHi6B-myT"), new CouponId("v1StGXR8_Z5jdHi6B-myT"));
        Assert.Equal(new TokenId("V1StGXR8_Z5jdHi6B-myT"), new TokenId("V1StGXR8_Z5jdHi6B-myT"));
        Assert.NotEqual(new TokenId("V1StGXR8_Z5jdHi6B-myT"), new TokenId("v1StGXR8_Z5jdHi6B-myT"));
    }

    [Fact]
    public void Class_ids_work_as_dictionary_keys_and_set_members()
    {
        var id = CustomerId.New();
        var dictionary = new Dictionary<CustomerId, string> { [id] = "found" };
        var set = new HashSet<ShipmentId> { new(Sample), new(Sample) };

        Assert.Equal("found", dictionary[CustomerId.Parse(id.ToString())]);
        Assert.Single(set);
    }

    // ---- Ordering ---------------------------------------------------------------------------------------------------

    [Fact]
    public void Time_ordered_class_ids_sort_in_creation_order()
    {
        AssertSortsInCreationOrder(CustomerId.New);
        AssertSortsInCreationOrder(InvoiceId.New);
        AssertSortsInCreationOrder(UnprefixedClassId.New);
    }

    private static void AssertSortsInCreationOrder<T>(Func<T> create)
        where T : class, IComparable<T>
    {
        var created = Enumerable.Range(0, 5000).Select(_ => create()).ToList();

        Assert.Equal(created, created.OrderBy(id => id).ToList());
    }

    [Fact]
    public void Null_sorts_before_every_id()
    {
        var first = CustomerId.New();
        var second = CustomerId.New();

        var sorted = new CustomerId?[] { second, null, first }.OrderBy(id => id).ToArray();

        Assert.Null(sorted[0]);
        Assert.Same(first, sorted[1]);
        Assert.Same(second, sorted[2]);
    }

    [Fact]
    public void Comparison_operators_agree_with_CompareTo_including_null()
    {
        var first = CustomerId.New();
        var second = CustomerId.New();
        CustomerId? none = null;

        Assert.True(first < second);
        Assert.True(first <= second);
        Assert.True(second > first);
        Assert.True(second >= first);

        Assert.True(none < first);
        Assert.True(none <= first);
        Assert.False(none > first);
        Assert.False(none >= first);
        Assert.False(first < none);
        Assert.False(first <= none);
        Assert.True(first > none);
        Assert.True(first >= none);

        CustomerId? alsoNone = null;
        Assert.False(none < alsoNone);
        Assert.True(none <= alsoNone);
        Assert.False(none > alsoNone);
        Assert.True(none >= alsoNone);

        Assert.Equal(1, first.CompareTo(null));
        Assert.Equal(1, ((IComparable)first).CompareTo(null));
        Assert.True(((IComparable)second).CompareTo(first) > 0);
        Assert.Throws<ArgumentException>(() => ((IComparable)first).CompareTo("not an id"));
    }

    [Fact]
    public void Record_classes_order_the_same_way()
    {
        var first = InvoiceId.New();
        var second = InvoiceId.New();
        InvoiceId? none = null;

        Assert.True(first < second);
        Assert.True(none < first);
        Assert.True(first > none);
        Assert.Equal(1, first.CompareTo(null));
    }

    // ---- Witness and metadata ------------------------------------------------------------------------------------------

    [Fact]
    public void The_witness_is_the_empty_instance_for_a_class_and_default_for_a_struct()
    {
        Assert.Same(CustomerId.Empty, TypedIdSupport.GetWitness<CustomerId>());
        Assert.Same(InvoiceId.Empty, TypedIdSupport.GetWitness<InvoiceId>());
        Assert.Same(CouponId.Empty, TypedIdSupport.GetWitness<CouponId>());
        Assert.Equal(default(UserId), (UserId)TypedIdSupport.GetWitness<UserId>());
    }

    [Fact]
    public void The_witness_is_available_before_the_class_has_ever_been_used()
    {
        // NeverTouchedId appears in no other test, so this is the first time anything asks for it.
        // GetWitness has to run the class's static initialiser itself.
        var witness = TypedIdSupport.GetWitness<NeverTouchedId>();

        Assert.True(witness.IsEmpty);
        Assert.Same(NeverTouchedId.Empty, witness);
    }

    [Fact]
    public void Generic_code_can_create_and_parse_class_ids_through_the_witness()
    {
        var created = NewThroughWitness<CustomerId>();

        Assert.False(created.IsEmpty);
        Assert.True(TryParseThroughWitness<CustomerId>(created.ToString(), out var parsed));
        Assert.Equal(created, parsed);
        Assert.False(TryParseThroughWitness<CustomerId>("junk", out var failed));
        Assert.Null(failed);
    }

    private static T NewThroughWitness<T>()
        where T : ITypedId<T>
        => TypedIdSupport.GetWitness<T>().NewId();

    private static bool TryParseThroughWitness<T>(string text, out T? id)
        where T : ITypedId<T>
        => TypedIdSupport.GetWitness<T>().TryParseId(text, out id);

    [Fact]
    public void Class_ids_expose_their_value_and_metadata()
    {
        Assert.Equal(Sample, ValueOf<CustomerId, Guid>(new CustomerId(Sample)));
        Assert.Equal("V1StGXR8_Z5jdHi6B-myT", ValueOf<CouponId, string>(new CouponId("V1StGXR8_Z5jdHi6B-myT")));

        var metadata = TypedIdMetadata.Get(typeof(CustomerId));
        Assert.Equal("cus_", metadata.Prefix);
        Assert.Equal(typeof(Guid), metadata.ValueType);
        Assert.Equal(BackingTypes.ULID, TypedIdMetadata.Get(typeof(InvoiceId)).BackingType);
        Assert.Equal(typeof(string), TypedIdMetadata.Get(typeof(TokenId)).ValueType);
        Assert.Equal(25, TypedIdMetadata.Get(typeof(CouponId)).TextLength);
        Assert.Equal("cus_", CustomerId.Prefix);
    }

    private static TValue ValueOf<TId, TValue>(TId id)
        where TId : ITypedId<TId, TValue>
        where TValue : notnull
        => id.Value;
}

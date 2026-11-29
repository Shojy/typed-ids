# ID formats

How each backing type is generated, written and read. The rules are enforced by tests in `tests\TypedIds.Tests`.

## Text form

`ToString()` is the prefix followed by the value. The prefix is used exactly as given in the attribute.

| Backing | Value text | Length | Case on output | Case accepted on input |
|---------|------------|--------|----------------|------------------------|
| UUIDv7 | Hex digits, no hyphens | 32 | lowercase | either |
| UUIDv4 | Hex digits, no hyphens | 32 | lowercase | either |
| ULID | Crockford base 32 | 26 | lowercase | either |
| Nano ID | `A-Za-z0-9_-` | 21 | as generated | case-sensitive |

The prefix is matched case-sensitively and exactly once, at the start. Text of the wrong length, with the wrong prefix, or with a character outside the alphabet is rejected. The hyphenated GUID form is rejected.

```text
usr_01a2243636b571e4a536c7dbd827d394      UUIDv7, prefix "usr_"
ord_c171ad2dbe954ebba0f8ac3eabf88a51      UUIDv4
evt_01aryz6s41tsv4rrffq69g5fav            ULID
ses_V1StGXR8_Z5jdHi6B-myT                 Nano ID
c171ad2dbe954ebba0f8ac3eabf88a51          UUIDv4, no prefix
```

## Parsing is lenient about version

Parsing a UUID-backed ID accepts any 128-bit value in the right shape. It does not check that a `UUIDv7` ID really carries version 7. The backing type controls how IDs are *generated*, which keeps data from other systems readable.

## Generation

| Backing | Algorithm |
|---------|-----------|
| UUIDv7 | RFC 9562 version 7: 48-bit Unix millisecond timestamp, a 12-bit counter, 62 random bits. Strictly increasing within one process |
| UUIDv4 | `Guid.NewGuid()` |
| ULID | 48-bit Unix millisecond timestamp and 80 random bits. IDs in the same millisecond differ by exactly one, as the ULID specification describes |
| Nano ID | 21 characters from the URL-safe alphabet, chosen with a cryptographic random source |

`Guid.CreateVersion7()` is not used because it does not order IDs created inside one millisecond. See [ADR 0002](../decisions/0002-id-text-formats.md).

UUIDv7, ULID and Nano ID randomness comes from `RandomNumberGenerator` on every target framework. UUIDv4 uses `Guid.NewGuid()`, which is backed by the operating system's cryptographic generator.

## Ordering

`CompareTo`, `<` and the other operators compare the raw value:

- A `Guid` is compared as 16 unsigned big-endian bytes, which is the order of its hex text. This is **not** `Guid.CompareTo`, which compares some groups as signed numbers on older frameworks.
- A Nano ID is compared ordinally.

So UUIDv7 and ULID IDs sort in creation order, and sorting by `ToString()` with an ordinal comparer gives the same order.

## Storing a ULID

A ULID is 128 bits, held in a `Guid` whose big-endian bytes are the ULID's bytes. Its hex text is therefore the hex of the ULID, and it sorts the same way. The `Guid` is not a valid UUID in the sense of RFC 9562, so do not hand it to code that inspects the version bits.

## Converting to and from a Guid

UUIDv7, UUIDv4 and ULID IDs have `FromGuid(Guid id)` and `AsGuid()`. A Nano ID has neither, because it has no `Guid`.

| Operation | Result |
|-----------|--------|
| `FromGuid(g)` | An ID wrapping `g`. Nothing is checked, so any version is accepted and `Guid.Empty` gives the empty ID |
| `AsGuid()` | The raw `Guid`, without the prefix. The same as `Value` |

For a UUID the `Guid` is the usual one: `FromGuid(g).ToString()` is the prefix followed by `g.ToString("N")`.

For a ULID the `Guid` holds the ULID's 16 bytes in order, most significant first. Its `ToString("N")` is therefore the hex of the ULID, and its first 12 hex digits are the 48-bit millisecond timestamp. This is a layout chosen so that text, bytes and creation order agree. It is not the byte order that `Guid.ToByteArray()` produces, so a system that converts a ULID to a `Guid` by a different rule will not get the same `Guid`.

## Empty values

The all-zero ID is the "no ID" value. For a struct it is `default`. A class has no `default` instance, so it has a shared `Empty` instance, and `null` means there is no ID object at all. `Empty` is a real value that is saved, parsed and compared like any other, and it is never treated as unset.

| Backing | `default` reads as |
|---------|--------------------|
| UUID, ULID | All zeros: `usr_00000000000000000000000000000000` |
| Nano ID | 21 zeros: `ses_000000000000000000000` |

An empty ID round-trips through text and JSON. A Nano ID constructed from a string must be valid, and 21 zeros is valid, so `new SessionId(default(SessionId).Value) == default`. For a class, `new CouponId(CouponId.Empty.Value)` equals `CouponId.Empty`.

## Null (classes only)

- Equality: `null == null` is true, and a null ID equals no other ID.
- Ordering: `null` sorts before every ID. `CompareTo(null)` is 1.
- Text: `TryParse` sets its `out` parameter to `null` on failure. `Parse(null)` throws `ArgumentNullException`.
- JSON: `null` reads as `null` and is written as `null`.

## Type conversion

`TypeDescriptor.GetConverter` returns `TypedIdTypeConverter<T>` for every ID, for every backing and declaration form.

- It converts from `string` only, and to `string` (the text form above, prefix included). It does not convert from `Guid` or numbers.
- White space around the text is ignored. The match is otherwise the one `TryParse` makes, so an ID with another type's prefix, and an empty string, are not valid.
- Invalid text throws `FormatException`. For `T?` of a struct ID, an empty string reads as `null`.
- `[TypedId(..., DisableTypeConverter = true)]` leaves the converter off the ID. The property is optional and `false` by default. An ID that already carries its own `[TypeConverter]` gets no second one, whatever the property says.

## Prefix rules

- Up to 64 characters.
- Letters, digits, `_`, `-`, `.` and `:`.
- Empty is allowed and is the default.
- Nothing stops two ID types sharing a prefix, but then text from one parses as the other. Use distinct prefixes.

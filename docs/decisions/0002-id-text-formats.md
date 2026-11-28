# 0002: ID text formats and backing types
Status: accepted
Date: 2026-11-28

## Context
IDs need a string form for JSON, URLs and logs. The brief set the default: the prefix, then the GUID in lowercase without hyphens, for example `usr_c171ad2dbe954ebba0f8ac3eabf88a51`, with UUIDv7 as the default backing. UUIDv4, ULID and Nano ID are also required.

## Decision
- **Prefix:** used exactly as written in the attribute, separator included. It is not trimmed or extended.
- **UUIDv7 and UUIDv4:** 32 lowercase hex digits. Hex is also accepted in upper case on input.
- **ULID:** 26 lowercase Crockford base 32 characters, so it matches the lowercase of the hex forms. Upper case is accepted on input. The look-alike aliases (I, L, O) are rejected.
- **Nano ID:** 21 characters from `A-Za-z0-9_-`, the standard size and alphabet.
- **Storage:** UUID and ULID values are held in a `Guid`. A ULID's 16 bytes are laid into the `Guid` in big-endian order, so the hex text, the byte order and the creation order all agree. A Nano ID is held in a `string`.
- **UUIDv7 is generated in the library**, not with `Guid.CreateVersion7()`. The built-in method does not order IDs created within one millisecond, which a test in this repository showed with a burst of 2,000. The library's version uses the RFC 9562 counter, so IDs from one process are strictly increasing, and it behaves the same on every target framework, including those that have no `CreateVersion7`.
- **Ordering** compares unsigned big-endian bytes. `Guid.CompareTo` compares some groups as signed numbers on .NET Framework.
- **`default` is "no ID".** It reads as all zeros. A `default` Nano ID reads as 21 zeros, which is a valid Nano ID, so every ID, empty or not, survives a text round trip.
- **Parsing is lenient about version.** A UUIDv7 ID accepts any well-formed 128-bit value, so data created elsewhere stays readable.

## Consequences
- Easier: one rule, "prefix then value", for every backing type. Sorting the text sorts by creation time for UUIDv7 and ULID.
- Harder: ULID text differs from other ULID libraries in case. Parsing accepts both, but comparing output with another tool's means lowercasing it.
- A ULID held in a `Guid` is not a valid RFC 9562 UUID, and must not be passed to code that reads the version bits.

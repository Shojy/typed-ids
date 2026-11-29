# 0008: A TypeConverter on every ID
Status: accepted
Date: 2026-11-29

## Context
Code that has to read a value from text without knowing its type asks `TypeDescriptor.GetConverter` for a `TypeConverter`. Typed IDs had none, so `TypeDescriptor` could not read them. In practice:
- ASP.NET Core Identity reads its keys from text (`UserStoreBase.ConvertIdFromString`), so `FindByIdAsync` and `GetUserAsync` failed for `IdentityUser<TId>`.
- MVC and Razor Pages bind form, query and route values to a property through the converter, so a page model with an ID property did not bind.
- The configuration binder reads settings the same way.

Each consumer had to write the same small converter and put it on each ID. This came up when the package was first used as an Identity key, where that converter had to be written by hand.

## Decision
- **The converter** is `TypedIds.ComponentModel.TypedIdTypeConverter<TId>`, in the runtime library next to the JSON converter. It converts from `string` to the ID and nothing else. Writing uses `ToString()`, which the base `TypeConverter` already does for `string`.
- **It uses the witness** (ADR 0003, ADR 0006), through `TypedIdSupport.GetWitness<TId>()`, as the JSON converter does. It needs no static abstract members, so `TId` carries no constraint and it works on `netstandard2.0`. It does not require `IParsable<T>`, which a consumer on an old language version does not get.
- **The generator writes the attribute** `[TypeConverter(typeof(TypedIdTypeConverter<T>))]` for every ID, the same way it writes `[JsonConverter]`. It checks that `TypeConverterAttribute` and the converter are accessible first.
- **It can be turned off.** `TypedIdAttribute.DisableTypeConverter` is an optional named property, `false` by default, so `[TypedId("usr_", DisableTypeConverter = true)]` leaves the attribute off. It is a property rather than a constructor argument so it needs no overload and reads clearly at the call site. The generator reads it from the attribute's named arguments. Everything else about the ID is unchanged, and `[JsonConverter]` has no such switch.
- **An author's own `[TypeConverter]` wins.** `TypeConverterAttribute` cannot be applied twice (CS0579), so if the ID already carries one, on any part of the type, the generator writes none. This keeps existing code compiling after an upgrade.
- **Invalid text throws `FormatException`**, with the type's name and the text, as `Guid`'s converter does.
- **Only text converts.** An ID is not read from a `Guid` or a number: `FromGuid` says that in the code, where a converter would hide it.

## Consequences
- Easier: an ID works as an Identity key and as a bound property with no code of its own.
- Easier: nothing to register, and no option that has to be set.
- Harder: every ID now has an attribute that reflection-based code can see. It costs nothing until `TypeDescriptor` is asked.
- An author who wants no type converter sets `DisableTypeConverter`, and one who wants a different one writes their own `[TypeConverter]`. Either way the generator stays out of the way.

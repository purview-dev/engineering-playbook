# Choosing the shape of a closed set

Stop at the first row that fits. Each row says what goes wrong if you pick the row below it instead.

## 1. `enum` — names with no data

```csharp
public enum VerificationTier { Unit, Integration, EndToEnd }
```

Use when every case is a name and nothing more, and the value is stored or serialised by name. A
hierarchy instead allocates an object to carry nothing. An `enum` switch keeps a default arm that throws
`UnreachableException`, because closed enums are not in C# 15 and the compiler cannot prove an `enum`
switch exhaustive.

## 2. `closed` record hierarchy — this assembly's own types

```csharp
public closed record Enforcement
{
	public string Describe() =>
		this switch
		{
			EnforcedBy enforced => $"enforced by {enforced.Mechanism}",
			ReviewObligation => "a review obligation",
		};
}

public sealed record EnforcedBy(string Mechanism) : Enforcement;

public sealed record ReviewObligation : Enforcement;
```

Use when the cases are written for this set, live in this assembly, and share members or behaviour.
`closed` makes the base implicitly abstract and restricts its direct descendants to this assembly, so the
switch above needs no discard. Mark an intermediate descendant `closed` too if its own descendants form a
set. A union instead loses the shared members: you cannot call a member common to a union's cases
without switching first.

## 3. The `union` keyword — existing types, created rarely

```csharp
[GenerateResult]
public readonly union ConventionError(ConventionTitleMissing, ConventionTitleTooLong);

public readonly record struct ConventionTitleMissing;

public readonly record struct ConventionTitleTooLong(int Length);
```

Use when the cases are separate types and a value is created once per operation — an error, an outcome
returned at the end of a call. The keyword boxes value-type cases, and for a value created this rarely
that costs nothing worth measuring. A union may include another union as a case
(`RegisterTenantError(TenantError, BillingError)`); prefer that to a record that wraps a union.

## 4. `[GenerateUnion]` — created per item, on a hot path

```csharp
using Purview.Unions;

[GenerateUnion(typeof(Parsed), typeof(PartiallyParsed), typeof(ParseFailed))]
public readonly partial struct ParseState;
```

Use when a value is created for every file, row, message or request, or its value-type cases are matched
in a loop. The generator emits typed storage, `HasValue` and `TryGetValue`, so construction, `is` and
`switch` do not box; only reading `.Value` does. `[GenerateResult]` reads the `typeof` list, so the same
type can be an error union. Prove the change with an allocation test
(`GC.GetAllocatedBytesForCurrentThread()` around the hot loop) rather than assuming it.

## Not a shape: faked closure

An `abstract` record with a private constructor, or a marker interface implemented by records, gives no
exhaustiveness. Replace it with row 2 or row 3.

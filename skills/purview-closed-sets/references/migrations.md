# Migrating to closed sets

Three migrations, in the order that makes each one safe for the next.

## 1. Faked closure becomes `closed`

```csharp
// Before: closed by convention only.
abstract record ExportCell
{
	ExportCell() { }
	internal sealed record Text(string? Value) : ExportCell;
	internal sealed record Day(DateOnly? Value) : ExportCell;
}

// After: closed by the compiler.
closed record ExportCell
{
	internal sealed record Text(string? Value) : ExportCell;
	internal sealed record Day(DateOnly? Value) : ExportCell;
}
```

Remove the private constructor; `closed` does its job. An `internal` set may keep its cases nested; a
public one moves them to top-level types in the same file (`CA1034`). Build: nothing changes yet, because
the switches still have their discard arms.

## 2. Discard arms become explicit arms

```csharp
// Before: a new cell kind falls through to an empty cell.
ExportCell.Day { Value: { } day } => day.ToString("yyyy-MM-dd"),
_ => string.Empty,

// After: the null-valued cases are named, and a new kind fails the build.
ExportCell.Day { Value: { } day } => day.ToString("yyyy-MM-dd"),
ExportCell.Day or ExportCell.Moment => string.Empty,
```

A discard often hides two things at once — a new case, and a case whose data is absent. Name the second
explicitly. Build: every switch the compiler now reports (`CS8509`) is a place that was silently wrong.

## 3. A hot-path keyword union becomes `[GenerateUnion]`

```csharp
// Before: boxes every case, on every item.
public readonly union ParseState(Parsed, PartiallyParsed, ParseFailed);

// After: typed storage; is and switch do not allocate.
[GenerateUnion(typeof(Parsed), typeof(PartiallyParsed), typeof(ParseFailed))]
public readonly partial struct ParseState;
```

Only for a union created per item. Keep error unions on the keyword. Add `Purview.Unions` to
`Directory.Packages.props` with its own version property, and add an allocation test around the hot loop,
run before and after, so the change is measured rather than assumed.

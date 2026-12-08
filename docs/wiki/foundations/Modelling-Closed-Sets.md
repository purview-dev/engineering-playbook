# Modelling Closed Sets

## The rule

A value that is **exactly one of a fixed set of cases** is modelled so the compiler knows the set. C# 15
gives three shapes for it, and `Purview.Unions` adds a fourth; the shape is chosen by what the cases are,
not by taste:

| The cases are… | Use | Example in this repository |
| -- | -- | -- |
| Names with no data, stored or serialised as a name | an `enum` | `VerificationTier` |
| Types this assembly owns, written for this set, sharing data or behaviour | a `closed` record hierarchy | `Enforcement` |
| Existing types combined, created rarely — an error, an outcome at the end of an operation | the `union` keyword | `ConventionError`, `CatalogueError` |
| Created per item on a hot path, or value types matched in a loop | `[GenerateUnion] readonly partial struct` (`Purview.Unions`) | — (see *How it is enforced*) |

Five rules go with the choice:

1. **An expected failure is a value.** It is a case of an error union, returned in a `Result<TValue,
   TError>` or `Result<TError>` with `[GenerateResult]` on the union. An exception is for a programming
   error — a `null` argument, a broken invariant — never for input a person typed. One union per operation
   family, one small `readonly record struct` per case, each named as the fact it reports
   (`ConventionTitleMissing`, never `ConventionTitleMissingError`).
2. **A switch over a closed set is a switch expression, with no discard arm.** No `_`, no `default`. A
   struct union handles empty contents with a `null` arm instead, because a default union holds nothing.
   The discard is what turns "a new case breaks the build" back into "a new case falls through at
   runtime". It must be an *expression*: only a switch expression is checked for exhaustiveness, and a
   switch statement over a union is reported by `IDE0010` instead. An included union is matched in two
   steps — `error is OrderError inner && inner is OrderNotCancellable` — because its cases do not flatten
   into the outer union's.
3. **Never fake closure.** An `abstract` record with a private constructor, or a marker interface, was the
   pre-C# 15 approximation; it gives no exhaustiveness and is replaced by `closed`.
4. **The cases of a public closed set are top-level types, in the same file as the set.** The SDK makes
   an externally visible nested type a build error (`CA1034`). An `internal` hierarchy may nest its cases.
5. **No preview switches.** A `net11.0` project gets C# 15 by default: it sets no `LangVersion`, and never
   `preview` or `EnablePreviewFeatures` without an ADR naming the preview feature it is for. Union
   declarations and `closed` compile against .NET 11 runtime types, so a project that declares them
   targets `net11.0` or later.

## Why

**The keyword boxes.** A `union` declaration compiles to a struct holding one `object?`, so every
value-type case is boxed on construction. That is the right trade for an error — created once, on a path
that is about to stop — and the wrong one for a value created for every file, row or message.
`Purview.Unions` generates the language's custom-union shape instead: typed storage and `TryGetValue`, so
construction, `is` and `switch` do not allocate. Measured in `samples/Acme.Shop`, producing and matching a two-case union
over value types for 10,000 lines allocated 240,000 bytes with the keyword — one 24-byte box a line —
and none with `[GenerateUnion]`; `OrderLineParserTests` asserts the zero. The failure this prevents was
seen in a Purview application whose scanning pipeline declared every per-repository and per-assertion outcome as a keyword
union over `readonly record struct` cases — including cases with no fields at all — and so allocated for
each one. The [unions wiki](https://github.com/purview-dev/unions/blob/main/docs/wiki/Performance.md)
measures the difference.

**A discard deletes the guarantee.** The value of a closed set is that adding a case is a compile error
at every switch that does not handle it. A `_ => …` arm accepts the new case silently; the same
application had an export writer whose `_ => string.Empty` arm would have written an empty cell for any
cell kind added later.

**Preview is a door left open.** `LangVersion=preview` was needed while unions were in preview. Since the
.NET 11 release it only enables whatever the next SDK previews, in a build that otherwise claims to use
released features. `EnablePreviewFeatures` is worse: it marks the whole assembly as requiring preview
features, and `CA2252` then fires on every member a consumer touches — which `results` found made
`Result<TValue, TError>` unusable to a consumer that used no union feature at all.

**An exception for an expected outcome is an untyped return.** The caller cannot see it in the signature,
cannot be made to handle it, and catches it by type name if at all. A result's error union is in the
signature, and the switch over it is exhaustive.

**Which shape, and why not one for everything.** Microsoft's rule of thumb is that unions combine types
you already have and closed hierarchies fit inheritance you own. An `enum` stays right for a name with no
data: closed enums are a separate proposal and are not in C# 15, so an `enum` switch still needs its
default arm — the one place a discard is unavoidable.

## How it is enforced

| Rule | Enforced by |
| -- | -- |
| A switch over a `closed` type or a union handles every case | The compiler: `CS8509` for a missing case, `CS8655` for an unhandled `null`, both errors under the SDK's warnings-as-errors |
| A public closed set's cases are not nested | The SDK's analyzers: `CA1034` is an error |
| No `LangVersion=preview` and no `EnablePreviewFeatures` in `src/`, `templates/` or `samples/` | `LanguageVersionTests`, in this repository |
| Which of the four shapes a set uses, including keyword versus `[GenerateUnion]` | **Review obligation** |
| No discard arm, and no faked closure | **Review obligation** — the compiler accepts both |
| An expected failure is a result rather than an exception | **Review obligation** |

`src/` demonstrates three of the four shapes. `VerificationTier` is an `enum`; `Enforcement` is a
`closed` record with `EnforcedBy` and `ReviewObligation` beside it, and `Enforcement.Describe()` switches
over it with no discard — removing an arm fails the build with `CS8509`; `ConventionError`,
`ConventionIdError` and `CatalogueError` are keyword unions with `[GenerateResult]`, returned by
`Convention.Create`, `ConventionId.Create` and `ConventionCatalogue.RegisterAsync`, while a `null`
argument to the same methods still throws. `src/` does **not** demonstrate `[GenerateUnion]`: nothing in
the reference implementation is created on a hot path, and a generated union with no allocation to save
would be evidence of nothing. The [solution blueprint](Solution-Blueprint.md) sample, which has one,
does.

`src/Directory.Build.props` selects the SDK's `Latest` framework set for the reason in rule 5: the domain
declares unions and a closed hierarchy, which need the .NET 11 runtime types, and the reference
implementation is an application, which takes the newest runtime anyway.

The authorities, for the behaviour this page does not restate:

- [Union types](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/union) and the
  [`closed` modifier](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/closed) — the
  language reference.
- [`unions`](https://github.com/purview-dev/unions) — `[GenerateUnion]`, its surfaces and its `UNI`
  diagnostics; the `purview-unions-*` skills.
- [`results`](https://github.com/purview-dev/results) — `Result<TValue, TError>`, `[GenerateResult]` and
  its `RSG` diagnostics; the `purview-results-*` skills.
- [`zodsharp`](https://github.com/purview-dev/zodsharp) — validation that dispatches on a union's active
  case or a closed class's derived type, and reports a derived type with no schema.
- [Serialising union types](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/union-types)
  — System.Text.Json writes a union's active case; two or more object-shaped cases need `[JsonUnion]`
  with a classifier, and a `closed` hierarchy needs `[JsonPolymorphic]` to serialise polymorphically. A
  wire contract keeps DTOs by default, per [Contracts and Data Exchange](../data/Contracts-And-Data-Exchange.md).

## At your scale

- **A script or a small CLI.** Use the keyword everywhere and an `enum` for names. Nothing is hot enough
  for `[GenerateUnion]` to repay a package reference.
- **A library.** A library that declares a union or a `closed` type targets `net11.0` for it; a library
  that only *returns* `Result` values needs nothing special. Prefer the keyword for its error unions, and
  `[GenerateUnion]` for any union a caller constructs in a loop.
- **An application.** Take all five rules. Audit an existing codebase for the three migrations, in this
  order: an `abstract` record with a private constructor becomes `closed`; a discard arm over a closed
  set becomes explicit arms; a hot-path keyword union over value types becomes `[GenerateUnion]`, with an
  allocation test proving it.

## See also

- [Solution Blueprint](Solution-Blueprint.md) — where a union and its cases live in a project
- [Contracts and Data Exchange](../data/Contracts-And-Data-Exchange.md) — why a wire contract stays a DTO
- [Dependency Versions](Dependency-Versions.md) — why an application takes the latest runtime
- [Worked Examples](../examples/Worked-Examples.md) — the reference implementation these rules describe

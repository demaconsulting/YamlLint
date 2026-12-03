### ScalarResolver

![Rules Structure](RulesView.svg)

#### Purpose

`ScalarResolver` resolves a plain scalar the way a YAML 1.1 loader does, and the way a YAML 1.2 core schema loader does,
so that two spellings of one value compare equal and two values that load differently do not. yamllint loads files with
PyYAML, which follows YAML 1.1, so the data that a file loads to today is the data under these rules; other loaders
follow YAML 1.2, where `yes` is text and `010` is 10. A fix has to keep exactly the data under both readings, except for
what the relaxation of an unsafe rule allows.

#### Data Model

`ScalarResolver` is an internal static partial class with no state. The patterns of the implicit types are compiled
regular expressions that follow the resolver of PyYAML for YAML 1.1 (null, boolean, integer, floating point number,
timestamp, and the merge key) and the core schema of YAML 1.2 for the second reading.

#### Key Methods

**Canonical(value)**: The canonical form of a plain scalar under YAML 1.1.

- *Returns*: a text that starts with the type, such as `null`, `bool:true`, `int:8`, `float:...`, `timestamp:...`,
  `merge`, or `str:` followed by the text. It is meant to be compared, not shown.
- *Preconditions*: `value` is not `null`.

Algorithm, in the order of the resolver of PyYAML: the empty text, `~`, and `null` in three cases are null. `yes`, `no`,
`true`, `false`, `on`, and `off` in the three spellings (lower case, capitalized, upper case) are booleans. A text that
matches the integer pattern is an integer: decimal, binary (`0b`), octal (a leading `0`, so `010` is 8), hexadecimal
(`0x`), or sexagesimal (`1:30`), with underscores ignored, and its value is computed with arbitrary precision, so the
spellings of one number share one form. A text that matches the float pattern is a floating point number; `.inf` and
`.nan` have their own forms, a sexagesimal float is computed, and a spelling that .NET cannot read is compared by its
text. A text that matches the timestamp pattern is compared by its text. The text `<<` is the merge key. Anything else
is a string.

**CanonicalYaml12(value)**: The canonical form of a plain scalar under the core schema of YAML 1.2, in the same notation
as `Canonical`.

- *Returns*: the same kinds of text. Only `true` and `false` in three spellings are booleans (`yes`, `on`, and the like
  are strings); `~`, `null`, and the empty text are null; an integer is decimal (a leading zero is only a leading zero,
  so `010` is 10), `0o` octal, or `0x` hexadecimal, without underscores and without a sexagesimal form; a floating point
  number is the decimal form with an optional exponent, `.inf`, or `.nan`; there are no timestamps, so `2001-01-01` is
  a string; `<<` is the merge key.
- *Preconditions*: `value` is not `null`.

The fixing engine compares both forms of every scalar, so a spelling that is text under one schema and a number under
the other (`1e3`, `0o10`, `1_000`) never changes its data when it is quoted or unquoted.

#### Error Handling

A null value throws `ArgumentNullException` from either method. Every text has a canonical form, so there is no other
failure mode. The unit performs no I/O.

#### Dependencies

N/A - the unit uses only .NET base class library types.

#### Callers

- **DataSnapshot** (fixing subsystem) — compares plain scalars by both canonical forms.
- **LineWrapPlanner** and **QuotedStringsRule** — decide whether a plain scalar may be rewritten as a quoted string, or
  a quoted string as a plain one, without changing its type under either schema.

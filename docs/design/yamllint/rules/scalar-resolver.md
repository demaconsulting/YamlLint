### ScalarResolver

![Rules Structure](RulesView.svg)

#### Purpose

`ScalarResolver` resolves a plain scalar the way a YAML 1.1 loader does, so that two spellings of one value compare
equal and two values that load differently do not. yamllint loads files with PyYAML, which follows YAML 1.1, so the data
that a file loads to today is the data under these rules, and a fix has to keep exactly that.

#### Data Model

`ScalarResolver` is an internal static partial class with no state. The patterns of the implicit types are compiled
regular expressions that follow the resolver of PyYAML: null, boolean, integer, floating point number, timestamp, and
the merge key.

#### Key Methods

**Canonical(value)**: The canonical form of a plain scalar.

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

#### Error Handling

A null value throws `ArgumentNullException`. Every text has a canonical form, so there is no other failure mode. The
unit performs no I/O.

#### Dependencies

N/A - the unit uses only .NET base class library types.

#### Callers

- **DataSnapshot** (fixing subsystem) — compares plain scalars by their canonical form.
- **LineWrapPlanner** — decides whether a plain scalar may be rewritten as a quoted string without changing its type.

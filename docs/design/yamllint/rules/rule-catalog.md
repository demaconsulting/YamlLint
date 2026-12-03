### RuleCatalog

![Rules Structure](RulesView.svg)

#### Purpose

`RuleCatalog` is the single place that knows which lint rules exist. It lists every rule name that yamllint
defines, reports which of them this version implements, and creates a rule from its name and options. It also
holds the small contract that every rule follows: the `ILintRule` interface, the `RuleFinding` value that a rule
reports, the `RuleDescriptor` through which a rule registers itself, and the `RuleCreation` result of creating a
rule.

#### Data Model

`RuleCatalog` is a `public static` class with no mutable state:

- the 23 rule names that yamllint defines, as a fixed array in ordinal order, exposed through a read-only
  wrapper (`Array.AsReadOnly`) so that a caller cannot cast the list back to an array and change the catalog;
- the descriptors of the implemented rules, as a fixed array (one entry per rule unit), and the
  ordinal-ordered list of their identifiers, exposed the same way;
- `RuleDescriptor` (internal record): the rule identifier, a factory
  `Func<IReadOnlyDictionary<string, OptionValue>, RuleCreation>`, the `RuleFixability` of the rule (none by
  default; a rule that implements `IFixableRule` states partial or full), and the `FixSafety` of its fixes (safe by
  default; the rules `truthy`, `octal-values`, `float-values`, and `key-ordering` state unsafe);
- `RuleCreation` (internal immutable class): the created `ILintRule` (or `null`) and the list of option problems;
  it has three outcomes, built through `Success`, `Failure`, and `NotImplemented`, plus `FromReader`, which
  turns an `OptionReader` and a rule factory into the right outcome;
- `ILintRule` (internal interface): `Id` and `Check(SourceDocument)`; a rule that can fix its findings also implements
  `IFixableRule` (see *FixableRule*);
- `RuleFinding` (internal readonly record struct): the 1-based line, the 1-based column, and the message.

Invariants: every implemented identifier is a known name; implemented identifiers are unique; a `RuleCreation`
never holds both a rule and problems.

#### Key Methods

**RuleIds / ImplementedRuleIds**: Return the fixed lists, in ordinal order, as read-only views: casting the result
to `string[]` or `IList<string>` cannot change the catalog (the list reports `IsReadOnly` and rejects writes).

**IsKnown / IsImplemented**: Return whether a name is in the respective list, by binary search with ordinal
comparison, so names are case-sensitive; `null` is not found.

**GetFixability(ruleId)**: Returns the `RuleFixability` that the descriptor of an implemented rule states: none,
partial, or full. It is public, so that the help of a rule and the report of a lint run use the same answer. The value
is none for a name that is not an exact rule identifier, for `null`, for a rule that is known but not implemented, and
for the pseudo rule `syntax`. A test checks that the descriptors state a fixability other than none exactly for the
rules that implement `IFixableRule`, and that exactly one implemented rule, `key-duplicates`, has none: 9 rules are
fixable fully, 13 partially, and 1 is report-only.

**GetFixSafety(ruleId)**: Returns the `FixSafety` that the descriptor of an implemented rule states. It is public, so
that the help of a rule and the report of a lint run use the same answer. The value is `Unsafe` for `truthy`,
`octal-values`, `float-values`, and `key-ordering`, and `Safe` for every other name, including `null`, a name that is
not an exact rule identifier, and a rule without a fix. A test checks that the safety of a descriptor is the safety
of its rule and that a rule with safe fixes declares no data relaxation.

**Create(id, options)**: Creates a rule from its name and the explicitly set options.

- *Parameters*: `string id` — a name from `RuleIds`; `IReadOnlyDictionary<string, OptionValue> options` — the
  options that were set explicitly (rule defaults apply to the others).
- *Returns*: `RuleCreation`.
- *Preconditions*: `id` is a known rule name and neither argument is `null`.
- *Postconditions*: The result holds a rule, or at least one problem, or neither.

Algorithm: (1) reject `null` arguments; (2) throw `ArgumentException` when the name is not known; (3) find the
descriptor with the identifier; (4) when there is one, return what its factory returns; (5) otherwise return
`RuleCreation.NotImplemented()`, which accepts the options without validation. An overload takes the descriptor
list explicitly so that tests can exercise creation independently of which rules are implemented; the public
behavior uses the fixed list.

**RuleCreation.FromReader(reader, build)**: Returns a successful result holding `build()` when the reader found
no problem, otherwise a failed result holding all of the reader's problems; `build` is not called in that case.

#### Error Handling

An unknown rule name is a programming error at this level and throws `ArgumentException` (configuration
validates names first and reports a positioned diagnostic). Invalid options are not exceptions: they are data in
the `RuleCreation` so that every problem can be reported at once. `RuleCreation.Failure` rejects an empty problem
list so that a failure can always be explained. Null arguments throw `ArgumentNullException`.

#### Dependencies

- **RuleOptions** — `OptionValue` for the option dictionary, `OptionReader` for `RuleCreation.FromReader`, and
  `RuleOptionProblem` for the problems.
- **SourceDocument** — the document type that `ILintRule.Check` receives.
- **.NET BCL** — collections, `StringComparer`, `Array.BinarySearch`, and LINQ.

#### Callers

- **SettingsLoader** (configuration subsystem) — validates rule names against `RuleIds` and
  validates options through `Create`.
- **DocumentLinter** (linting subsystem) — builds the rules to run through `Create`.
- Each rule unit — implements `ILintRule` and registers its `RuleDescriptor`.

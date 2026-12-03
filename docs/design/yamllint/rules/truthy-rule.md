### TruthyRule

![Rules Structure](RulesView.svg)

#### Purpose

`TruthyRule` implements the yamllint rule `truthy`: it forbids plain words that YAML loaders read as booleans, other
than the allowed ones. A YAML 1.1 loader reads `yes`, `no`, `on`, `off`, and the three spellings of `true` and `false`
as booleans, so a country code `no` becomes `false`, and `{y: 1, yes: 2, on: 3}` loses entries.

#### Data Model

`TruthyRule` is an internal sealed class that implements `ILintRule`. Its state is the list `allowed-values` (default
`true`, `false`; each item one of the 18 words), the message that lists the allowed words in ordinal order, and the
flag `check-keys` (default `true`), so the instance is immutable. It exposes a static `RuleDescriptor` with the
identifier `truthy` that the catalog lists. The rule reads the plain scalars through `PlainScalarScanner`.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows `allowed-values` and
`check-keys`. `allowed-values` is read with `ReadChoiceList` against the 18 words, so a value that is not a list, or an
item that is not one of the words in that exact case, is a problem. `check-keys` is a boolean. Unknown options are
reported together with the other problems.

**Check(document)**: Validates the argument when it is called and returns the findings of `FindValues` without the
edits.

**FindValues(document)**: Validates the argument and, for each plain scalar of `PlainScalarScanner`, in order:

- skips it when a tag precedes it (before or after an anchor), or when `check-keys` is false and it is a key;
- takes the 18 words, or only the six spellings of `true` and `false` when the scalar is in a YAML 1.2 document;
- reports it when its text is one of those words and is not in `allowed-values`, at the first character, with the
  message `truthy value should be one of [` and the allowed words in ordinal order and `]`.

Each finding carries the `ValueEdit` that replaces exactly the scalar. The replacement keeps the meaning (true or
false): the first allowed word with that meaning, in the order `true`, `True`, `TRUE`, `yes`, `Yes`, `YES`, `on`, `On`,
`ON` (and likewise for false), where only the first three are candidates in a YAML 1.2 document; when no allowed word
has the meaning, the tagged scalar `!!bool true` or `!!bool false`, which the rule never reports.

**Analyze(document, context)**: The fix. `TruthyRule` implements `IFixableRule` in the content phase, its fixes are
unsafe, and its relaxation is `Yaml12Values`; its descriptor states `RuleFixability.Full` and `FixSafety.Unsafe`. Every
finding of `FindValues` becomes one `RuleFix` with one edit that replaces the scalar, so the report and the fix cannot
disagree. A `null` document or context throws `ArgumentNullException` when the method is called. The fix keeps the data
that YAML 1.1 loads: `yes` and `true` are one value for that check, and so is `!!bool true`. It is unsafe because a
YAML 1.2 loader reads `yes` as text and `true` as a boolean, so the YAML 1.2 data changes; therefore it is applied only
with the unsafe fixes, and until then the problem is `UnsafeFixable`.

#### Error Handling

An invalid option is data returned by `Create`. A `null` document throws `ArgumentNullException` when `Check` or
`Analyze` is called, not when the result is read. Text with a syntax error never throws: the rule checks the scalars
that the scanner settled.

#### Dependencies

- **RuleOptions** — `OptionReader` to read the options and reject unknown ones, and `RuleCreation` for the result.
- **SourceDocument** — the document.
- **PlainScalarScanner** — the plain scalars with the tag, key, and YAML version context, and the types `ValueFinding`
  and `ValueEdit`.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.
- A fix engine — calls `Analyze` for the fixes of the findings.

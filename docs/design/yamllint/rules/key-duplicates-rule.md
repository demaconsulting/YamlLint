### KeyDuplicatesRule

![Rules Structure](RulesView.svg)

#### Purpose

`KeyDuplicatesRule` implements the yamllint rule `key-duplicates`: it forbids a key that appears more than once in a
mapping. Most loaders keep only the last value of a repeated key, so the earlier value is lost without a warning.

#### Data Model

`KeyDuplicatesRule` is an internal sealed class that implements `ILintRule`. Its state is the option
`forbid-duplicated-merge-keys` (default `false`), so the instance is immutable. It exposes a static `RuleDescriptor`
with the identifier `key-duplicates` that the catalog lists. `KeyDuplicate` (internal sealed record) is the data that a
fixer needs: the decoded `Key`, the `Original` entry (the first entry of the mapping with this key), and the `Duplicate`
entry (the repeat), both `MappingKeyEntry` values with the token indexes of their key tokens, key scalars, and ends.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows `forbid-duplicated-merge-keys`,
reads it as a boolean, and returns a new instance when there is no problem. A value that is not a boolean and any other
option name are reported together as problems.

**Check(document)**: Validates the argument when it is called and returns the findings of `FindDuplicates` on the token
view of the document, in document order. Each finding is `duplication of key "NAME" in mapping` at the first character
of the key scalar that repeats.

**FindDuplicates(stream)**: Reads the mappings with `MappingKeyReader` and, for each mapping, compares the keys that are
scalars by their decoded value with ordinal comparison. A key that the mapping already has is a duplicate, unless it is
the merge key `<<` and the option is off; a duplicate is not added again, so the `Original` of every repeat is the first
entry. The result is ordered by the position of the repeat. Keys that have an anchor or a tag, aliases, and collections
are not compared, and the pairs of a flow sequence are not mappings, as in yamllint.

#### Error Handling

An invalid option is data returned by `Create`. A `null` document throws `ArgumentNullException` when `Check` is called,
not when its result is read, and a `null` token view throws it from `FindDuplicates`. Text with a syntax error never
throws: the rule checks the tokens that the scanner delivered before it stopped (see `TokenStream.CheckedCount`).

#### Dependencies

- **RuleOptions** — `OptionReader` to read the option and reject unknown ones, and `RuleCreation` for the result.
- **SourceDocument** — the document and its token view.
- **TokenStream** — the positions of the key scalars.
- **MappingKeyReader** — the mappings and the keys of their entries.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.
- A later fix — uses `FindDuplicates` to keep the last value of a repeated key.

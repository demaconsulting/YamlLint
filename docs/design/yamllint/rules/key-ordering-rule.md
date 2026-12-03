### KeyOrderingRule

![Rules Structure](RulesView.svg)

#### Purpose

`KeyOrderingRule` implements the yamllint rule `key-ordering`: it requires the keys of every mapping to be in
alphabetical order, so that a reader or a diff finds a key quickly.

#### Data Model

`KeyOrderingRule` is an internal sealed class that implements `IFixableRule`. Its state is the `PatternSet` of the
option `ignored-keys` (default empty), so the instance is immutable. It exposes a static `RuleDescriptor` with the
identifier `key-ordering` that the catalog lists. `KeyOrderViolation` (internal sealed record) is the data that a fixer
needs: the `Mapping` (a `MappingKeys` with all of its entries), the `Entry` that is out of order, and the `Previous`
entry, the last entry before it that was in order and is not ignored.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows `ignored-keys`, reads it with
`ReadPatterns`, and returns a new instance when there is no problem. A value that is not a list of text, an entry that
is not a valid regular expression, and any other option name are reported together as problems.

**Compare(left, right)**: Compares two keys by Unicode code point. It compares the code points and not the UTF-16 units,
so that a character outside the Basic Multilingual Plane sorts after the characters of the plane, as the documentation
of yamllint says. A `null` argument throws `ArgumentNullException`.

**IsIgnored(key)**: `true` when a pattern of `ignored-keys` matches anywhere in the key.

**Check(document)**: Validates the argument when it is called and returns the findings of `FindViolations` on the token
view of the document, in document order. Each finding is `wrong ordering of key "NAME" in mapping` at the first
character of the key scalar.

**FindViolations(stream)**: Reads the mappings with `MappingKeyReader`. In each mapping, the entries whose keys are
scalars and are not ignored are visited in order and each key is compared with the last key that was in order. A key
that sorts before it is a violation and does not become the last key; any other key becomes the last key. Keys that have
an anchor or a tag, aliases, and collections are not compared, and the pairs of a flow sequence are not mappings. The
result is ordered by the position of the key.

**Analyze(document, context)**: The fix. `KeyOrderingRule` implements `IFixableRule` in the layout phase, its fixes are
unsafe, and its relaxation is the key order; its descriptor states `RuleFixability.Partial` and `FixSafety.Unsafe`, and
`Check` returns the findings of this
analysis. The fix is unsafe because the order of the keys may have been chosen on purpose, so it is applied only with
the unsafe fixes. All the findings of one mapping carry the same edits, which sort the whole mapping: the entries whose
keys the
rule checks (scalar keys that are not ignored) are sorted stably by `Compare` and put in the positions of those entries,
the other entries stay where they are, and `MappingEntryLayout.Reorder` moves each entry with its leading comments, its
lines, and the comments in them, and keeps blank lines, indentation, and the end of the text in the positions. A mapping
whose layout cannot be read has findings without edits. Mappings inside a mapping that is sorted are sorted in the next
pass. A `null` document or context throws `ArgumentNullException` when the method is called.

#### Error Handling

An invalid option is data returned by `Create`. A `null` document throws `ArgumentNullException` when `Check` is called,
not when its result is read, and a `null` token view throws it from `FindViolations`. Text with a syntax error never
throws: the rule checks the tokens that the scanner delivered before it stopped.

#### Dependencies

- **RuleOptions** — `OptionReader` and `PatternSet` to read the option and reject unknown ones, and `RuleCreation` for
  the result.
- **SourceDocument** — the document and its token view.
- **TokenStream** — the positions of the key scalars.
- **MappingKeyReader** — the mappings and the keys of their entries.
- **MappingEntryLayout** — the edits that sort the entries of a mapping with their comments.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.
- The fixing engine — calls `Analyze` for the fixes of the findings; `FindViolations`, `Compare`, and `IsIgnored` stay
  for the data of the violations.

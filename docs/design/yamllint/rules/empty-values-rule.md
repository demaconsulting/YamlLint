### EmptyValuesRule

![Rules Structure](RulesView.svg)

#### Purpose

`EmptyValuesRule` implements the yamllint rule `empty-values`: it forbids mapping values and sequence entries that have
no content and so load as `null`. An empty value is often an indentation mistake: `some-mapping:` followed by an entry
that is not indented has an empty value, and the entry belongs to the parent mapping.

#### Data Model

`EmptyValuesRule` is an internal sealed class that implements `ILintRule`. Its state is the three flags
`forbid-in-block-mappings`, `forbid-in-flow-mappings`, and `forbid-in-block-sequences`, all default `true`, so the
instance is immutable. It exposes a static `RuleDescriptor` with the identifier `empty-values` that the catalog lists.
The rule reads the token view of the document (`SourceDocument.Tokens`).

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows the three options, each read as a
boolean. A value of another kind and any other option name are reported together as problems.

**Check(document)**: Validates the argument when it is called and returns the findings of `FindValues` without the
edits.

**FindValues(document)**: Validates the argument and, for each token that may be checked, looks at it and the next
token:

- a value indicator (`:`) followed by a key or the end of a block collection is `empty value in block mapping`;
- a value indicator followed by a comma or the closing brace of a flow mapping is `empty value in flow mapping`;
- a block entry indicator (`-`) followed by a key, the end of a block collection, or another block entry is
  `empty value in block sequence`;
- a plain scalar that ends with a colon after at least one other character and is followed by the closing brace of a
  flow mapping is read as a key with an empty value (`{key:}`), because the YAML scanner reads the colon as part of the
  scalar there; the finding is `empty value in flow mapping` at the end of the scalar.

Each finding is on the line of the colon or hyphen, at the column just after it, as in yamllint, and is reported when
the option of its kind is on. A value that has an anchor or a tag, a scalar, an indented block, or an indentless
sequence has a token after the indicator that is not one of those, so it is not empty. Each finding carries the
`ValueEdit` that inserts the text ` null` (a space and the word) at the offset just after the indicator, which gives
the value that the entry has now and leaves the rest of the line, including a comment, as it is.

**Analyze(document, context)**: The fix. `EmptyValuesRule` implements `IFixableRule` in the content phase with safe
fixes and without a relaxation, and its descriptor states `RuleFixability.Partial`. Every finding of `FindValues`
becomes one `RuleFix` with
its insertion, except the finding at the end of a plain scalar (the key of `{key:}`): a loader that reads that key
without the colon reads other data than one that does not, so that finding has no fix. The inserted `null` is the value
of the empty entry under YAML 1.1 and YAML 1.2, so the fix is safe. A `null` document or context
throws `ArgumentNullException` when the method is called.

#### Error Handling

An invalid option is data returned by `Create`. A `null` document throws `ArgumentNullException` when `Check` or
`Analyze` is called, not when the result is read. Text with a syntax error never throws: the rule checks the tokens that
the scanner settled.

#### Dependencies

- **RuleOptions** — `OptionReader` to read the options and reject unknown ones, and `RuleCreation` for the result.
- **SourceDocument** — the document, its text, and its token view.
- **TokenStream** — the kinds, extents, and positions of the tokens and the limit of the tokens that may be checked.
- **PlainScalarScanner** — the types `ValueFinding` and `ValueEdit`.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.
- A fix engine — calls `Analyze` for the fixes of the findings.

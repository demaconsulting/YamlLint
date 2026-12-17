### NewLineAtEndOfFileRule

![Rules Structure](RulesView.svg)

#### Purpose

`NewLineAtEndOfFileRule` implements the yamllint rule `new-line-at-end-of-file`: a non-empty file must end with a line
terminator. Many tools treat a final line without a terminator as incomplete, and it causes noisy differences.

#### Data Model

`NewLineAtEndOfFileRule` is an internal sealed class that implements `IFixableRule` (which extends `ILintRule`). It has
no state: one shared instance serves every document. It exposes a static `RuleDescriptor` with the identifier
`new-line-at-end-of-file` that the catalog lists. The rule has no options.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows no option names, so any option
is reported as unknown, and returns the shared instance when there is none.

**Check(document)**: Returns at most one finding. Only the last line of a document can lack a terminator, and
`SourceDocument` gives a last line without a terminator only when it is not empty, so the rule looks at the last
line only: when its terminator is empty, it reports `no new line character at the end of file` on that line, in the
column just after its last character (its length in code points plus one). An empty document has no lines and
complies. A last line of only spaces is a line without a terminator and is reported. The null check is done when the
method is called.

**Analyze(document, context)**: Yields the fix of the one finding that `Check` reports, which returns the findings of
`Analyze`. The edit appends the line terminator of the context at the end of the text: the terminator that the document
already uses, or a line feed when it has none, so that a fix does not mix line endings. The fix is in the layout phase,
needs no data relaxation, and the descriptor states the fixability partial. When the text ends in a scalar that spans
lines the final line break can be part of its value; the insertion is checked with a `ScalarTextFixer` (see
*LineWrapper*) and kept when it leaves the values of the scalars as they are (a stripped block scalar `|-` or `>-`, a
plain or quoted scalar). Otherwise (a block scalar `|`, `>`, `|+`, or `>+` that ends the text without a line break) the
finding is given without edits and with the reason `ScalarTextFixer.ReasonFinalBreak`, and the scalar keeps its style.
A `null`
document or context throws `ArgumentNullException` when the method is called.

#### Error Handling

An option is an error that is reported as data by `Create`. A `null` document throws `ArgumentNullException`. There
is no other failure mode.

#### Dependencies

- **RuleOptions** — `OptionReader` to reject options, and `RuleCreation` for the creation result.
- **SourceDocument** — the lines and their terminators.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.
- **FixableRule** — the fixable rule contract, the edits, and the context with the line terminator.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.

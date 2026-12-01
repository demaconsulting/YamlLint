### NewLineAtEndOfFileRule

![Rules Structure](RulesView.svg)

#### Purpose

`NewLineAtEndOfFileRule` implements the yamllint rule `new-line-at-end-of-file`: a non-empty file must end with a line
terminator. Many tools treat a final line without a terminator as incomplete, and it causes noisy differences.

#### Data Model

`NewLineAtEndOfFileRule` is an internal sealed class that implements `ILintRule`. It has no state: one shared
instance serves every document. It exposes a static `RuleDescriptor` with the identifier `new-line-at-end-of-file`
that the catalog lists. The rule has no options.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows no option names, so any option
is reported as unknown, and returns the shared instance when there is none.

**Check(document)**: Returns at most one finding. Only the last line of a document can lack a terminator, and
`SourceDocument` gives a last line without a terminator only when it is not empty, so the rule looks at the last
line only: when its terminator is empty, it reports `no new line character at the end of file` on that line, in the
column just after its last character (its length in code points plus one). An empty document has no lines and
complies. A last line of only spaces is a line without a terminator and is reported. The null check is done when the
method is called.

#### Error Handling

An option is an error that is reported as data by `Create`. A `null` document throws `ArgumentNullException`. There
is no other failure mode.

#### Dependencies

- **RuleOptions** — `OptionReader` to reject options, and `RuleCreation` for the creation result.
- **SourceDocument** — the lines and their terminators.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem, added with the engine) — runs the rule through the catalog.

### BracketsRule

![Rules Structure](RulesView.svg)

#### Purpose

`BracketsRule` implements the yamllint rule `brackets`: it forbids flow sequences, written in brackets (`[ ... ]`), or
limits the spaces inside them. The algorithm and the options are those of `FlowCollectionRule`; this unit supplies what
is specific to flow sequences.

#### Data Model

`BracketsRule` is an internal sealed class that derives from `FlowCollectionRule` and has no state of its own. It passes
the identifier `brackets`, the token kinds `FlowSequenceStart` and `FlowSequenceEnd`, the noun `flow sequence` of the
forbidden message, and the word `brackets` of the spacing messages to the base class, so the instance is immutable. It
exposes a static `RuleDescriptor` with the identifier `brackets` that the catalog lists.

#### Key Methods

**Descriptor.Create(options)**: Delegates to `FlowCollectionRule.CreateRule`, which reads the options `forbid`,
`min-spaces-inside`, `max-spaces-inside`, `min-spaces-inside-empty`, and `max-spaces-inside-empty` and returns the
rule or every problem.

**Check(document)**: Inherited. The messages are `forbidden flow sequence`, `too many spaces inside brackets`,
`too few spaces inside brackets`, `too many spaces inside empty brackets`, and `too few spaces inside empty brackets`.
The tokens of the other kind of collection are neither checked nor forbidden.

**Analyze(document, context)**: Inherited from `FlowCollectionRule`. It yields the fix of each finding, so that the
spaces inside brackets are replaced by the allowed number of spaces; a forbidden flow sequence is reported without a
fix. The descriptor states the fixability partial. The tokens of the other kind of collection are not touched.

#### Error Handling

As for `FlowCollectionRule`: an invalid option is data returned by `Create`, a `null` document throws
`ArgumentNullException` when `Check` is called, and text with a syntax error never throws.

#### Dependencies

- **FlowCollectionRule** — the base class with the algorithm, the options, and their validation.
- **TokenStream** — the `TokenKind` values of the opening and closing tokens.
- **RuleCatalog** — the `RuleDescriptor` contract.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.

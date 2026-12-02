### FlowCollectionRule

![Rules Structure](RulesView.svg)

#### Purpose

`FlowCollectionRule` is the shared implementation of the yamllint rules `braces` and `brackets`. Both rules do the same
two things for a collection written in flow style (`{ ... }` for a mapping, `[ ... ]` for a sequence): they can forbid
it, and they limit the spaces just inside its opening and closing tokens. The two rules differ only in the tokens that
they look at and in the words of their messages, so one class holds the algorithm and the options, and `BracesRule` and
`BracketsRule` are thin subclasses that supply the differences.

#### Data Model

- `FlowCollectionRule` (internal abstract class, implements `IFixableRule` (which extends `ILintRule`)): the identifier,
  the kinds of the opening and the closing token, the message for a forbidden collection, the word of the spacing
  messages, and the validated options. The instance is immutable.
- `FlowCollectionOptions` (internal readonly record struct): the value of `forbid` as a `ForbidMode`, and the four
  spacing options as written. A value of -1 for an option for an empty collection is resolved by the rule when it is
  created: the option for the collections that have something inside applies.
- The options are `forbid` (default `false`), `min-spaces-inside` (0), `max-spaces-inside` (0),
  `min-spaces-inside-empty` (-1), and `max-spaces-inside-empty` (-1). Each spacing option is a whole number of at least
  -1, and -1 switches that check off.

#### Key Methods

**CreateRule(options, create)**: A protected static method that every subclass uses in its descriptor. It reads the five
options through an `OptionReader` (`ReadFlowForbid` for `forbid`, `ReadInteger` from -1 for the others), and creates the
rule through the delegate when there is no problem. A wrong kind, a number below -1, an invalid `forbid`, and an unknown
option name are reported together.

**Check(document)**: Validates the argument when it is called and returns the findings lazily, in token order. It
examines the tokens that may be checked, that is all tokens of text that the scanner read to its end, and all but the
last two otherwise (see `TokenStream.CheckedCount`).

- For an opening token: the collection is empty when the next token is the matching closing token. With `forbid` set to
  `true`, or to `non-empty` for a collection that is not empty, the finding is `forbidden flow mapping` or `forbidden
  flow sequence` at the line of the token and the column after it, and the spaces after this opening token are not
  checked. Otherwise the gap to the next token is measured by `TokenSpacing.Between`: for an empty collection against
  the empty limits, with the messages `too few spaces inside empty ...` and `too many spaces inside empty ...`, and
  otherwise against `min-spaces-inside` and `max-spaces-inside` with the messages `too few spaces inside ...` and
  `too many spaces inside ...`.
- For a closing token whose previous token is not its opening token: the gap to the previous token is measured against
  `min-spaces-inside` and `max-spaces-inside`. A closing token right after its opening token ends an empty collection,
  which the opening token has checked. A closing token is checked even when its collection is forbidden.

Nothing is reported when the two tokens are not on the same line. The two tokens of other kinds of collections are not
looked at, so a flow sequence inside a flow mapping is not checked by the rule for braces. The findings follow the
output of yamllint 1.38; the one case where the documentation of yamllint differs from its behavior is that the value
-1 of an option for an empty collection means "use the option for the other collections".

**Analyze(document, context)**: Yields one fix for each finding that `Check` reports, which returns the findings of
`Analyze`. A gap inside the collection is measured by `TokenSpacing.Evaluate`, which gives the finding together with the
edit that replaces the gap by the allowed number of spaces; it exists only where the two tokens are on one line, so a
collection that spans lines is fixed only where its tokens share a line. A finding about a forbidden collection is
yielded first and without edits, because turning a flow collection into a block collection is more than a fix of
spacing; the finding about the spaces after a forbidden opening token is not made, as in `Check`. The fixes are in the
layout phase and need no data relaxation. When the finding is too many spaces before a closing token and the token before
them is a comma, the edit replaces the comma and the gap by the allowed spaces, because the `commas` rule asks for a
space after the comma and the two fixes would otherwise undo each other; the trailing comma does not change what the
collection loads to. The descriptor of each subclass states the fixability partial. A `null`
document or context throws `ArgumentNullException` when the method is called.

#### Error Handling

Invalid options are data returned by `CreateRule`. A `null` document throws `ArgumentNullException` when `Check` is
called, not when its result is read. Text with a syntax error never throws: the rule checks the tokens that the scanner
delivered before it stopped.

#### Dependencies

- **RuleOptions** — `OptionReader` (with `ReadFlowForbid` and `ForbidMode`) to read the options and reject unknown ones,
  and `RuleCreation` for the result.
- **SourceDocument** — the document and its token view.
- **TokenStream** — the kinds, extents, and positions of the tokens and the limit of the tokens that may be checked.
- **TokenSpacing** — the measurement of the gap between two tokens.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.
- **FixableRule** — the fixable rule contract and the edits.

#### Callers

- **BracesRule** and **BracketsRule** — derive from the class and register its descriptor with the catalog.

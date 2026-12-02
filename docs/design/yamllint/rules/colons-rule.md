### ColonsRule

![Rules Structure](RulesView.svg)

#### Purpose

`ColonsRule` implements the yamllint rule `colons`: it limits the spaces before and after the colon of a mapping and
after the question mark of an explicit key. A colon that is detached from its key, or a value that is pushed far from
its colon, makes a mapping hard to read, and one style for the whole project keeps files uniform.

#### Data Model

`ColonsRule` is an internal sealed class that implements `IFixableRule` (which extends `ILintRule`). Its state is the
two limits `max-spaces-before` (default 0) and `max-spaces-after` (default 1), both whole numbers of at least -1, where
-1 switches that check off, so the instance is immutable. It exposes a static `RuleDescriptor` with the identifier
`colons` that the catalog lists. The rule reads the token view of the document (`SourceDocument.Tokens`); it does not
read lines.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows `max-spaces-before` and
`max-spaces-after`, reads each as a whole number from -1, and returns a new instance when there is no problem. A value
that is not a whole number (a boolean, text, a quoted number, or a list), a whole number below -1, and any other
option name are reported together as problems.

**Check(document)**: Validates the argument when it is called and returns the findings lazily, in token order. It
examines the tokens that may be checked, that is all tokens of text that the scanner read to its end, and all but the
last two otherwise (see `TokenStream.CheckedCount`).

- For a value token (the colon): the gap to the token before it is measured against `max-spaces-before` and reported
  as `too many spaces before colon`; the gap to the token after it is measured against `max-spaces-after` and reported
  as `too many spaces after colon`. Both are measured by `TokenSpacing.Between`, so each is reported at the last space,
  and nothing is reported when the neighbor starts on another line (a value on the next line, or a comment after the
  colon). Neither gap is checked when the token before the colon is an alias and exactly one character separates the
  two: an alias name may contain a colon, so the space is the only way to end an alias key, and yamllint skips both
  checks for it.
- For a key token that is explicit (the question mark, one character wide): the gap to the token after it is measured
  against `max-spaces-after` and reported as `too many spaces after question mark`. The empty key token that the
  scanner puts at the start of a simple key has no width and is not checked.

Every other kind of neighbor is measured in the same way, so an anchor, a tag, a quoted scalar, a block scalar
indicator, and a flow collection as key or value need no special case, and the colons of flow mappings are checked like
those of block mappings. The findings follow the output of yamllint 1.38.

**Analyze(document, context)**: Yields one fix for each finding that `Check` reports, which returns the findings of
`Analyze`. The gaps are measured by `TokenSpacing.Evaluate`, which gives the finding together with the edit that
replaces the gap by the allowed number of spaces, so a gap with too many spaces gets `max-spaces-before` or
`max-spaces-after` spaces. The single space before the colon of an alias key is not touched, as the check does not
report it. When the gap behind a question mark, or behind a colon that starts a value, shrinks and a block collection
starts behind it, `FixEdits.WithReindent` adds the edits that move the lines of that collection to the left by the same
number of characters, because they are indented relative to its first entry. The fixes are in the layout phase, need no
data relaxation, and the descriptor states the fixability full. A `null` document or context throws
`ArgumentNullException` when the method is called.

#### Error Handling

An invalid option is data returned by `Create`. A `null` document throws `ArgumentNullException` when `Check` is
called, not when its result is read. Text with a syntax error never throws: the rule checks the tokens that the scanner
delivered before it stopped.

#### Dependencies

- **RuleOptions** — `OptionReader` to read the options and reject unknown ones, and `RuleCreation` for the result.
- **SourceDocument** — the document and its token view.
- **TokenStream** — the kinds, extents, and positions of the tokens and the limit of the tokens that may be checked.
- **TokenSpacing** — the measurement of the gap between two tokens.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.
- **FixableRule** and **FixEdits** — the fixable rule contract, the edits, and the reindentation of a block.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.

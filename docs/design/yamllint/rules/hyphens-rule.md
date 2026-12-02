### HyphensRule

![Rules Structure](RulesView.svg)

#### Purpose

`HyphensRule` implements the yamllint rule `hyphens`: it limits the spaces after the hyphen of a block sequence entry.
Content that is pushed far from its hyphen makes a list hard to read and hides its indentation, and one style for the
whole project keeps files uniform.

#### Data Model

`HyphensRule` is an internal sealed class that implements `IFixableRule` (which extends `ILintRule`). Its only state is
the limit `max-spaces-after` (default 1), a whole number of at least -1, where -1 switches the check off, so the
instance is immutable. It exposes a static `RuleDescriptor` with the identifier `hyphens` that the catalog lists. The
rule reads the token view of the document (`SourceDocument.Tokens`); it does not read lines.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows `max-spaces-after`, reads it as a
whole number from -1, and returns a new instance when there is no problem. A value that is not a whole number (a
boolean, text, a quoted number, or a list), a whole number below -1, and any other option name are reported together as
problems.

**Check(document)**: Validates the argument when it is called and returns the findings lazily, in token order. It
examines the tokens that may be checked, that is all tokens of text that the scanner read to its end, and all but the
last two otherwise (see `TokenStream.CheckedCount`). For each block entry token (the hyphen of a list entry), the gap to
the token after it is measured against `max-spaces-after` by `TokenSpacing.Between` and reported as
`too many spaces after hyphen` at the last space. Nothing is reported when the next token starts on another line, so a
hyphen that ends its line, or is followed by a comment, is not reported.

The next token may be a token without text that the scanner puts at the start of a nested list or mapping; it stands at
the first character of the content, so `-   - a` and `-   key: value` are measured to the nested hyphen and to the key.
A hyphen inside a scalar or in a flow collection is not a block entry token and is not checked. The findings follow the
output of yamllint 1.38.

**Analyze(document, context)**: Yields one fix for each finding that `Check` reports, which returns the findings of
`Analyze`. The gap behind the hyphen is measured by `TokenSpacing.Evaluate`, which gives the finding together with the
edit that replaces the gap by `max-spaces-after` spaces. When a block collection starts behind the hyphen,
`FixEdits.WithReindent` adds the edits that move the following lines of that collection to the left by the number of
spaces that the gap lost, because they are indented relative to its first entry; when a scalar follows the hyphen no
line moves. A fix that would leave no space behind the hyphen (`max-spaces-after` 0) is built, but the fixing engine
refuses it because the hyphen would no longer be an entry marker. The fixes are in the layout phase, need no data
relaxation, and the descriptor states the fixability full. A `null` document or context throws `ArgumentNullException`
when the method is called.

#### Error Handling

An invalid option is data returned by `Create`. A `null` document throws `ArgumentNullException` when `Check` is
called, not when its result is read. Text with a syntax error never throws: the rule checks the tokens that the scanner
delivered before it stopped.

#### Dependencies

- **RuleOptions** — `OptionReader` to read the option and reject unknown ones, and `RuleCreation` for the result.
- **SourceDocument** — the document and its token view.
- **TokenStream** — the kinds, extents, and positions of the tokens and the limit of the tokens that may be checked.
- **TokenSpacing** — the measurement of the gap between two tokens.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.
- **FixableRule** and **FixEdits** — the fixable rule contract, the edits, and the reindentation of a block.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.

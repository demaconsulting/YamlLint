### CommasRule

![Rules Structure](RulesView.svg)

#### Purpose

`CommasRule` implements the yamllint rule `commas`: it limits the spaces before and after the commas of flow
collections. Entries that run together, or that are separated by many spaces, make `[a, b]` and `{a: 1, b: 2}` hard to
read, and one style for the whole project keeps files uniform.

#### Data Model

`CommasRule` is an internal sealed class that implements `IFixableRule` (which extends `ILintRule`). Its state is the
three limits `max-spaces-before` (default 0), `min-spaces-after` (default 1), and `max-spaces-after` (default 1), each a
whole number of at least -1, where -1 switches that check off, so the instance is immutable. It exposes a static
`RuleDescriptor` with the identifier `commas` that the catalog lists. The rule reads the token view of the document
(`SourceDocument.Tokens`); it does not read lines.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows the three options, reads each as
a whole number from -1, and returns a new instance when there is no problem. A value that is not a whole number (a
boolean, text, a quoted number, or a list), a whole number below -1, and any other option name are reported together as
problems.

**Check(document)**: Validates the argument when it is called and returns the findings lazily, in token order. It
examines the tokens that may be checked, that is all tokens of text that the scanner read to its end, and all but the
last two otherwise (see `TokenStream.CheckedCount`). For each flow entry token (the comma):

- When the token before the comma ends on an earlier line than the comma, and `max-spaces-before` is not -1, the comma
  starts its line: the finding is `too many spaces before comma` at the line of the comma, at the column before it, but
  at least column 1. It does not depend on the value of the limit, as in yamllint.
- Otherwise the gap to the token before the comma is measured against `max-spaces-before` and reported as
  `too many spaces before comma` at the last space.
- The gap to the token after the comma is measured against `min-spaces-after` and `max-spaces-after` and reported as
  `too few spaces after comma` at the next token, or `too many spaces after comma` at the last space. Nothing is
  reported when the next token starts on another line, so a comma that ends its line, or is followed by a comment, is
  not reported.

The measurements are done by `TokenSpacing.Between`. A comma before a closing bracket or brace is measured against that
bracket or brace, because it is the next token. A comma inside a scalar is not a token and is not checked. The findings
follow the output of yamllint 1.38.

**Analyze(document, context)**: Yields one fix for each finding that `Check` reports, which returns the findings of
`Analyze`. A gap before or after a comma is measured by `TokenSpacing.Evaluate`, which gives the finding together with
the edit that replaces the gap by the allowed number of spaces. A comma that starts its line is reported as too far from
the entry before it, and its fix has two edits: it inserts a comma at the end of the previous token, in front of any
comment that follows it, and deletes the comma at the start of the line; the gap after the comma is then fixed as usual.
When the limit before the comma is switched off, a comma that starts its line stays where it is and only the gap after
it is checked. When the finding is too few spaces after a comma and the next token is the closing bracket or brace, the
comma is a trailing comma, and the fix deletes it instead of inserting a space: the rules for braces and brackets forbid
that space, and a collection loads to the same data without its trailing comma. The fixes are in the layout phase, need
no data relaxation, and the descriptor states the fixability full. A `null` document or context throws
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
- **FixableRule** — the fixable rule contract and the edits.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.

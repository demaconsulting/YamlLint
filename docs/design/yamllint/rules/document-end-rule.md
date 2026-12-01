### DocumentEndRule

![Rules Structure](RulesView.svg)

#### Purpose

`DocumentEndRule` implements the yamllint rule `document-end`: every document of a YAML text must end with the
marker `...`, or, with the option `present` turned off, no document may. The default preset of yamllint leaves the
rule off; a project that wants explicit ends of documents turns it on.

#### Data Model

`DocumentEndRule` is an internal sealed class that implements `ILintRule`. Its only state is the boolean option
`present` (default `true`), so the instance is immutable. It exposes a static `RuleDescriptor` with the identifier
`document-end` that the catalog lists. The rule reads the token view of the document (`SourceDocument.Tokens`) and
counts the line feeds of its lines.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows the option `present`,
reads it as a boolean, and returns a new instance when there is no problem. A value that is not a boolean and any
other option name are reported together as problems.

**Check(document)**: Validates the argument when it is called and returns the findings lazily, in token order.
It examines the tokens that may be checked (see `TokenStream.CheckedCount`).

- With `present` on: a document start marker whose previous token is not the start of the stream, a document end
  marker, or a directive follows a document that has no end marker. The finding is `missing document end "..."` at
  column 1 of the line of the marker. The end of the stream, whose previous token is not the start of the stream or
  a document end marker, follows a document without an end marker. The finding is the same message at column 1 of
  the line that is the number of line feeds of the text, and at least 1: the last line when the text ends with a
  line break, the line before the last one when it does not, and line 1 for a single line without a line break
  (yamllint reports line 0 there; the rule clamps to the first line). A marker that follows another marker, as in
  `---` followed by `---`, is reported twice, once for the marker and once for the end of the stream when the text
  ends there; both findings are kept, as in yamllint.
- With `present` off: each document end marker token is reported as `found forbidden document end "..."` at its
  position.

Empty text and text of only comments give no finding. After a syntax error the end of the stream is never read, so
only the markers before the error are reported.

#### Error Handling

An invalid option is data returned by `Create`. A `null` document throws `ArgumentNullException` when `Check` is
called, not when its result is read. Text with a syntax error never throws.

#### Dependencies

- **RuleOptions** — `OptionReader` to read the option and reject unknown ones, and `RuleCreation` for the result.
- **SourceDocument** — the document, its token view, and its lines.
- **TokenStream** — the kinds and positions of the tokens and the limit of the tokens that may be checked.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.

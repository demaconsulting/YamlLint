### DocumentStartRule

![Rules Structure](RulesView.svg)

#### Purpose

`DocumentStartRule` implements the yamllint rule `document-start`: every document of a YAML text must start with
the marker `---`, or, with the option `present` turned off, no document may. A project that writes the marker
everywhere makes the start of each document of a multi-document file explicit, and a project that never uses it
forbids it.

#### Data Model

`DocumentStartRule` is an internal sealed class that implements `IFixableRule` (which extends `ILintRule`). Its only
state is the boolean option `present` (default `true`), so the instance is immutable. It exposes a static
`RuleDescriptor` with the identifier `document-start` that the catalog lists. The rule reads the token view of the
document (`SourceDocument.Tokens`); it does not read lines.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows the option `present`,
reads it as a boolean, and returns a new instance when there is no problem. A value that is not a boolean (a number,
text, a quoted word, or a list) and any other option name are reported together as problems.

**Check(document)**: Validates the argument when it is called and returns the findings lazily, in token order.
It examines the tokens that may be checked, that is all tokens of text that the scanner read to its end, and all but
the last two otherwise (see `TokenStream.CheckedCount`).

- With `present` on: a token whose previous token is the start of the stream or a document end marker, and which is
  not a directive, a document start marker, or the end of the stream, is the first token of a document without a
  marker. The finding is `missing document start "---"` at column 1 of the line of the token (the column is always
  1). A document end marker that follows a document end marker is such a token too and is reported.
- With `present` off: each document start marker token is reported as `found forbidden document start "---"` at
  its position.

Empty text, text of only comments, a marker alone, and a document that starts with a directive and the marker give
no finding. The findings follow the text of yamllint 1.38; the one known difference is that the YAML parser used
here accepts a document after `...` without a marker, where yamllint also reports a syntax error and drops the
finding at that position.

**Analyze(document, context)**: Yields one fix for each finding that `Check` reports, which returns the findings of
`Analyze`. For a missing marker the edit inserts `---` and the terminator of the context at the start of the line of the
first token of the document, so the marker is on a line of its own and the content does not move. For a forbidden marker
the edit is `FixEdits.RemoveMarker`: the whole line when the marker is alone on it, otherwise the marker and the blanks
after it. A marker that separates two documents, or follows a directive, is needed; removing it would change the data,
so the fixing engine refuses that fix and the problem stays. The fixes are in the layout phase, need no data relaxation,
and the descriptor states the fixability partial. A `null` document or context throws `ArgumentNullException` when the
method is called.

#### Error Handling

An invalid option is data returned by `Create`. A `null` document throws `ArgumentNullException` when `Check` is
called, not when its result is read. Text with a syntax error never throws: the rule checks the tokens that
the scanner delivered before it stopped.

#### Dependencies

- **RuleOptions** — `OptionReader` to read the option and reject unknown ones, and `RuleCreation` for the result.
- **SourceDocument** — the document and its token view.
- **TokenStream** — the kinds and positions of the tokens and the limit of the tokens that may be checked.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.
- **FixableRule** and **FixEdits** — the fixable rule contract, the edits, and the removal of a marker.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.

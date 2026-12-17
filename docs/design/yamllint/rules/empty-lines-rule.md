### EmptyLinesRule

![Rules Structure](RulesView.svg)

#### Purpose

`EmptyLinesRule` implements the yamllint rule `empty-lines`: a document must not contain too many consecutive blank
lines. It limits the size of gaps inside a document and, separately, the blank lines at its start and its end.

#### Data Model

`EmptyLinesRule` is an internal sealed immutable class that implements `IFixableRule` (which extends `ILintRule`). It
holds the three limits and exposes a static `RuleDescriptor` with the identifier `empty-lines`. The options are `max`
(default 2), `max-start` (default 0), and `max-end` (default 0), each a whole number of at least 0. `MaxBlankLines`
gives `max` to `DocumentLinter`, which passes it to every fixable rule in the `FixContext`, so that a fix of another
rule that writes blank lines stays within it.

#### Key Methods

**Descriptor.Create(options)**: Reads the three options through an `OptionReader` that knows exactly their names, so
that an unknown option and a negative or non-numeric value are all reported together.

**Check(document)**: Returns one finding for each run of blank lines that is longer than the limit that applies, on
the last blank line of the run, in column 1, with the message `too many blank lines (N > M)`. The null check is done
when the method is called.

Algorithm, which follows yamllint and works on the text of the document with the offset of each line: a line is blank
when it has no characters before its terminator and has a terminator (a line of spaces is not blank). (1) A blank
line followed by another blank line with the same kind of terminator (the text at its offset starts with two line
feeds, or with two carriage return and line feed pairs) is inside a run and is skipped, so only the last blank line of
a run is examined; a different terminator kind in a run therefore ends the run for the purpose of reporting.
(2) For the last blank line, count the line terminators in front of it: first the carriage return and line feed pairs,
then the line feeds, which gives the number of blank lines in the run (the terminator that ends the line before the
run is counted instead of the first blank line). (3) When the count reaches the start of the text, add one (the first
line has no terminator in front of it) and use `max-start` instead of `max`. (4) When the terminator of the line is the
last thing in the text, use `max-end`, which wins over `max-start`; the document that consists of one terminator is
accepted. (5) Report when the count is larger than the limit.

**Analyze(document, context)**: Yields one fix for each run that `Check` reports, which returns the findings of
`Analyze`. The edit deletes the surplus line terminators from the end of the run (a carriage return and line feed counts
as one), so that the allowed number of blank lines is left and the terminator of the line in front of the run stays. A
run that is inside a block scalar or a scalar that spans lines is checked with a `ScalarTextFixer` (see *LineWrapper*):
the deletion is kept when it leaves the values of the scalars as they are (the blank lines after a block scalar that is
clipped or stripped, or all blank lines outside scalars), and otherwise the finding is given without edits
(`RuleFix.Unfixable`) and with a reason, so that the scalar is never rewritten in another style: inside a block scalar,
before its first line, or at its end under the keep indicator `+`, the reason is
`ScalarTextFixer.ReasonBlockBlankLines`, and inside a multi-line plain or quoted scalar it is `ReasonScalarBlankLines`.
The engine reports the reason as a refused fix (`RefusedFix`). The fixes are in the layout phase, need no data
relaxation, and the descriptor states the fixability partial. A `null` document or context throws
`ArgumentNullException` when the method is called.

#### Error Handling

Invalid options are reported as data by `Create`. A `null` document throws `ArgumentNullException`. There is no other
failure mode.

#### Dependencies

- **RuleOptions** — `OptionReader` for the options, and `RuleCreation` for the creation result.
- **SourceDocument** — the lines, their terminators, and the text of the document.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.
- **FixableRule** — the fixable rule contract and the edits.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog, and reads `MaxBlankLines` for the
  `FixContext`.

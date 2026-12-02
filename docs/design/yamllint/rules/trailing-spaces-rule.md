### TrailingSpacesRule

![Rules Structure](RulesView.svg)

#### Purpose

`TrailingSpacesRule` implements the yamllint rule `trailing-spaces`: a line must not end with spaces or tabs. It
finds invisible whitespace at the end of lines, which makes differences noisy and is the most common formatting defect
in YAML files.

#### Data Model

`TrailingSpacesRule` is an internal sealed class that implements `IFixableRule` (which extends `ILintRule`). It has no
state: one shared instance serves every document. It exposes a static `RuleDescriptor` with the identifier
`trailing-spaces` that the catalog lists. The rule has no options.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows no option names, so any option
is reported as unknown, and returns the shared instance when there is none.

**Check(document)**: Returns the findings, one per offending line, in line order. The null check is done when the
method is called, not when the result is enumerated.

Algorithm, for each line: start at the end of the line text and move back over every character that Python's
`string.whitespace` contains (space, tab, line feed, carriage return, vertical tab, form feed), which is what
yamllint does. When that moved at least one character and the character where the run begins is a space or a tab,
the line is reported at the column of that character, with the message `trailing spaces`. A line that consists only
of spaces and tabs is therefore reported at column 1. The carriage return of a carriage return and line feed
terminator is not part of the line text, so it is never reported; a lone carriage return inside the text is
whitespace for the purpose of finding the start of the run, as in yamllint.

*Form feed exception*: because the whole run is found first, a run that begins with a form feed or a vertical tab
(for example a form feed followed by spaces) does not begin with a space or a tab and is not reported, while a run
that begins with a space or a tab and contains a form feed is reported at its first character. This is intentional
and matches yamllint, so that the same files pass in both linters; requirement
`YamlLint-TrailingSpacesRule-FormFeed` states it and `TrailingSpacesRule_Check_FormFeedInRun_FollowsYamllintRule`
verifies it.

The column is computed with `SourceLine.ColumnOf`, so a character outside the Basic Multilingual Plane counts once.

**Analyze(document, context)**: Yields one fix for each finding that `Check` reports, in line order; `Check` returns the
findings of `Analyze`, so the report and the fix cannot disagree. The edit of a finding deletes the whole run of
trailing whitespace of the line, from the character that the finding names to the end of the line text, in UTF-16
offsets. Trailing whitespace inside a scalar that spans lines may be part of its value (block scalar content, an escaped
tab in a quoted scalar). For such a finding the rule asks a `ScalarTextFixer` (see *LineWrapper*) for the edits.

*Block scalar*: a literal (`|`) or folded (`>`) scalar is never rewritten as a quoted scalar. The rule collects the
candidates inside the scalar: the trailing whitespace of the header line and of every line that holds nothing but
whitespace. The whitespace of a line of text is part of the value and is never a candidate. The deletion of all the
candidates is applied to a copy of the text and the values of all scalars are compared with the values before
(`ScalarTextFixer.KeepsValues`); when they differ (a line of spaces longer than the indentation is content), each
candidate is checked on its own, and only those that keep the values, together, are fixes. The other findings of the
scalar are reported without edits (`RuleFix.Unfixable`), so that the scalar stays as it is, `LintProblem.Fixable` is
false for them, and the problem is still reported after a fix. This holds for every chomping indicator, indentation
indicator, and line terminator.

*Other scalars*: for a plain or quoted scalar that spans lines, the deletion of all the trailing whitespace of the
scalar when applying it leaves the values of the scalars as they are (folded lines of a plain or quoted scalar), and
otherwise the rewrite of the scalar as a double-quoted scalar with escapes, within the line length that the context
gives. All findings of such a scalar get the same fix, and the first that is applied settles the others. `Check` only
reports and plans no edits. The fixes are in the layout phase and need no data relaxation, and the descriptor states
the fixability partial, because the trailing whitespace of a line of text of a block scalar has no fix.

#### Error Handling

An option is an error that is reported as data by `Create` (a `RuleOptionProblem` that names the option). A `null`
document, and a `null` document or context given to `Analyze`, throw `ArgumentNullException`. There is no other
failure mode: every text is valid input.

#### Dependencies

- **RuleOptions** — `OptionReader` to reject options, and `RuleCreation` for the creation result.
- **SourceDocument** — the lines and `SourceLine.ColumnOf`.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.
- **FixableRule** and **FixEdits** — the fixable rule contract, the edits, and the lines of block scalar content.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.

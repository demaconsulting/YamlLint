### TrailingSpacesRule

![Rules Structure](RulesView.svg)

#### Purpose

`TrailingSpacesRule` implements the yamllint rule `trailing-spaces`: a line must not end with spaces or tabs. It
finds invisible whitespace at the end of lines, which makes differences noisy and is the most common formatting defect
in YAML files.

#### Data Model

`TrailingSpacesRule` is an internal sealed class that implements `ILintRule`. It has no state: one shared instance
serves every document. It exposes a static `RuleDescriptor` with the identifier `trailing-spaces` that the catalog
lists. The rule has no options.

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

#### Error Handling

An option is an error that is reported as data by `Create` (a `RuleOptionProblem` that names the option). A `null`
document throws `ArgumentNullException`. There is no other failure mode: every text is valid input.

#### Dependencies

- **RuleOptions** — `OptionReader` to reject options, and `RuleCreation` for the creation result.
- **SourceDocument** — the lines and `SourceLine.ColumnOf`.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.

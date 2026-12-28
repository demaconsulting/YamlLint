### DirectiveMap

![Linting Structure](LintingView.svg)

#### Purpose

`DirectiveMap` reads the `# yamllint` directive comments of a document and answers, for a rule and a line, whether
the directives disable the rule there, and whether the whole file is disabled.

#### Data Model

- `FileDisabled`: true when the first line of the file is a `disable-file` directive.
- A list of change lines with the set of disabled rule names that is in effect from each of them on (the result of
  the `disable` and `enable` directives).
- A map from a line number to the set of rules that `disable-line` directives disable for that line.

The map is built once and is immutable afterwards.

#### Key Methods

**Create(document)**: Reads the directives.

- *Preconditions*: `document` is not `null`.
- *Postconditions*: the map answers for every line of the document.

Algorithm: (1) when the first line matches `#`, optional white space, `yamllint disable-file`, and optional trailing
white space (the form that yamllint accepts), the file is disabled and nothing else is read. (2) Otherwise scan the text
with a SharpYaml `Scanner` (through `TokenStream.Scan`); the scanner reports no comments, so a comment is the text
between two tokens that starts with a `#` (and the comment in the header of a block scalar, which lies inside the
extent of the scalar token). A `#` in a quoted, plain, or block scalar is inside the extent of its token and is
never seen. The scan stops at the first failure, keeping the comments read before it (the tokens that the scanner
delivered before it failed). Each comment ends before the line break, and its position is the line and column that
the scanner gives, counted with the line breaks of YAML 1.1 (a line feed, a carriage return, a carriage return and
line feed, next line, line separator, and paragraph separator) so that a comment behind a lone carriage return is
placed as before. (3) For each comment, take the text of its line from the `#` on and match it against
`# yamllint (disable-line|disable|enable)` followed by optional `rule:id` items and optional trailing white space, with
the exact spacing of yamllint: one space after the number sign, one space before each word and item. A comment that does
not match is ignored. (4) Apply the directive in order. `disable` adds the listed rules (all 23 rule names when none are
listed) to the disabled set; `enable` removes the listed rules (the whole set when none are listed); each records the
new set from the line of the comment on, so the comment's own line is already affected. `disable-line` adds the rules to
the set of its target line: its own line when the comment trails other content on the line, the next line when the
comment is alone on its line.

Line endings: the lines are those of `SourceDocument`, which ends a line at a line feed and takes a carriage return
directly before it as part of the ending. The supported endings are therefore the line feed and the carriage return
followed by a line feed, and the last line needs no terminator. A lone carriage return is not a line ending: the
scanner treats it as a break, but the line view does not, so a comment that follows one is not found on a line of the
document and is ignored.

**IsDisabled(ruleId, line)**: Answers for a rule and a 1-based line. It is disabled when the `disable-line` set of
the line holds the rule, or when the set of the last change at or before the line (found by binary search) holds
it. A name that is not a rule has no effect on the rules, and the pseudo-rule `syntax` is never in the all-rules
set, so it is never disabled by a directive.

#### Error Handling

A `null` document throws `ArgumentNullException`. Scanner failures are not errors here: they end the reading of
comments, and the syntax checker reports the problem.

#### Dependencies

- **SharpYaml** (OTS) — the `Scanner`, its tokens, and the marks, through `TokenStream.Scan`; see *ots/sharpyaml.md*.
- **SourceDocument** and **RuleCatalog** (rules subsystem) — the lines of the document and the rule names.

#### Callers

- **DocumentLinter** — creates the map of each document and asks it for each finding.

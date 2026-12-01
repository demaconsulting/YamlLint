### SyntaxChecker

![Linting Structure](LintingView.svg)

#### Purpose

`SyntaxChecker` finds out whether a text is well-formed YAML and, when it is not, where and why not. Its result is
reported by the linting engine as the problem `syntax`.

#### Data Model

The unit has no state. It returns a `RuleFinding` (line, column, message) or `null`.

#### Key Methods

**Check(text)**: Checks a text.

- *Parameters*: the document text, without a byte order mark.
- *Returns*: the first syntax error, or `null` when the text is well-formed YAML.
- *Preconditions*: `text` is not `null`.
- *Postconditions*: the empty text and text of only comments are well-formed; duplicate keys and undefined aliases
  are not syntax errors.

Algorithm: create a YamlDotNet `Parser` over the text and advance it event by event to the end of the stream,
remembering the end mark of the last event. On a `YamlException` (the usual failure), the finding is at the
start mark of the exception, with the message `syntax error: ` followed by the message of the exception without the
position prefix that YamlDotNet puts in front of it and without line breaks. On an `InvalidOperationException` (the
failure of some scanner states, which has no position and no usable message), the finding is at the end of the last
event that was read, or at line 1, column 1, with the message `syntax error: the text is not valid YAML`. Marks are
1-based. The position of an error caused by tab indentation is coarse: it is the start of the enclosing collection.

#### Error Handling

A `null` text throws `ArgumentNullException`. Every YAML failure is returned as a finding, never thrown.

#### Dependencies

- **YamlDotNet** (OTS) — the `Parser`, `Mark`, and `YamlException`; see *ots/yamldotnet.md*.
- **RuleFinding** (rules subsystem) — the result type.

#### Callers

- **DocumentLinter** — asks for the syntax problem of each document.

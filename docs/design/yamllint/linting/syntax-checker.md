### SyntaxChecker

![Linting Structure](LintingView.svg)

#### Purpose

`SyntaxChecker` finds out whether a text is well-formed YAML and, when it is not, where and why not. Its result is
reported by the linting engine as the problem `syntax`.

#### Data Model

The unit has no state. It returns a `RuleFinding` (line, column, message) or `null`.

#### Key Methods

**Check(text)** and **Check(document)**: Check a text, or a document that holds it (the document form reuses the token
view that the rules read).

- *Parameters*: the document text, without a byte order mark, or the document.
- *Returns*: the first syntax error, or `null` when the text is well-formed YAML.
- *Preconditions*: `text` or `document` is not `null`.
- *Postconditions*: the empty text and text of only comments are well-formed; duplicate keys and undefined aliases
  are not syntax errors.

Algorithm: create a YamlDotNet `Parser` over the text and advance it event by event to the end of the stream,
remembering the end mark of the last event and which collections are open (a start event opens one, an end event closes
the innermost; a collection is a flow collection when its style is flow). On a `YamlException` (the usual failure), the
finding is at the start mark of the exception, with the message `syntax error: ` followed by the reason of the
exception: without the position prefix that YamlDotNet puts in front of it, without line breaks, without a final period,
and with the first letter in lower case, as yamllint words its reasons (for example
`syntax error: while parsing a block mapping, did not find expected key`). On an `InvalidOperationException` (the
failure of some scanner states, which has neither a position nor a reason), an `ArgumentException` (the rejection of a
tag whose handle is not a valid URI, such as `!!str]`), or any other exception that `TokenFailure.IsParserFailure`
accepts, the finding is at the end of the last event that was read, or at line 1, column 1, and the message names the
innermost flow collection that was still open
(`syntax error: could not find the end of the flow collection that starts at line L, column C (a ']', '}' or ',' may be missing)`)
or, when none was open, is `syntax error: the text is not valid YAML`. Marks are 1-based. The position of an error
caused by tab indentation is coarse: it is the start of the enclosing collection.

When the parser reaches the end of the stream, one more check reads the tokens of the document: a tab that separates a
block indicator (a hyphen, a question mark, or a colon) from a block sequence or block mapping that starts on the same
line is a syntax error at the tab, with the message `syntax error: found a tab character where an indentation space is
expected`, because a block collection is indented by spaces. The parser accepts such a tab (YAML 1.2 allows a tab
before a scalar, a flow collection, or a comment, which this check leaves alone), and yamllint rejects it.

#### Error Handling

A `null` text throws `ArgumentNullException`. Every YAML failure is returned as a finding, never thrown.

#### Dependencies

- **YamlDotNet** (OTS) — the `Parser`, `Mark`, and `YamlException`; see *ots/yamldotnet.md*.
- **RuleFinding** (rules subsystem) — the result type.
- **SourceDocument** (rules subsystem) — the document and its token view, for the tab check.
- **TokenStream** (rules subsystem) — `TokenFailure.IsParserFailure`, the decision that an exception is a failure of the
  text.

#### Callers

- **DocumentLinter** — asks for the syntax problem of each document.

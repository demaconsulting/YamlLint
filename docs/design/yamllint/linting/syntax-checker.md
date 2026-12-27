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

Algorithm: read the events of the document through `ParsedEvents` (a SharpYaml `Parser` over the text with a nesting
limit of 1,000 levels, which, when it fails with a reason that a relaxation cures, reads a copy of the text with spaces
inserted at the places where the reader is stricter than PyYAML; see `LenientYaml` in the design of `TokenStream`),
remembering the end mark of the last event and which collections are open (a start event opens one, an end event closes
the innermost; a collection is a flow collection when its style is flow). Every mark is mapped back to the text and made
1-based. On a `YamlException` (the usual failure), the
finding is at the start mark of the exception, with the message `syntax error: ` followed by the reason of the
exception: without the position prefix that SharpYaml puts in front of it, without line breaks, without a final period,
with the first letter in lower case, and with the words of PyYAML (`found` for `find`, `indentation` for
`intendation`, and, in a flow context, `found character 'X' that cannot start any token`), as yamllint words its
reasons (for example
`syntax error: while parsing a block mapping, did not find expected key`). When the token view of the document stopped
at a failure of PyYAML at or before that position, that failure is reported instead. A failure of the reader in a flow
collection that expects a comma at a colon, because the scanner of PyYAML holds a multi-line plain scalar back until
it knows whether it is a key, is reported where the text stopped making sense, with the message that names the
open collection. On a document that nests deeper than the limit the reader's nesting failure is the finding. On any
other exception (a global tag that is not a well-formed URI, such as `!!str]`, or any other exception that
`TokenFailure.IsParserFailure` accepts), the finding is at the end of the last event that was read, or at line 1,
column 1, and the message names the
innermost flow collection that was still open
(`syntax error: could not find the end of the flow collection that starts at line L, column C (a ']', '}' or ',' may be missing)`)
or, when none was open, is `syntax error: the text is not valid YAML`. Marks are 1-based. The position of an error
caused by tab indentation is coarse: it is the start of the enclosing collection.

When the parser reaches the end of the stream, one more check asks `PyYamlStrictness` whether PyYAML, and so yamllint,
would reject the text that the reader accepted: `FindParserFailure` for the tokens (a bare document after `...`, a colon
without a key, and the other places listed in its design), and the failure that the token view of the document stopped
at (`SourceDocument.Tokens.Failure`: a tab between tokens, an anchor name that PyYAML does not read, a `%YAML` directive
that it does not read). Of the two, the one that comes first in the text is reported, as `syntax error: ` followed by
the reason that PyYAML gives (for example `syntax error: found character '\t' that cannot start any token` for the tab
in `[ots]<tab>`, and `syntax error: expected '<document start>', but found '<block mapping start>'` for the bare
document in `---`, `scalar`, `...`, `key: value`), at its position. A tab inside a quoted scalar, a block scalar, or a
comment is not a failure. The text that the reader itself rejects keeps the reason of the reader, with one exception:
when the reader rejects a continuation line of a multi-line double-quoted scalar that is not indented more than the
innermost block collection that is open (`key:` / `  child: "first line` / `  continued"`, the case QB6E of the
yaml-test-suite; YAML 1.2 requires more indentation, and PyYAML accepts the text), the reader only gives the start of
the scalar and the reason `while scanning a multi-line double-quoted scalar, found wrong indentation`. The finding is
then placed at the first non-blank line after the start of the scalar that is indented no more than that collection (at
its first character; the first non-blank continuation line when none can be told), with the message
`syntax error: continuation line of a quoted scalar must be indented more than its key`. The acceptance is not changed:
only the message and its position. The reader accepts the same text in a single-quoted scalar, and so does this unit.

#### Error Handling

A `null` text throws `ArgumentNullException`. Every YAML failure is returned as a finding, never thrown.

#### Dependencies

- **SharpYaml** (OTS) — the `Parser`, `Mark`, and `YamlException`, through `ParsedEvents`; see *ots/sharpyaml.md*.
- **RuleFinding** (rules subsystem) — the result type.
- **SourceDocument** (rules subsystem) — the document and its token view (with the failure of the scanner of PyYAML).
- **TokenStream** (rules subsystem) — `TokenFailure.IsParserFailure`, the decision that an exception is a failure of the
  text.
- **PyYamlStrictness** (rules subsystem) — the failure of the parser of PyYAML for text that the reader accepts.

#### Callers

- **DocumentLinter** — asks for the syntax problem of each document.

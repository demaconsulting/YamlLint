### PyYamlStrictness

![Rules Structure](RulesView.svg)

#### Purpose

`PyYamlStrictness` finds the text that the YAML reader of the library accepts and that PyYAML, and so Python yamllint,
reports as a syntax error. YamlDotNet follows YAML 1.2, and PyYAML follows YAML 1.1; the two differ in a few places that
real files reach: a tab after a value, a bare document after `...`, an empty implicit key, and some constructs of flow
collections. The unit reads the tokens and the text that the reader produced and reports, for the places that it can
match, the position and the reason that PyYAML gives for the same text. It never rejects text that PyYAML accepts, and
it does not replace the reader: text that the reader rejects is reported by the reader.

#### Data Model

- `Problem` (private readonly record struct): the 0-based offset of a failure and its message.
- `FlowEntry` (private sealed class): the state of the entry that is being read in a flow collection: whether it has
  a key (and the line of a simple key), whether it is empty, whether the last thing is a colon, whether it holds a node
  or a tag that has no node yet, and the closing character of its collection.
- The unit has no other state; it is a static class.

#### Key Methods

**FindScannerFailure(document, tokens, comments)**: Returns the first failure that the scanner of PyYAML reports for
text that the reader accepted, as a `TokenFailure` (the position and the reason), or `null`. The failures of the scanner
stop PyYAML: no token after them exists for yamllint, so `TokenStream` cuts the tokens there. The checks, each returning
the earliest problem (the first one wins a tie, the more specific checks run first):

- *Directive of the form `%YAML`.* After the word, spaces, a number, a period, a number, spaces, and an optional comment
  are accepted; anything else is a failure at the character where PyYAML stops, with its reason (`expected a digit, but
  found 'x'`, `expected a digit or '.', but found 'x'`, `expected a digit or ' ', but found 'x'`, or `expected a comment
  or a line break, but found 'x'`).
- *Directive name.* A line that starts with a percent sign is a directive, also one that the reader skips and gives no
  token. The name is made of letters, digits, hyphens, and underscores and ends at a space or the end of the line; any
  other character, a tab for example, is a failure with `expected alphabetic or numeric character, but found 'x'`.
- *Anchor and alias names.* An anchor or alias token whose name has a character other than an ASCII letter, a digit, a
  hyphen, or an underscore is a failure at that character, with `expected alphabetic or numeric character, but found
  'x'`. An empty name is always a failure. A name that stops at `?:,]}%@` and a backtick is left alone, because PyYAML
  reads the rest as other tokens, not as a bad name.
- *Reserved first character.* A plain scalar that starts with `%`, `@`, or a backtick is a failure with `found character
  'x' that cannot start any token`.
- *Top-level block scalar.* See `FindParserFailure`; when the first content line of such a scalar starts with a percent
  sign and the name that follows is bad, or starts with a tab, the failure is a scanner failure at the end of the name
  or at the tab.
- *Tabs.* A tab that is not inside a comment, a quoted scalar, or the content of a block scalar is a failure at the tab
  with `found character '\t' that cannot start any token`, because PyYAML skips only spaces between tokens and ends a
  plain scalar at a tab. The first line of a block scalar (its header) takes only spaces and a comment: a tab right
  after the indicators gives `expected chomping or indentation indicators, but found '\t'`, and a tab after spaces gives
  `expected a comment or a line break, but found '\t'`. The rest of the line of a directive that PyYAML skips is not
  checked.

**FindParserFailure(document)**: Returns the first failure that the parser of PyYAML reports for the tokens of the
document, or `null`. The parser works on the tokens and does not stop the token view of the rules, because yamllint
runs its token rules over the scanner tokens only. After a failure of the scanner, when the last token of the cut stream
starts a possible key (a scalar, an alias, an anchor, a tag, or a flow collection start), a failure at or after that key
is dropped, because PyYAML holds the key back and meets the failure of its scanner first. The checks:

- *Document markers.* A document end marker as the first token has no content (`expected the node content, but found
  '<document end>'`). Content after a document end marker, or after a directive (a token, or one that the reader skips,
  found as a line that starts with a percent sign between two tokens), needs a document start marker (`expected
  '<document start>', but found '<kind>'`, with the name that PyYAML gives the kind of the token, or `<stream end>`).
- *Top-level block scalar.* A block scalar that is the whole document (only tags and anchors with valid names before it)
  and whose first content line starts in column 1 is a failure at that line (the first line that is not a comment when
  the content starts with comment lines in column 1), because PyYAML ends the scalar before it. A scalar with an
  indentation indicator (a digit right after the `|` or `>`, before or after a chomping sign), a line that is a
  document marker, and an indented first line are left alone; a digit elsewhere in the header, in an anchor or tag
  name for example, is not an indicator.
- *Colons in a block mapping.* The unit counts the keys of each open block mapping. A colon without a key (the reader
  gives an empty simple key, or none) and a second colon for one key are failures at the colon with
  `expected <block end>, but found ':'`.
- *Anchor that ends with a colon.* The reader takes the colon of `&a: key: v` into the name; a second key on the same
  line is a failure at its colon, with `mapping values are not allowed here`.
- *Flow collections.* A stack of `FlowEntry` follows the entries of each flow collection. A colon (a value token, a
  plain scalar that starts with a colon, or a colon that the reader lost between two tokens) is accepted only when the
  entry has a key and, for a simple key, the key is on the line of the colon; otherwise it is a failure with
  `expected the node content, but found ':'` (at the start of an entry or after a colon) or
  `expected ',' or '}', but got ':'`. A question mark that starts a plain scalar is an explicit key and is accepted at
  the start of an entry; one inside a plain scalar, after a node, or after a colon is a failure. A second node in one
  entry is a failure with `expected ',' or ']', but got '<scalar>'` (or the name of the other kind of node). A comma
  that ends a tag belongs to the tag in PyYAML, so the entry goes on, and a second tag before a node is a failure.

The reasons are the problem texts that PyYAML gives, except where one reason would not be exact for every text that
reaches the same check (the top-level block scalar); there the message describes the cause.

#### Positions and Columns

The checks work with 0-based offsets and give the position with `SourceDocument.GetPosition`, so the line is 1-based
and the column counts code points, as yamllint does.

#### Known Gaps

Text that PyYAML rejects and the unit does not report: a tag with a character that PyYAML cannot read (`!]!str`), an
anchor name that PyYAML ends at a colon in a place other than before a second key (`key: &a: x`, `&a:hr: 63` in a flow
mapping), a directive line in the content of a top-level block scalar that has a valid name, a `|` or `>` that starts a
plain scalar in a flow collection, and a tab in the first line of the content of a block scalar when the tab follows
spaces. They are rare, and the reader or the later checks report most of them on their own. The unit never reports text
that PyYAML accepts: it was compared with PyYAML on thousands of generated files and on the corpus of the verification
tool.

#### Error Handling

A `null` argument throws `ArgumentNullException`. The text and the tokens are never changed, and no check throws for
text that is not well-formed YAML: a token that is out of the range of the text ends the check of its kind.

#### Dependencies

- **SourceDocument** (rules subsystem) — the text, the lines, and the conversion of an offset into a position.
- **TokenStream** (rules subsystem) — the tokens (`SourceToken`, `TokenKind`, `TokenScalarStyle`) that are checked, and
  `TokenFailure`, the result.

#### Callers

- **TokenStream** — asks for the scanner failure while it reads the token view, and cuts the tokens there.
- **SyntaxChecker** (linting subsystem) — asks for the parser failure, and takes the scanner failure from the token
  view, and reports the earlier of the two as the `syntax` problem.

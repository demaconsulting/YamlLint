### TokenStream

![Rules Structure](RulesView.svg)

#### Purpose

`TokenStream` is the token view of a document. It reads the YAML text once with the YAML scanner and gives the
token-based rules the tokens and comments of the text, each with the exact extent of its characters, so that a
rule can count the spaces between two tokens and report where a violation is. It also exists so that a later fix can
replace exactly those characters: every position carries the offset into the text, not only a line and column.
The unit is the only place in the `Rules` subsystem that uses the YAML library, so that no type of the library
appears in a rule.

#### Data Model

All types are internal, immutable, and safe for concurrent use.

- `SourcePosition` (readonly record struct): `Index` (0-based UTF-16 offset into `SourceDocument.Text`), `Line`
  (1-based), and `Column` (1-based, counted in Unicode code points).
- `TokenKind` (enumeration): `StreamStart`, `StreamEnd`, `Directive`, `DocumentStart`, `DocumentEnd`,
  `BlockSequenceStart`, `BlockMappingStart`, `BlockEnd`, `FlowSequenceStart`, `FlowSequenceEnd`, `FlowMappingStart`,
  `FlowMappingEnd`, `BlockEntry`, `FlowEntry`, `Key`, `Value`, `Alias`, `Anchor`, `Tag`, and `Scalar`.
- `TokenScalarStyle` (enumeration): `None` (not a scalar), `Plain`, `SingleQuoted`, `DoubleQuoted`, `Literal`, and
  `Folded`.
- `SourceToken` (sealed class): `Kind`, `Start`, `End` (the extent is half open: `End` is just after the last
  character), `ScalarStyle`, `Value`, and the helpers `IsExplicitKey` (a `Key` of one character, the question mark) and
  `IsBlockScalar`. `Value` is the decoded text of a scalar (escapes resolved, line breaks folded), the name of an anchor
  or alias without its `&` or `*`, the handle and suffix of a tag, and the empty string for any other token. The
  constructor rejects an end before the start and a `null` value.
- `SourceComment` (sealed class): `Start` (the number sign), `End`, `Text` (from the number sign to the end of the
  line, trailing spaces included, terminator excluded), `IsInline`, `TokenBefore`, `TokenAfter`, `PreviousInGap`,
  and `FollowsBlockScalar`.
- `TokenFailure` (sealed class): `Position` where the scanner stopped and `Message`, the reason for diagnostics.
- `TokenStream` (sealed class): `Tokens` and `Comments` (read-only wrappers over the lists that the reader builds),
  `Failure` (or `null`), `CheckedCount`, and the factory `Read(document)`.

Invariants: the first token is `StreamStart` and, without a failure, the last is `StreamEnd`; the start offsets of the
tokens never decrease; every extent is ordered; the comments are in text order; `TokenAfter` is `TokenBefore + 1`; and
`CheckedCount` is the number of tokens without a failure and, with a failure, the number of tokens minus two but at
least 0.

#### Key Methods

**TokenStream.Read(document)**: Reads the token view of a document.

- *Parameters*: `SourceDocument document` - the document; its text and line table are used.
- *Returns*: `TokenStream`.
- *Preconditions*: `document` is not `null`.
- *Postconditions*: never throws for text that is not well-formed YAML.

Algorithm:

1. Scan the text once with the SharpYaml scanner (`Scan`), as YAML 1.2 (see below). Stop at the first
   exception and record the failure: a positioned exception gives its start offset and its reason (without the
   position prefix, in the words of PyYAML), and an exception without a position (a verbatim tag that is not a URI)
   gives the end offset of the last token that was read (or 0). The scanner reports no comment tokens and no error
   tokens, so the comments are found in the text between tokens (step 4), and the failure of a text always comes from
   an exception. A multi-line plain scalar that the scanner delivered last, when the failure is a mapping value where
   none is allowed, is held back, as the scanner of PyYAML holds it until it knows whether it is a key.
2. Map every scanner token to a `SourceToken`. Only the offset of each scanner mark is used; the line and column are
   computed by `SourceDocument.GetPosition`, because the scanner marks are wrong at the end of text without a final line
   break, and every offset is the offset of the text. The extents are those of the scanner (a
   simple key is empty, the question mark of an explicit key is one character, brackets, braces, document markers, and
   directives have an extent). The scalar, anchor, alias, and tag tokens also take the value of the scanner token, which
   the rules that compare keys and names use, and which a fixer needs to rewrite a token without changing what it holds.
3. The scanner gives the empty key of a mapping entry without a key (`: value`) the position of an earlier possible
   key, which is before the token that precedes it. A token that starts before the token before it is moved to the
   start of the next token that is not before that one, so that the start offsets never decrease.
4. Place each comment between the tokens. A comment is the text from a number sign to the end of the line in the gap
   between two tokens (a number sign that follows white space or starts the gap), and the comment of the header of a
   block scalar, which lies inside the extent of the scalar token after its indicator (`key: | # comment`); the header
   comment is left out of the list, because yamllint does not see it. The start offsets of the tokens never decrease, so
   a binary search finds the last token that starts at or before the comment (`TokenBefore`); the next token is
   `TokenAfter`. `IsInline` is true when the text before the number sign on its line holds anything other than white
   space. `FollowsBlockScalar` is true when the token before is a literal or folded scalar. `PreviousInGap` is the index
   of the previous listed comment with the same token before it.
5. After a failure, only the tokens that are followed by two more tokens can be checked, because yamllint needs two
   tokens of look-ahead and the scanner holds tokens back until a simple-key decision: `CheckedCount` is the number of
   tokens minus two, at least 0. Comments whose token before is at or after `CheckedCount` are left out. Without a
   failure `CheckedCount` is the number of tokens and no comment is left out.
6. Always ask `PyYamlStrictness.FindScannerFailure` for the first place where the scanner of PyYAML would stop on the
   same text (a tab between tokens, for example). When the scanner of the library did not fail, or failed at or after
   that place (`RejectedEnd`: the end of the text that the scanner rejected), that is recorded as the `Failure`, the
   tokens that start at or after its offset are removed, and steps 4 and 5 apply as for any failure, so that the rules
   check the tokens that yamllint checks before the error. A failure of the parser of PyYAML (a bare document after
   `...`, a colon without a key) does not stop the stream, because the rules of yamllint read the scanner tokens only;
   the syntax check asks `PyYamlStrictness.FindParserFailure` for it.

**LenientYaml (LineBreaks and ParsedEvents)**: the library reads the text once, as YAML 1.2, so that a layout that YAML
1.2 does not allow is a syntax problem even where the readers of YAML 1.1 (libyaml, PyYAML, and the reader that this
library used before, YamlDotNet) accept it. There is no second attempt on a changed copy of the text: the work is one
scan and one parse, each linear in the length of the text, and every offset and mark is a position in the user's file. A
few rules keep what the former reader did, and each is one pass over the line breaks or the events:

- *Line breaks.* The next line, line separator, and paragraph separator characters are line breaks for the former
  reader and text for SharpYaml. The former reader rejected them in plain scalars, keys, double-quoted scalars,
  comments, block scalars, and flow collections, and counted them as lines, so they stay line breaks:
  `LineBreaks.Normalize` gives the reader a text of the same length in which each of them is a line feed (one pass, no
  offset changes).
- *Layouts of YAML 1.1.* A flow collection whose content or closing indicator is at or left of the indentation of its
  block, a quoted scalar with a continuation line that is not indented, a comment that is not separated from the token
  before it, an alias key written `*a:`, a tab that indents a double-quoted continuation line, the characters `!`, `,`,
  and `[` `]` in a shorthand tag, the tag `!!`, and a control character are failures, as YAML 1.2 defines them (the
  productions `s-flow-line-prefix`, `s-separate-in-line`, `ns-anchor-char`, `ns-tag-char`, and `c-printable`). They
  are listed, with the production of each, in the design of the OTS item and in the user guide.
- *Events.* `ParsedEvents.Read(text)` reads the events with a nesting limit of 1,000 levels and validates that a global
  tag is a well-formed URI. It applies the rules that follow, which are about what the former reader rejected or read
  differently, in one pass over the events: a plain scalar of a flow collection that continues on a line that is not
  indented more than the block collection (SharpYaml checks only the line that starts a token) is a failure; a tag that
  has no node and that a comma and white space, a closing brace, or a closing bracket follows directly is a failure (the
  token view applies the same rules, and stops there); and a block scalar that ends the text in a line of only spaces
  without a line break has the value that the former reader gave (SharpYaml adds a line break), which is why the
  `new-line-at-end-of-file` fix is refused for it as before.
- *Configuration.* The empty node of an empty document is placed where the next token ends, as the former reader placed
  it, an alias error of a configuration is reported at the start of the text with the former words, and the error of a
  configuration nested deeper than 100 levels is at the place that the former reader gave.

**SourceToken.IsExplicitKey / IsBlockScalar**: Derived from the kind, the extent, and the scalar style.

#### Error Handling

A `null` document throws `ArgumentNullException`. A `SourceToken` whose end is before its start throws
`ArgumentException`; a token without value, a comment without text, and a failure without message throw
`ArgumentNullException`. No error of the scanner escapes: a `YamlException`, an `InvalidOperationException` (a verbatim
tag that is not a URI), and any other exception type become the `Failure`.
`TokenFailure.IsParserFailure(exception)` is the one decision, shared by every unit that reads text with the YAML
library (the syntax check, the directive reader, the data snapshot of the fixer, the line wrapper, the quoting test, and
the configuration loader): every exception is a failure of the text except out of memory, an access violation, and a
cancellation.

The known differences from the checks of yamllint that come from the YAML library are listed in the design of the
`SharpYaml` OTS item: text that the scanner rejects but yamllint accepts (a layout of YAML 1.1) is a
syntax problem and ends the stream; and after a failure the look-ahead of the two libraries differs slightly. A tab
after a value, which the scanner reads, is a failure of the stream too (step 6), as in yamllint.

#### Dependencies

- **SharpYaml** (OTS) - the `Scanner`, its tokens, and their marks, and the `Parser` through `ParsedEvents`; used
  only inside this unit.
- **SourceDocument** - the text, the line table, and `GetPosition`; the document also owns the stream and creates it
  on first use.
- **PyYamlStrictness** - the first failure that the scanner of PyYAML reports on text that the scanner of the library
  reads.

#### Callers

- **SourceDocument** - `Tokens` creates the stream once per document, on first use.
- The token-based rule units - read `Tokens`, `Comments`, `CheckedCount`, and `Failure` through `SourceDocument.Tokens`.

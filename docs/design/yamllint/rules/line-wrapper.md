### LineWrapper

![Rules Structure](RulesView.svg)

#### Purpose

`LineWrapper` is the wrapping policy of the fix of the `line-length` rule: how a line that is longer than the limit is
shortened without changing the data that the YAML loads to or how its values are written, and why a line that cannot
be shortened that way is left. It looks at what the line is and picks the one way to shorten it that keeps the style
of every scalar. Only lines over the limit, and the paragraph of a folded scalar that holds one, change. A line that it
leaves gets a reason, which the fix run prints as a `not fixed` note. With unsafe fixes, it can also turn a quoted value
with line breaks into a folded block scalar.

#### Data Model

- `LineWrapPlanner` (internal sealed class): created for one document, the limit, the test of the rule for a line that
  it accepts although it is too long, and the `FixContext` (the line terminator, whether unsafe fixes are applied, and
  the most blank lines in a row). It reads the document once: the tokens by line, the comments that stand on a line of
  their own and those that follow content, the block scalars, and the number of open flow collections after each
  token. It is not safe for concurrent use; the rule creates one for each analysis. Its public reason texts are
  constants, so that the tests and the documentation use the same words.
- `LineWrapPlanner.LinePlan` (internal readonly record struct): the edits of a line, which belong together, the reason
  when there are no edits, whether the edits are a safe or an unsafe fix, and the edits of the safe fallback of an
  unsafe fix, when it has one.
- `GreedyBreaker` and `BreakPoint` (internal): a break point is the range of white space that a line break replaces, in
  indexes of the line text; the breaker is static and stateless. It also finds the single spaces of a text and splits a
  text into the pieces that the breaks make.
- `CommentWrapper` (internal static class): the re-wrap of a comment.
- `FoldedScalarWriter` (internal static class) and `FoldedScalar` (internal sealed record): the writer of a value as the
  content of a folded block scalar, and its result: the header indicators and the content lines, or the reason why the
  value cannot be written.
- `QuotedScalarWriter` (internal static class): the writer of a value as a double-quoted scalar with escaped line
  breaks, which the scalar text fixer uses, and as a double-quoted or single-quoted scalar on one line, which the fix
  of `quoted-strings` uses. The `line-length` fix never uses it.
- `ScalarTextFixer` (internal sealed class): created by the line-based rules (`trailing-spaces`, `empty-lines`,
  `new-line-at-end-of-file`) for one document and one analysis. It finds the scalar that spans lines at an offset,
  checks whether edits keep the values of the scalars, and turns the edits of a rule for such a scalar into edits
  that keep its value. It is not safe for concurrent use.

#### Key Methods

**LineWrapPlanner.Plan(line)**: The `LinePlan` of one long line. A plan has edits only when every line that it writes
fits within the limit or is accepted by the rule; otherwise it has no edits and, where the case is known, a reason. The
order of the cases is fixed:

1. A comment on a line of its own is re-wrapped by `CommentWrapper` (no reason when it is left).
2. The content of a block scalar that is an explicit key (`? |` or `? >`) is never changed (`ReasonKey`). The content of
   a literal block scalar is never changed: reason `ReasonLiteral` ("cannot shorten without changing how the value is
   written; reflow by hand, or use `>` if the line breaks don't matter").
3. The content of a folded block scalar: a line that is more indented than the content, or starts with a tab, keeps its
   line breaks (`ReasonMoreIndented`). Otherwise the run of lines of text around the long line (up to a blank line, a
   more-indented or tab-led line, or the end of the scalar) is joined with single spaces, which is what a loader reads,
   and broken again greedily at its single spaces; one edit replaces the run. A run in a scalar with an explicit
   indentation indicator, or with a line that ends in a space or tab, is left (`ReasonFoldedParagraph`), because
   loaders read such text differently. Several long lines of one run give the same edit; the engine applies it once.
4. A comment behind content (behind a value, a key, a flow collection, or the header of a block scalar) is never moved
   and the line is never broken: `ReasonCommentOnly` when the content before the comment fits, `ReasonComment`
   otherwise. A `# yamllint` directive comment is no exception: a `disable-line` directive applies to the line it is on,
   so neither the directive nor the content moves. A line that a `disable-line rule:line-length` directive covers has no
   problem, so it is not planned.
5. Inside a flow collection, the line is broken after its commas when every piece fits (the edits replace the blanks
   behind a comma by a line break and the indentation of the collection or of its context). Otherwise the scalar that
   crosses the limit is broken as in case 6, and when that does not fit either, the line is left with `ReasonKey` for
   a key and `ReasonFlow` otherwise.
6. A key (a scalar that is directly followed by its colon on its line, or the scalar of an explicit key `? key`, after
   its anchor and tag) is never rewritten (`ReasonKey`). A plain,
   single-quoted, or double-quoted scalar that is not a key is broken at its single spaces, in its style; a value that
   does not fit behind its key may move to the next line, indented two spaces deeper than the key or at the column of
   the value behind a sequence marker, with its tag and anchor. A space after a backslash in a double-quoted scalar is
   part of the value and is not a place to break. When no break makes every piece fit, the line is left
   (`ReasonCannotBreak`).
7. The fold of case 6 (`PlanFold`): a single-quoted or double-quoted scalar whose value has a line feed, outside of flow
   collections, that follows a colon or a sequence marker on its first line and has nothing but blanks behind its
   closing quote, can become a folded block scalar written by `FoldedScalarWriter`, with the content two spaces deeper
   than the key or the marker, the anchor and the tag in front of the header, and the indentation indicator relative to
   the key or the marker. The header line must fit too. The fold is not planned when a line below, after any blank
   lines, is indented at least as deep as the content, such as a deeper comment line that would become content, or when
   the block keeps its final line breaks (`>+`) and a blank line follows directly (`ReasonFoldTakesIn`, "the folded
   block would take in the blank or comment lines below it") or the scalar ends the file (`ReasonFoldEndsFile`, "the
   folded block would end the file with a blank line"). With unsafe fixes the fold is the first choice and is an unsafe
   fix, and it carries the in-place breaks as its fallback (`LinePlan.Fallback`, then `RuleFix.Fallback`), which the
   engine applies when it refuses the fold, so that a run with unsafe fixes never fixes fewer lines than one without.
   Without them the breaks come first, and the fold is offered as an unsafe fix only when the breaks do not fit, so that
   a plain run reports the problem as fixable with the unsafe fixes. When nothing fits and unsafe fixes are on, the
   reason names why the fold was not possible.
8. The header of a block scalar that does not fit behind its key (the key itself fits) moves to the line below the key,
   indented two more spaces than the key; the content lines stay as they are, because they are indented more than the
   key. A quoted or plain scalar that ends within the limit in a flow collection, and is followed beyond the limit by
   the closing bracket or a comma, is broken as in case 6, unless it is a key (`ReasonKey`). The header of a block
   scalar that is an explicit key is left with `ReasonKey`.

An alias, an anchor, a tag, and a line that is none of these have no fix and no reason.

**FoldedScalarWriter.Write(value, indent, indicator, max, isAccepted, maxEmptyLines)**: Refuses a value with a
character that is not `c-printable`, an unpaired surrogate, a carriage return, a next line, a line or paragraph
separator, or a byte order mark (YamlDotNet accepts some of them in a block scalar, so the data check would not catch
them, and YAML 1.1 reads some as line breaks), a line that ends in a space or tab, and a value of line feeds only. It
splits the value at its line feeds after the trailing ones: leading empty lines are blank lines; between two lines of
text, `g` empty lines are written as `g + 1` blank lines, or `g` when either line is more indented (starts with a space
or a tab), because only then is the line break kept; a more-indented line is written as it is, and a line of text is
broken greedily at its single spaces. The trailing line feeds choose the chomping: none `-`, one clip, more `+` with the
extra ones as blank lines. The indentation indicator `indicator` is written when the first line of text starts with
white space, and must be 1 to 9. The value is refused when a run of blank lines is longer than `maxEmptyLines` or a
written line is too long and not accepted.
**GreedyBreaker.Break(line, candidates, max, indent)**: Takes the last candidate that keeps the first piece within the
limit, then does the same for the rest of the line, where every piece after the first starts with `indent` spaces. A
piece that has no candidate before the limit is broken at the next candidate when it is a single word, and not when it
holds several words. Widths are in code points.

**CommentWrapper.Plan(document, comments, line, max, newLine, isAccepted)**: Finds the prefix of the comment
(indentation, number signs, and the spaces after them); leaves alone a comment that is a directive, a shebang or without
a space after the number sign, or has no words. A decorative border of number signs that is too wide gives up the spaces
in front of it. Otherwise the comment has one of three shapes. Prose is filled into lines of at most `max` code points;
the words that do not fit go to the front of the next line when it is a comment of the same prefix and prose, and that
line is filled again, until a line is short enough. A list item (`-`, `*`, `+`, a number with `.` or `)`) is wrapped
with a hanging indent under its text, and the continuation lines of the item take the overflow. Commented-out YAML (a
flow collection, or a key with a quoted, flow, or single-word value) is broken at its spaces with a hanging indent of
two spaces and does not take the lines after it. A URL is a word like any other. A paragraph ends at a bare number sign,
a line with another prefix, a line that is not prose, and a line that is not a comment. A word longer than a line stays
whole on a line of its own; a list item that is one such word keeps its marker on a line and puts the word on the
next\nline, at the indentation of the comment; when that line is accepted by the rule only without the spaces that
indent it (the rule skips one space after the number signs), the indent is given up. Runs of spaces in a changed line
become one space. The result is one edit that replaces the lines of the paragraph that change.

**QuotedScalarWriter.Write(value, firstLineLength, indent, max, newLine)**: Writes the value with the escapes that YAML
defines for characters that cannot stand for themselves, and breaks it with an escaped line break (a backslash at the
end of a line joins it to the next line, whose leading spaces are not part of the value). A line of the text ends after
an escaped line feed, so that each line of a text is a line of the scalar; a break within a line goes after a space when
one is near enough, otherwise where the line is full; an escape or a surrogate pair is never split; a space that would
start a continuation line is written escaped. Returns `null` when the width leaves no room for a character on a line.

**ScalarTextFixer.ScalarAt(offset)**: The scalar token that spans lines and contains the offset, found by a binary
search over the scalars that span lines, or `null`.

**ScalarTextFixer.Fix(scalar, edits, appended)**: Applies `edits` to a copy of the text and compares the values of all
the scalars (YamlDotNet events) before and after; when they are the same, `edits` is returned as it is. Otherwise it
returns the rewrite of `scalar`, planned once per scalar by `LineWrapPlanner.PlanScalarRewrite` (a block scalar is
written as a double-quoted scalar after its key, with its header comment behind it, and the line breaks that follow it
kept; a plain or quoted scalar is rewritten as a double-quoted scalar by `QuotedScalarWriter`) with the limit of the
context, and `appended`
follows the last edit of the rewrite. The rewrite is empty when the scalar cannot be rewritten.

**ScalarTextFixer.KeepsValues(edits)**: The check that `Fix` makes, available alone: applies `edits` to a copy of the
text and tells whether the values of all the scalars stay the same. The `trailing-spaces` rule uses it for a block
scalar, which it never rewrites: the edits that keep the values are its fixes and the other findings stay without a fix.

**QuotedScalarWriter.WriteDouble(value)** and **QuotedScalarWriter.WriteSingle(value)**: Write a value on one line, as a
double-quoted scalar with every character that cannot stand for itself escaped, or as a single-quoted scalar with each
single quote doubled. `WriteSingle` returns `null` for a value with a character that a single-quoted scalar cannot hold:
a tab, a line break, a control character, a character outside the printable set of YAML, or a lone surrogate. A `null`
value throws `ArgumentNullException`.

#### Error Handling

A line that cannot be shortened gives no edits and, for the known cases, a reason, which the rule reports with the
problem and the fix run prints. Null arguments throw `ArgumentNullException`. Every plan is checked afterwards by the
fixing engine, which refuses a fix that would change the loaded data, add a problem of any enabled rule, or keep the
line too long. The units perform no I/O.

#### Dependencies

- **SourceDocument**, **TokenStream**, **SourceToken**, **SourceComment**, **SourceLine** (rules subsystem) — the views
  of the document.
- **FixableRule** — `TextEdit`.
- **ScalarResolver** — whether a plain scalar is text under YAML 1.1 and under YAML 1.2.
- **YamlDotNet** (OTS) — the parser events that give the value of a scalar for the fold and the rewrite.

#### Callers

- **LineLengthRule** — creates a planner for the document and asks for the edits of each long line that the rule does
  not accept.

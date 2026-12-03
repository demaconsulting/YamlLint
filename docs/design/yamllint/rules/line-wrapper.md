### LineWrapper

![Rules Structure](RulesView.svg)

#### Purpose

`LineWrapper` is the wrapping policy of the fix of the `line-length` rule: how a line that is longer than the limit is
shortened without changing the data that the YAML loads to. It looks at what the line is and picks the gentlest way to
shorten it. Only lines over the limit change.

#### Data Model

- `LineWrapPlanner` (internal sealed class): created for one document, the limit, the test of the rule for a line that
  it accepts although it is too long, and the line terminator. It reads the document once: the tokens by line, the
  comments that stand on a line of their own and those that follow content, the block scalars, and the number of open
  flow collections after each token. It is not safe for concurrent use; the rule creates one for each analysis.
- `GreedyBreaker` and `BreakPoint` (internal): a break point is the range of white space that a line break replaces, in
  indexes of the line text; the breaker is static and stateless.
- `CommentWrapper` (internal static class): the re-wrap of a comment.
- `QuotedScalarWriter` (internal static class): the last resort, and the writer of a value as a double-quoted or
  single-quoted scalar on one line, which the fix of `quoted-strings` uses.
- `ScalarTextFixer` (internal sealed class): created by the line-based rules (`trailing-spaces`, `empty-lines`,
  `new-line-at-end-of-file`) for one document and one analysis. It finds the scalar that spans lines at an offset,
  checks whether edits keep the values of the scalars, and turns the edits of a rule for such a scalar into edits
  that keep its value. It is not safe for concurrent use.

#### Key Methods

**LineWrapPlanner.Plan(line)**: The edits that shorten one long line, which belong together, or none. The order of the
strategies is fixed:

1. A comment on a line of its own is re-wrapped by `CommentWrapper`.
2. The content of a block scalar: a folded scalar is broken at its single spaces unless the line is more indented than
   the scalar or starts with a tab; a literal scalar, and a folded line that cannot be broken to fit, is rewritten as a
   double-quoted scalar. A comment in the header of the block scalar stays behind the quoted scalar.
3. A comment behind content, or in the header of a block scalar, moves to a line of its own above the content, with the
   indentation of the content, when the content alone fits and the comment is not a `# yamllint` directive. When the
   content is the last line of a scalar that started on an earlier line, the comment moves above the first line of the
   scalar, because a comment inside a scalar would be part of its value.
4. A flow collection is broken after its commas (the edits replace the blanks behind a comma by a line break and the
   indentation), with the indentation of the collection or of its context.
5. A plain, single-quoted, or double-quoted scalar that is not a key is broken at its single spaces. A value that does
   not fit behind its key may move to the next line, indented, with its tag and anchor. A space after a backslash in a
   double-quoted scalar is part of the value and is not a place to break.
6. When the breaks do not make every piece fit, or no break is possible, and the rule does not accept the long word, the
   value is rewritten by `QuotedScalarWriter`; a plain scalar that does not load as a string under YAML 1.1 and under
   YAML 1.2 is never rewritten, because quoting it would change its type under one schema (`ScalarResolver` decides,
   with `Canonical` and `CanonicalYaml12`).

7. A key that is too long, a single-line scalar that starts its line in a block mapping and is followed by its colon,
   is rewritten as an explicit key: a question mark, the key as a double-quoted scalar written by
   `QuotedScalarWriter`, and the colon on the next line at the indentation of the question mark. A key in a flow
   collection, behind a sequence entry, or with a tag or anchor in front of it, and a plain key that does not load as
   a string, are left.
8. The header of a block scalar that does not fit behind its key (the key itself fits) moves to the line below the key,
   indented two more spaces than the key; the content lines stay as they are, because they are indented more than the
   key. A quoted or plain scalar that ends within the limit in a flow collection, and is followed beyond the limit by
   the closing bracket or a comma, is broken as the scalars of strategy 5.

An alias, an anchor, a tag, and a line that is none of these have no fix.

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
kept; a plain or quoted scalar is rewritten like in the last resort) with the limit of the context, and `appended`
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

A line that cannot be shortened gives no edits, which the rule reports as a problem without a fix. Null arguments throw
`ArgumentNullException`. Every plan is checked afterwards by the fixing engine, which refuses a fix that would change
the loaded data. The units perform no I/O.

#### Dependencies

- **SourceDocument**, **TokenStream**, **SourceToken**, **SourceComment**, **SourceLine** (rules subsystem) — the views
  of the document.
- **FixableRule** — `TextEdit`.
- **ScalarResolver** — whether a plain scalar is text under YAML 1.1 and under YAML 1.2.
- **YamlDotNet** (OTS) — the parser events that give the value of a scalar for the rewrite.

#### Callers

- **LineLengthRule** — creates a planner for the document and asks for the edits of each long line that the rule does
  not accept.

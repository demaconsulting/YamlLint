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

#### Key Methods

**LineWrapPlanner.Plan(line)**: The edits that shorten one long line, which belong together, or none. The order of the
strategies is fixed:

1. A comment on a line of its own is re-wrapped by `CommentWrapper`.
2. The content of a block scalar: a folded scalar is broken at its single spaces unless the line is more indented than
   the scalar or starts with a tab; a literal scalar, and a folded line that cannot be broken to fit, is rewritten as a
   double-quoted scalar. A block scalar with a comment in its header is left alone.
3. A comment behind content moves to a line of its own above the content, with the indentation of the content, when the
   content alone fits and the comment is not a `# yamllint` directive.
4. A flow collection is broken after its commas (the edits replace the blanks behind a comma by a line break and the
   indentation), with the indentation of the collection or of its context.
5. A plain, single-quoted, or double-quoted scalar that is not a key is broken at its single spaces. A value that does
   not fit behind its key may move to the next line, indented, with its tag and anchor. A space after a backslash in a
   double-quoted scalar is part of the value and is not a place to break.
6. When the breaks do not make every piece fit, or no break is possible, and the rule does not accept the long word, the
   value is rewritten by `QuotedScalarWriter`; a plain scalar that does not load as a string is never rewritten, because
   quoting it would change its type (`ScalarResolver` decides).

A key, an alias, and a line that is none of these have no fix.

**GreedyBreaker.Break(line, candidates, max, indent)**: Takes the last candidate that keeps the first piece within the
limit, then does the same for the rest of the line, where every piece after the first starts with `indent` spaces. A
piece that has no candidate before the limit is broken at the next candidate when it is a single word, and not when it
holds several words. Widths are in code points.

**CommentWrapper.Plan(document, comments, line, max, newLine)**: Finds the prefix of the comment (indentation, number
signs, and the spaces after them); leaves alone a comment that is a list item, a directive, a shebang or without a space
after the number sign, commented-out YAML (a key with a single word), or that has a URL, or no words. Otherwise it fills
the words into lines of at most `max` code points; the words that do not fit go to the front of the next line when it is
a comment of the same prefix and prose, and that line is filled again, until a line is short enough. A paragraph ends at
a bare number sign, a line with another prefix, a line that is not prose, and a line that is not a comment. A word
longer than a line stays whole on a line of its own, and runs of spaces in a changed line become one space. The result
is one edit that replaces the lines of the paragraph that change.

**QuotedScalarWriter.Write(value, firstLineLength, indent, max, newLine)**: Writes the value with the escapes that YAML
defines for characters that cannot stand for themselves, and breaks it with an escaped line break (a backslash at the
end of a line joins it to the next line, whose leading spaces are not part of the value). A break goes after a space
when one is near enough, otherwise where the line is full; an escape or a surrogate pair is never split; a space that
would start a continuation line is written escaped. Returns `null` when the width leaves no room for a character on a
line.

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
- **ScalarResolver** — whether a plain scalar is text.
- **YamlDotNet** (OTS) — the parser events that give the value of a scalar for the rewrite.

#### Callers

- **LineLengthRule** — creates a planner for the document and asks for the edits of each long line that the rule does
  not accept.

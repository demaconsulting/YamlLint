### IndentationRule

![Rules Structure](RulesView.svg)

#### Purpose

`IndentationRule` implements the yamllint rule `indentation`: it requires the lines of block and flow collections to be
indented consistently. Nested content that is not indented the same way at every level makes the structure of a file
hard to see, and one style for the whole project keeps files uniform.

#### Data Model

`IndentationRule` is an internal sealed class that implements `IFixableRule` (which extends `ILintRule`). Its state is
the option `spaces` (a whole number of at least 1, or no number for `consistent`, the default), the option
`indent-sequences` (`true`, the default, `false`, `whatever`, or `consistent`, held as the private enumeration
`SequenceIndent`), and the option `check-multi-line-strings` (default `false`), so the instance is immutable and safe
for concurrent use. It exposes a static `RuleDescriptor` with the identifier `indentation` that the catalog lists. The
rule reads the token view of the document (`SourceDocument.Tokens`) and the text, for the scalars that span lines. Its
fixes are in the layout phase, need no data relaxation, and the descriptor states the fixability partial.

The state of one check is kept in a private `Walker` that is created for each document, so nothing that a document shows
(the number of spaces that `consistent` found, the style that `indent-sequences: consistent` found) reaches the next
document. The walker holds a stack of open nodes (`Node`): the document (`Root`), a block mapping or sequence, a flow
mapping or sequence, an entry of a block sequence, a key, and a value. Each node has the indentation that the lines of
the node have; a flow collection also has the indentation of the line that opened it, a key has a flag for the question
mark, and a block sequence has a flag for a sequence that has no token of its own (see below).

`IndentedLine` (an internal nested record) is the expected indentation of one line: the line number, the number of
spaces that the line has, the number that it should have (negative when no number can be right), and whether the line
continues a scalar. Its `Message` is the text of the finding for a line whose numbers differ.

The fix uses three small internal types of the unit. `IndentationShifts` is what the second walk of the fix records: for
each line the number of characters that it moves by (negative to the left), the line whose finding causes the move, the
block scalars (`BlockScalarLines`: the first and last line of the content and the number of spaces of its first line),
and the lines that start with content with the indentation that they have. `IndentationLineMover` is a static class
that turns these into edits of the spaces that start the lines, and decides how far the comments move.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows the three options. `spaces` is
read with `ReadIntegerOrWord` (a whole number of at least 1, or the word `consistent`), `indent-sequences` with
`ReadBooleanOrWord` (a boolean, or the words `whatever` and `consistent`), and `check-multi-line-strings` with
`ReadBoolean`. A value of another kind, a number below 1, any other word, and any other option name are reported
together as problems.

**GetExpectedIndentation(document)**: Validates the argument and walks the checked tokens of the document once,
returning an `IndentedLine` for every line that starts with content, in the order of the tokens, and, when
`check-multi-line-strings` is true, for every continuation line of a scalar that has content. This list is the input for
a fix that re-indents a document: it says, for each line, what the line has and what it should have, so a fixer does not
have to repeat the computation of the rule. It is internal to the library; the rule itself is the public behavior.

**Analyze(document, context)**: Yields one fix for each finding that `Check` reports, in line order, which returns the
findings of this analysis so that the report and the fix cannot disagree. The analysis walks the document once as the
check does. When there is no finding it ends. Otherwise it walks the document a second time with the number of spaces
and the way of indenting sequences that the first walk settled (2 spaces when the document shows no nested level), and
with the columns that the tokens will have: the walker keeps, for each line, the number of characters that it moves by,
and the column of every later token is its column plus the move of its line, so a node that opens on a moved line
expects its children where the moved line puts them. A decision that depends on the document as it is, such as whether a
sequence under a key starts at the column of the key, uses the original columns, which the nodes keep next to the moved
ones. The second walk therefore gives each line the indentation that a check of the fixed text expects, and a second
pass of the engine finds nothing to do. The lines of a scalar that continues on further lines move as follows. A plain
or quoted scalar, and a flow collection, moves by the number of characters that its first line moves, or, with
`check-multi-line-strings`, each continuation line of a plain or quoted scalar is moved to where the check expects it. A
block scalar moves as a whole by the same number of characters for all its lines, so its relative indentation is kept:
by the move of its header line, or, with `check-multi-line-strings` and no indentation indicator, by the number of
characters that puts its first line where the check expects it. A line that consists of spaces only moves when it
belongs to a block scalar and has more spaces than the content indentation of the scalar, because the spaces beyond that
are content. A line of a block scalar that is indented differently from the first line of the scalar is reported by the
check and keeps its place, so its finding has no edit.

A comment on a line of its own moves like the content line that it is indented like (compared with the indentation that
the lines have in the document as it is): the line after it, or, when that does not match, the line before it, or, when
neither matches, the line after it; a comment that follows another comment of its own line in the same place moves like
that comment. A comment that is accepted by `comments-indentation` before the fix, being indented like one of its
neighbors, is therefore accepted after it, and the two fixes do not undo each other. The edits of the lines that a
finding moves are all in the fix of that finding, so a block is never moved in parts: the edits of a line belong to the
last finding at or before the line that causes the move, which is the line whose indentation is wrong. A line that is
indented with a tab is not moved.

**Check(document)**: Validates the argument when it is called and returns the findings lazily: the lines whose found and
expected indentation differ, as `wrong indentation: expected N but found M` at the column after the spaces, or `wrong
indentation: expected at least M+1` when the expected number is negative.

The walk follows the algorithm that yamllint documents, on the tokens of the YAML scanner. For each checked token (all
tokens of text that the scanner read to its end, and all but the last two otherwise, see `TokenStream.CheckedCount`),
the walker does these steps in order:

1. **Lint.** A token is visible unless it is the start or end of the stream, the end of a block, or a scalar with an
   empty value (an empty quoted scalar, or a block scalar without content). A visible token that starts on a later line
   than the last visible token ended on is the first of its line. Its expected indentation is that of the innermost
   open node; for a closing bracket or brace it is the indentation of the line that opened the collection; and for any
   token other than a colon in the key of a question mark it is the indentation of the key, plus the number of spaces.
2. **Scalars.** With `check-multi-line-strings`, each line after the first of a scalar that spans lines, other than a
   blank line, is checked: a plain scalar against the column of its first character, a quoted scalar against the column
   after its quote, and a block scalar against the indentation of its parent plus the number of spaces, where the
   parent is the entry of a sequence, the question mark of a key, the key of the value when the scalar is on the line of
   the key, or the value when the scalar starts a line of its own. For the key and the value of a question mark, the
   parent is the column of the scalar itself.
3. **Update the line.** The last visible line becomes the line on which the token really ends (a scalar can end after
   the line breaks that follow it), and the indentation of a first token becomes the indentation of the line.
4. **Open nodes.** A block mapping start, block sequence start, or key opens a node at the column of the token. A flow
   collection start opens a node at the column of the next token when it is on the same line, and otherwise one level
   below the line that opened it. A hyphen opens, when the entry is not empty, a block sequence that has no token of its
   own if the innermost node is not a sequence (a sequence under a key that is not indented), and then an entry at the
   column of the next token, or one level below the hyphen when the content starts on a later line. A colon opens a
   value unless the value is empty: at the column of the next token when it is on the line of the key, one level below
   the key when it is on a later line, and for a sequence on a later line as the option `indent-sequences` says. An
   anchor or tag that ends the line of the colon is skipped to find the first token of the value.
5. **Close nodes.** A closing bracket, brace, or block end closes the node that it ends. An entry ends before the next
   hyphen or the end of its sequence; a value ends after its last token unless the token is an anchor or tag; a key ends
   before the end of its collection or the next key. The entry and the sequence that was made up for it end together.

The number of spaces of a level is the one given by the option, or, for `consistent`, the first difference between a
nested level and its parent that the walk meets (a nested key, an entry, a flow collection that starts a level below its
line, a block scalar, or an indented sequence), and it is then kept for the rest of the document. For
`indent-sequences: true` and a sequence that is not indented while the number of spaces is not known yet, no number is
right and the expected indentation is negative. For `indent-sequences: consistent`, the first sequence under a key that
is indented or not sets the style of the others.

#### Error Handling

An invalid option is data returned by `Create`. A `null` document or context throws `ArgumentNullException` when
`Check`, `Analyze`, or `GetExpectedIndentation` is called, not when the result is read. Text with a syntax error never
throws: the rule checks the tokens that the scanner delivered before it stopped. A colon that does not follow a key (the
scanner can read one so in text that is not valid YAML) opens no value, so the rule does not throw for it; yamllint
reports `cannot infer indentation: unexpected token` for such a colon, which YamlDotNet never gives, because it makes an
empty key for it.

#### Dependencies

- **RuleOptions** — `OptionReader` to read the options and reject unknown ones, and `RuleCreation` for the result.
- **SourceDocument** — the document, its text, its lines, and its token view, with the comments.
- **FixableRule** — the fixable rule contract, `RuleFix`, `TextEdit`, `FixPhase`, and `DataRelaxation`.
- **TokenStream** — the kinds, extents, and positions of the tokens and the limit of the tokens that may be checked.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.
- The fixing engine (`Fixing` subsystem) calls `Analyze` through the fixable contract.
- `GetExpectedIndentation` gives tests, and any tool that needs it, the expected indentation of every line.

#### Differences from yamllint

The findings follow yamllint 1.38, which was compared with this rule on the YAML files of the repository, on thousands
of generated variants of them, and on the texts of the unit tests, with several combinations of the options. The known
differences are these.

- A blank line inside a scalar with a carriage return before its line feed is not a continuation line. yamllint treats
  it as a line that has no indentation and reports it when `check-multi-line-strings` is true.
- A `spaces` of 0 or below is a configuration error. yamllint accepts it and then reports the lines.
- yamllint reports `cannot infer indentation: unexpected token` for a colon without a key, such as the first colon of
  `: value`. YamlDotNet reads an empty key there and accepts the text, so there is nothing to report.
- Text near a syntax error: the YAML scanner of YamlDotNet is stricter than that of yamllint in a few places (for
  example a flow collection whose lines are not indented, which yamllint's scanner accepts), so a text that yamllint
  reads to its end can have a syntax problem here, and the lines after it are not checked. The last two tokens before a
  failure are not checked.

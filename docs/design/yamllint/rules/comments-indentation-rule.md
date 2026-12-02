### CommentsIndentationRule

![Rules Structure](RulesView.svg)

#### Purpose

`CommentsIndentationRule` implements the yamllint rule `comments-indentation`: a comment on a line of its own must be
indented like the content before it or like the content after it. A comment that is not aligned with the content that it
describes is misleading, and one style for the whole project keeps files uniform.

#### Data Model

`CommentsIndentationRule` is an internal sealed class that implements `IFixableRule` (which extends `ILintRule`). It has
no state and no options, so the instance is immutable. It exposes a static `RuleDescriptor` with the identifier
`comments-indentation` that the catalog lists. The rule reads the comment view of the document
(`SourceDocument.Tokens.Comments`), the tokens before and after each comment, and the lines of the document.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows no option, so that every option
is reported as unknown, all together, and returns a new instance when there is no problem.

**Check(document)**: Validates the argument when it is called and returns the findings lazily, in comment order. For
each comment that the token view lists (the comments that follow the tokens that may be checked, see
`TokenStream.CheckedCount`):

- A comment that follows content on its line is skipped, and so is the first comment after a block scalar (a comment
  with no previous comment after the same token, whose token before is a literal or folded scalar).
- The indentation after the comment is the column of the token after it (0 when that token is the end of the stream).
- The indentation before the comment is the number of leading spaces of the line on which the token before it starts
  (0 when that token is the start of the stream). When it is not larger than the indentation after the comment, it is
  set to that indentation.
- When the previous comment after the same token is on a line of its own, the indentation before the comment is the
  column of that comment.
- The comment is accepted when its column equals one of the two indentations. Otherwise the finding is
  `comment not indented like content` at the number sign of the comment.

The token after a comment is the token that the scanner settled after it, which can be a synthetic end of a block that
sits at the next content (or at the end of the text). For a text without a final line break that is the end of the last
line, so the column at which the text ends is the indentation after a comment on the last line, as in yamllint. The
findings follow the output of yamllint 1.38.

**Analyze(document, context)**: Yields one fix for each finding that `Check` reports, which returns the findings of
`Analyze`. The edit replaces the indentation of the comment by the nearer of the two indentations that the rule accepts,
that of the content before the comment and that of the content after it, and by the indentation of the next content when
both are equally near. A run of consecutive comments follows the first of them, and the second comment after a block
scalar is checked. The analysis keeps the indentation that each comment has after the fixes: the comments that follow a
comment that moves are planned against its new indentation, so that a run is fixed in one pass however long it is. A
comment that follows a moved comment without being reported itself gets its edit as part of the fix of the comment that
moved, and a reported comment that already stands where its predecessor goes gets an edit that changes nothing. A
comment at the end of a text that does not end with a line break is compared with the end of the text, which would move
with the comment; its fix adds the line break and indents the comment as it would be indented with it. The fixes are in
the layout phase, need no data relaxation, and the descriptor states the fixability full. A `null` document or context
throws `ArgumentNullException` when the method is called.

#### Error Handling

An invalid option is data returned by `Create`. A `null` document throws `ArgumentNullException` when `Check` is
called, not when its result is read. Text with a syntax error never throws: the rule checks the comments that follow the
tokens that the scanner settled before it stopped.

#### Dependencies

- **RuleOptions** — `OptionReader` to reject every option, and `RuleCreation` for the result.
- **SourceDocument** — the document, its lines, and its token view, which lists the comments.
- **TokenStream** — the comments, the tokens around them, and the limit of the tokens that may be checked.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.
- **FixableRule** — the fixable rule contract and the edits.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.

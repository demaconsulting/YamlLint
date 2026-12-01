### CommentsRule

![Rules Structure](RulesView.svg)

#### Purpose

`CommentsRule` implements the yamllint rule `comments`: it requires a space after the number signs of a comment and a
number of spaces between content and a comment that follows it on its line. A comment that runs into its number sign,
or into the content before it, is hard to read, and one style for the whole project keeps files uniform.

#### Data Model

`CommentsRule` is an internal sealed class that implements `IFixableRule` (which extends `ILintRule`). Its state is the
option `require-starting-space` (default true), the option `ignore-shebangs` (default true), and the option
`min-spaces-from-content` (default 2, a whole number of at least -1, where -1 switches that check off), so the instance
is immutable. It exposes a static `RuleDescriptor` with the identifier `comments` that the catalog lists. The rule reads
the comment view of the document (`SourceDocument.Tokens.Comments`) and the tokens before the comments; it does not read
lines.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows the three options, reads the
first two as booleans and the third as a whole number from -1, and returns a new instance when there is no problem. A
value of the wrong kind (a whole number or text for a boolean, a boolean, text, a quoted number, or a list for the
number), a whole number below -1, and any other option name are reported together as problems.

**Check(document)**: Validates the argument when it is called and returns the findings lazily, in comment order. For
each comment that the token view lists (the comments that follow the tokens that may be checked, see
`TokenStream.CheckedCount`; a comment in a block scalar header and a number sign inside a scalar are not in the list):

- When `min-spaces-from-content` is not -1 and the comment follows content on its line, the number of characters
  between the end of the token before the comment and the number sign is compared with the minimum. When it is smaller,
  the finding is `too few spaces before comment: expected N` at the number sign, with the minimum for N. A comment on a
  line of its own is never reported.
- When `require-starting-space` is on, the number signs at the start of the comment text are counted. When something
  follows them and it is not a space, the finding is `missing starting space in comment` at the first character after
  the number signs. A comment at line 1, column 1 that starts with `#!` is exempt when `ignore-shebangs` is on.

For one comment the spaces before it are reported first, because the number sign comes before the character after the
number signs. The findings follow the output of yamllint 1.38. The comment view is built from the document text, so a
comment on the last line of a text without a final line break is checked like any other; yamllint does not check an
inline comment there (see Known differences in the design of the Rules subsystem).

**Analyze(document, context)**: Yields one fix for each finding that `Check` reports, which returns the findings of
`Analyze`. For a comment that lacks the space after its number signs, the edit inserts one space after the number signs
(none when the option `require-starting-space` is off). For an inline comment that is too close to the content before
it, the edit inserts the missing spaces in front of the comment, so that the distance becomes `min-spaces-from-content`;
a comment on a line of its own has no distance fix. A comment with both problems has two fixes whose edits do not
conflict. The shebang exemption of the check applies, so an exempt shebang has no fix. The fixes are in the layout
phase, need no data relaxation, and the descriptor states the fixability full. A `null` document or context throws
`ArgumentNullException` when the method is called.

#### Error Handling

An invalid option is data returned by `Create`. A `null` document throws `ArgumentNullException` when `Check` is
called, not when its result is read. Text with a syntax error never throws: the rule checks the comments that follow the
tokens that the scanner settled before it stopped.

#### Dependencies

- **RuleOptions** — `OptionReader` to read the options and reject unknown ones, and `RuleCreation` for the result.
- **SourceDocument** — the document and its token view, which lists the comments.
- **TokenStream** — the comments, the tokens before them, and the limit of the tokens that may be checked.
- **TokenSpacing** — the value `-1` that switches a spacing check off.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.
- **FixableRule** — the fixable rule contract and the edits.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.

### TokenSpacing

![Rules Structure](RulesView.svg)

#### Purpose

`TokenSpacing` measures the characters between two neighboring tokens on one line and reports too few or too
many, with the message and the position that yamllint uses. The rules for colons, commas, and hyphens
all ask this question about different pairs of tokens. Answering it in one place
makes them report the same position for the same violation and keeps each rule short.

#### Data Model

`TokenSpacing` is an internal static class with no state. It has one constant, `Off` (-1), the limit value that
switches a check off, and three methods. It uses `SourceToken` and `TokenStream` (the token view) and returns the
`RuleFinding` of the rule contract.

#### Key Methods

**Between(first, second, minimum, maximum, tooFew, tooMany)**: Returns the finding for the gap between two tokens,
or `null`.

1. When the first token does not end on the line where the second starts, there is nothing to measure and the result
   is `null`: a line break is not a space.
2. The gap is the difference of the offsets of the second start and the first end, so it counts every character that
   separates the tokens (the tokens are neighbors, so these are spaces; a tab counts as one).
3. When `maximum` is not `Off` and the gap is greater, the finding has the message `tooMany` at the line of the tokens
   and the column of the character before the second token, that is, the last space.
4. Otherwise, when `minimum` is not `Off` and the gap is smaller, the finding has the message `tooFew` at the column
   of the second token.
5. Otherwise the result is `null`.

The maximum is checked first, so one gap gives at most one finding. Columns are those of the token positions, so they
count Unicode code points. The messages are given by the caller because each rule has its own words.

**Previous(stream, index)** and **Next(stream, index)**: Return the token at `index - 1` or `index + 1`, or `null`
before the first token or after the last token that was read. They exist so that every rule reads its neighbors the
same way.

#### Error Handling

A `null` token, message, or stream throws `ArgumentNullException` naming the parameter. An index outside the tokens
throws `ArgumentOutOfRangeException`. No other input is invalid; the limits are not validated here because the rules
validate their options when they are created.

#### Dependencies

- **TokenStream** — `SourceToken`, the positions and extents of the tokens, and the token list of a stream.
- **RuleCatalog** — the `RuleFinding` type of the rule contract.

#### Callers

- **ColonsRule**, **CommasRule**, and **HyphensRule** — measure the gap between an indicator and its neighbor.
- **FlowCollectionRule** (and through it **BracesRule** and **BracketsRule**) — measures the gap between the opening
  token of a collection and the first token inside it, and between the last token inside it and the closing token,
  for the rules for braces and brackets.

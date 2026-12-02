### PlainScalarScanner

![Rules Structure](RulesView.svg)

#### Purpose

`PlainScalarScanner` finds the plain scalars of a document, with the context that the rules for truthy, octal, and float
values share: whether a tag stands before the scalar (with or without an anchor, in either order), whether the scalar is
a mapping key, and whether the document is declared as YAML 1.2. Only plain scalars are returned, because a quoted or
block scalar is text, whatever its characters say. The unit also defines the types that the value rules use to expose a
fix: `ValueEdit` (the half-open span of the text to replace and the replacement) and `ValueFinding` (a `RuleFinding`
with an optional `ValueEdit`).

#### Data Model

- `PlainScalar` (internal readonly record struct): the `SourceToken` of the scalar with its exact extent, the `Text`
  as written, `FollowsTag`, `IsKey`, and `IsYaml12`.
- `ValueEdit` (internal readonly record struct): `StartIndex`, `EndIndex`, and `Replacement`. The indices are 0-based
  UTF-16 offsets into `SourceDocument.Text`, and the span is half open; an edit with equal indices inserts the
  replacement.
- `ValueFinding` (internal readonly record struct): the `RuleFinding` exactly as the rule reports it, and the optional
  `ValueEdit`.
- `PlainScalarScanner` (internal static class): no state.

#### Key Methods

**Scan(document)**: Validates the argument and walks the tokens that may be checked (`TokenStream.CheckedCount`) in
order, keeping one flag.

- A directive token whose text starts with `%YAML` sets the flag to whether the version is exactly `1.2`; other
  directives leave it unchanged.
- A document end token (`...`) clears the flag. A document start token does not, as in yamllint: the declaration holds
  for the rest of the stream until the end marker.
- A scalar token with the plain style is returned with its text (the text between its start and end offsets),
  `FollowsTag` when the node properties before it include a tag (the tokens before it are scanned back over tags and
  anchors, in any order; an anchor alone or an alias does not count), `IsKey` when the token before it is the key
  indicator, and the flag as `IsYaml12`.
- When the text of such a scalar ends with a colon after at least one other character and the next token is the
  closing brace or bracket of a flow collection, the colon is taken off the text and the extent: the YAML scanner reads
  the colon of `{key:}` and `[key:]` as part of the key, where yamllint reads the value indicator.

The result is a read-only list. A plain scalar of several lines has a line break in its text, so it never equals a word
or a number.

#### Error Handling

A `null` document throws `ArgumentNullException`. Text with a syntax error never throws: the scanner returns the
scalars among the tokens that the YAML scanner settled before it stopped, and none when it failed before settling any.

#### Dependencies

- **SourceDocument** — the text and the token view.
- **TokenStream** — the kinds, styles, and extents of the tokens and the limit of the tokens that may be checked.

#### Callers

- **TruthyRule**, **OctalValuesRule**, and **FloatValuesRule** — read the plain scalars, and produce `ValueFinding`.
- **EmptyValuesRule** — produces `ValueFinding` and `ValueEdit` but reads the tokens directly.

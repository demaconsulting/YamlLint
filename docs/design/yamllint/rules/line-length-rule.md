### LineLengthRule

![Rules Structure](RulesView.svg)

#### Purpose

`LineLengthRule` implements the yamllint rule `line-length`: a line must not be longer than a limit. It keeps files
readable and reviewable, and it lets lines that cannot be broken, such as long URLs, exceed the limit.

#### Data Model

`LineLengthRule` is an internal sealed immutable class that implements `IFixableRule` (which extends `ILintRule`). It
holds the limit `max`, whether non-breakable words are allowed, and whether non-breakable inline mappings are allowed.
It exposes a static `RuleDescriptor` with the identifier `line-length`. The options are `max` (a whole number of at
least 0, default 80), `allow-non-breakable-words` (default true), and `allow-non-breakable-inline-mappings` (default
false). Allowing inline mappings implies allowing words, so the descriptor combines the two values when it creates the
rule. `InlineMappingScanner` (an internal static class of the same unit) recognizes a block mapping entry on one line.

#### Key Methods

**Descriptor.Create(options)**: Reads the three options through an `OptionReader` that knows exactly their names, so
that an unknown option, a negative or non-numeric `max`, and a non-boolean flag are all reported together.

**Check(document)**: Returns one finding for each line whose length in code points (without the terminator) exceeds
`max` and that is not accepted, in line order, at column `max + 1`, with the message
`line too long (N > M characters)`. The null check is done when the method is called.

Acceptance of a long line, which follows yamllint: when non-breakable words are not allowed, no line is accepted.
Otherwise (1) skip the leading spaces (not tabs); a line of only spaces is not accepted; (2) when the first character
is `#`, skip all the consecutive `#` characters and one more character; when it is `-`, skip it and one more
character (so a marker followed by several spaces leaves a space in the rest of the line); (3) when the rest of the
line, from that index, contains no space (or nothing is left), the line is accepted as one word; (4) when inline
mappings are allowed and the line is a block mapping entry whose scalar value contains no space, the line is
accepted; (5) otherwise the line is reported.

**InlineMappingScanner.HasNonBreakableValue(text)**: yamllint decides (4) by scanning the line with its YAML
tokenizer. This library scans the one line by hand so that the rule does not depend on a parser: skip the indentation
and any sequence markers (a hyphen followed by a space); read a key that is a plain scalar (up to a colon followed by
a space or the end of the line, and not through a comment), a single-quoted scalar, or a double-quoted scalar; require
the colon; skip spaces; then look at the value. A value that starts a plain scalar or a quoted scalar that is closed
on the line qualifies when the rest of the line from its start contains no space. A block scalar header (`|` or `>`
with at most a chomping and an indentation indicator and nothing after them) qualifies, because yamllint reads the
header as the scalar. A flow collection qualifies when its first entry whose value is a scalar (a value indicator
followed by a plain or quoted scalar, at any depth) has no space in the rest of the line from that scalar; a flow
collection without such an entry does not. An anchor, an alias, a tag, a comment, a sequence marker, or an explicit key
indicator does not qualify; a double-quoted scalar also does not qualify when it holds an escape sequence that YAML
does not define, such as `\q`, or a hexadecimal escape that is cut short, because the line is then not valid YAML and
must still be checked. The forms that are recognized are covered by tests; the known difference is that unusual
constructs that the tokenizer of yamllint accepts, such as a key that is a flow collection, are not recognized and the
line is reported.

**Analyze(document, context)**: Yields one fix for each finding that `Check` reports, in line order, which returns the
findings of `Analyze`; the edits of a fix belong to the one line (or the paragraph of a folded scalar that holds it).
The unit creates one `LineWrapPlanner` for the document (see *LineWrapper*), with the limit `max`, the test of
acceptance of the rule, and the `FixContext`, and asks it for the `LinePlan` of each long line that the rule does not
accept. The plan becomes the `RuleFix`: its edits, its `Safety` (unsafe for the fold of a quoted value), its
`Reason`, and its `Fallback` (with unsafe fixes, the fold carries the in-place wrap of the line as its fallback, which
the engine applies when it refuses the fold). A line that the planner cannot shorten while every value keeps how it is
written, such as the content of a
literal block scalar, a key, or a line with a comment behind its content, is reported without edits and with the reason;
an alias, an anchor, or a tag is reported without edits and without a reason. The fixes are in the wrapping phase, the
last of a pass, so that lines that the other fixes
make short enough are not wrapped; they need no data relaxation, and the descriptor states the fixability partial. A
`null` document or context throws `ArgumentNullException` when the method is called.

#### Error Handling

Invalid options are reported as data by `Create`. A `null` document throws `ArgumentNullException`. There is no
other failure mode: a line that the scanner does not understand is reported as too long, never an error.

#### Dependencies

- **RuleOptions** — `OptionReader` for the options, and `RuleCreation` for the creation result.
- **SourceDocument** — the lines with their lengths in code points.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.
- **FixableRule** — the fixable rule contract and the edits.
- **LineWrapper** — the planner that shortens a long line.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.

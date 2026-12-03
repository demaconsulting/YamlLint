### QuotedStringsRule

![Rules Structure](RulesView.svg)

#### Purpose

`QuotedStringsRule` implements the yamllint rule `quoted-strings`: it requires, forbids, or limits the quotes around
string values and, with an option, keys. A project that quotes its strings keeps its files uniform, and a project that
quotes only where quotes matter keeps them free of noise.

#### Data Model

`QuotedStringsRule` is an internal sealed class that implements `IFixableRule`. Its state is the options `quote-type`
(default `any`), `required` (default `true`; internally `Always`, `Never`, or `OnlyWhenNeeded`), `extra-required` and
`extra-allowed` (`PatternSet`, default empty), `allow-quoted-quotes` (default `false`), and `check-keys` (default
`false`), so the instance is immutable. It exposes a static `RuleDescriptor` with the identifier `quoted-strings`.

`QuotingDecision` (internal sealed record) is the data that a fixer needs for each string that the rule reports:
`TokenIndex`, `IsKey`, the decoded `Value`, the `Style` it is written in, `InFlow`, the `Issue` (`QuotingIssue`:
`NotQuoted`, `WrongQuoteType`, or `RedundantlyQuoted`), the `AllowedStyle` (the only quoted style that the options
allow, or `null` when any quoted style is allowed and for redundant quotes), and the `Message`.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows the six options: `quote-type` as
a choice, `required` as a boolean or the word `only-when-needed`, the two pattern lists with `ReadPatterns`, and the two
booleans. It adds a problem for `extra-required` when `required` is `true` and for `extra-allowed` unless `required` is
`only-when-needed`, as yamllint refuses patterns that the mode could never use. Every problem, and every unknown option
name, is reported together.

**FindIssues(stream)**: Walks the tokens that may be checked, counting the depth of flow collections. For each scalar
that follows a block entry, a flow entry, an opening bracket, a tag, a value indicator, or a key token:

1. It skips a key unless `check-keys` is on (a key that has a tag follows the tag token and is checked as a value, as in
   yamllint), a scalar after a `!!` tag, and a literal or folded scalar.
2. It skips a plain scalar that does not resolve to a string (`ScalarQuoting.ResolvesToString`), so numbers, booleans,
   null, and timestamps are not checked.
3. With `required: true`, a plain scalar is `NotQuoted`, and a quoted one is `WrongQuoteType` when its quotes do not
   match.
4. With `required: false`, a quoted scalar with quotes that do not match is `WrongQuoteType`, and a plain scalar that a
   pattern of `extra-required` matches is `NotQuoted` with the message `string value is not quoted`.
5. With `only-when-needed`, a quoted, non-empty scalar that resolves to a string and does not need its quotes
   (`ScalarQuoting.RequiresQuotes`) is `RedundantlyQuoted`, unless a pattern of `extra-required` or `extra-allowed`
   matches it or loaders read its plain spelling in a flow collection differently (`ScalarQuoting.IsAmbiguousInFlow`);
   otherwise a quoted scalar with quotes that do not match is `WrongQuoteType`, and a plain scalar that
   matches `extra-required` is `NotQuoted`.

The quotes match when `quote-type` is `any`, or `single` or `double` and the style is that one, or `consistent` and the
style is the style of the first quoted scalar that was checked (the first check records it). With `allow-quoted-quotes`
a single-quoted string that holds a double quote, or a double-quoted string that holds a single quote, matches as well.
The messages are `string value is not quoted with QUOTE-TYPE quotes`, `string value is not quoted`, and
`string value is redundantly quoted with QUOTE-TYPE quotes`, with `key` in place of `value` for a key. The result is in
document order.

**Check(document)**: Validates the argument when it is called and returns the messages of `FindIssues`, at the first
character of each scalar.

**Analyze(document, context)**: The fix. `QuotedStringsRule` implements `IFixableRule` in the content phase with safe
fixes and without a relaxation, and its descriptor states `RuleFixability.Partial`; `Check` returns the findings of
this analysis. Each
issue of `FindIssues` gets one fix that replaces the scalar token with the new spelling of its decoded value: for a
string that is not quoted or is quoted wrongly, the allowed style (`QuotedScalarWriter.WriteSingle` or `WriteDouble`),
and when any style is allowed, single quotes, or double quotes with escapes for a value that single quotes cannot hold;
for a redundantly quoted string, the value as a plain scalar. There is no fix when the allowed quotes cannot hold the
value, when a plain key would join the colon after it, when the plain scalar ends with a colon, or when the plain
spelling is not text under the core schema of YAML 1.2 (`'1e3'`, which YAML 1.1 reads as text: unquoted it would be a
number for another loader), checked with `ScalarResolver.CanonicalYaml12`. A quoted scalar in a
flow collection whose text loaders read differently without quotes (`ScalarQuoting.IsAmbiguousInFlow`: it has a
question mark, starts or ends with a colon, or, for a key, has a colon) is never `RedundantlyQuoted`, as the quotes
cannot be removed without changing the data; this is a deliberate difference from yamllint, which reports it. A `null`
document or context throws `ArgumentNullException` when the method is called.

#### Error Handling

An invalid option is data returned by `Create`. A `null` document throws `ArgumentNullException` when `Check` is called,
not when its result is read, and a `null` token view throws it from `FindIssues`. Text with a syntax error never throws:
the rule checks the tokens that the scanner delivered before it stopped. A pattern that runs over its time limit does
not match.

#### Dependencies

- **RuleOptions** — `OptionReader` and `PatternSet` to read the options and reject unknown ones, and `RuleCreation` for
  the result.
- **SourceDocument** — the document and its token view.
- **TokenStream** — the kinds, styles, values, and positions of the tokens.
- **ScalarQuoting** — the decision whether a string resolves to a string and needs quotes.
- **ScalarResolver** — the YAML 1.2 reading of a plain spelling, so that quotes are not removed where it differs.
- **LineWrapper** — `QuotedScalarWriter`, which writes a value as a single-quoted or double-quoted scalar.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.
- The fixing engine — calls `Analyze` for the fixes of the findings; `FindIssues` stays for the data of the strings.

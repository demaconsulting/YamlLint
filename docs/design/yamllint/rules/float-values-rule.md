### FloatValuesRule

![Rules Structure](RulesView.svg)

#### Purpose

`FloatValuesRule` implements the yamllint rule `float-values`: it limits the forms of floating-point numbers that a
document may use. YAML allows a decimal that starts with the point (`.5`), a number with an exponent (`10e-6`), a value
that is not a number (`.nan`), and the infinite values (`.inf`, `-.inf`); a project can forbid any of them.

#### Data Model

`FloatValuesRule` is an internal sealed partial class that implements `ILintRule`. Its state is the four flags
`require-numeral-before-decimal`, `forbid-scientific-notation`, `forbid-nan`, and `forbid-inf`, all default `false`, so
the instance is immutable. It exposes a static `RuleDescriptor` with the identifier `float-values` that the catalog
lists. The patterns are generated regular expressions over ASCII digits, anchored to the whole text of the scalar, with
a timeout. The rule reads the plain scalars through `PlainScalarScanner`.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows the four options, each read as a
boolean. A value of another kind and any other option name are reported together as problems.

**Check(document)**: Validates the argument when it is called and returns the findings of `FindValues` without the
edits.

**FindValues(document)**: Validates the argument and, for each plain scalar of `PlainScalarScanner` that no tag directly
precedes, in order, reports at the first character of the scalar:

1. `forbidden not a number value "<text>"` when `forbid-nan` is on and the text is `.nan`, `.NaN`, or `.NAN`;
2. `forbidden infinite value "<text>"` when `forbid-inf` is on and the text is `.inf`, `.Inf`, or `.INF` with an
   optional sign;
3. `forbidden scientific notation "<text>"` when `forbid-scientific-notation` is on and the text is a number with an
   exponent, `[-+]?(\.[0-9]+|[0-9]+(\.[0-9]*)?)[eE][-+]?[0-9]+`;
4. `forbidden decimal missing 0 prefix "<text>"` when `require-numeral-before-decimal` is on and the text is a decimal
   that starts with the point, `[-+]?\.[0-9]+([eE][-+]?[0-9]+)?`.

The findings 3 and 4 of one scalar share one `ValueEdit` that applies every enabled option, so applying it once removes
both. `Rewrite` writes a number with an exponent out as a plain decimal when `forbid-scientific-notation` is on:
the digits and the position of the point are shifted by the exponent, the integer part has no leading zeros (at least
one digit), the fraction no trailing zeros (at least one digit), and the sign is kept (`10e-6` becomes `0.00001`, `1e3`
becomes `1000.0`). Otherwise only a zero is put between the sign and the point (`.5e3` becomes `0.5e3`). An exponent
above 1000 or below -1000, or one that does not fit an integer, has no edit, and neither do the not-a-number and
infinite values, because no other spelling keeps the value. A YAML 1.1 loader reads some numbers with an exponent as
text (those without a point, or without a sign in the exponent), and a signed decimal that starts with the point as
text too.

**Analyze(document, context)**: The fix. `FloatValuesRule` implements `IFixableRule` in the content phase, its fixes are
unsafe, and its relaxation is `Yaml12Values`; its descriptor states `RuleFixability.Partial` and `FixSafety.Unsafe`.
Every finding of `FindValues` becomes one `RuleFix`
with one edit that replaces the scalar, except that the edit is made only when `ScalarResolver` gives the replacement
the same value as the scalar under YAML 1.1: a number that YAML 1.1 reads as text would become a number, so its
finding has no fix, and neither have the not-a-number and infinite values. A `null` document or context throws
`ArgumentNullException` when the method is called. The fix keeps the YAML 1.1 data only, so it is applied only with the
unsafe fixes.

#### Error Handling

An invalid option is data returned by `Create`. A `null` document throws `ArgumentNullException` when `Check` or
`Analyze` is called, not when the result is read. Text with a syntax error never throws: the rule checks the scalars
that the scanner settled.

#### Dependencies

- **RuleOptions** — `OptionReader` to read the options and reject unknown ones, and `RuleCreation` for the result.
- **SourceDocument** — the document.
- **PlainScalarScanner** — the plain scalars with the tag context, and the types `ValueFinding` and `ValueEdit`.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.
- A fix engine — calls `Analyze` for the fixes of the findings.

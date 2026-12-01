### OctalValuesRule

![Rules Structure](RulesView.svg)

#### Purpose

`OctalValuesRule` implements the yamllint rule `octal-values`: it forbids plain numbers that start with `0` or `0o` and
that YAML loaders may read as octal numbers. A code such as `010` (a city code) is the number 8 for a YAML 1.1 loader,
and `0o10` is 8 for a YAML 1.2 loader.

#### Data Model

`OctalValuesRule` is an internal sealed class that implements `ILintRule`. Its state is the two flags
`forbid-implicit-octal` and `forbid-explicit-octal`, both default `true`, so the instance is immutable. It exposes a
static `RuleDescriptor` with the identifier `octal-values` that the catalog lists. The rule reads the plain scalars
through `PlainScalarScanner`.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows the two options, each read as a
boolean. A value of another kind and any other option name are reported together as problems.

**Check(document)**: Validates the argument when it is called and returns the findings of `Analyze` without the edits.

**Analyze(document)**: Validates the argument and, for each plain scalar of `PlainScalarScanner` that no tag directly
precedes, in order:

- when `forbid-implicit-octal` is on and the text is a `0` followed by one or more of the digits 0 to 7 (only ASCII
  digits; a sign, an underscore, `8`, `9`, or other text does not match), reports
  `forbidden implicit octal value "<text>"`;
- when `forbid-explicit-octal` is on and the text is `0o` followed by one or more of the digits 0 to 7, reports
  `forbidden explicit octal value "<text>"`.

As in yamllint, a finding is on the line where the scalar starts, at the column just after its last character. The two
forms exclude each other. Each finding carries the `ValueEdit` that replaces exactly the scalar with the value that the
file has now: for `010` the decimal value of the octal digits (computed without a limit on the size), and for `0o10`,
which YAML 1.1 reads as text, the single-quoted scalar `'0o10'`. In a document that declares YAML 1.2, `010` becomes
the number without leading zeros (`10`, and `0` for only zeros) and `0o10` becomes the decimal value.

#### Error Handling

An invalid option is data returned by `Create`. A `null` document throws `ArgumentNullException` when `Check` or
`Analyze` is called, not when the result is read. Text with a syntax error never throws: the rule checks the scalars
that the scanner settled.

#### Dependencies

- **RuleOptions** — `OptionReader` to read the options and reject unknown ones, and `RuleCreation` for the result.
- **SourceDocument** — the document.
- **PlainScalarScanner** — the plain scalars with the tag and YAML version context, and the types `ValueFinding` and
  `ValueEdit`.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.
- A fix engine — calls `Analyze` on the concrete rule for the edits.

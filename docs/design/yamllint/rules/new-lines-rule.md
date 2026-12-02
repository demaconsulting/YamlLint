### NewLinesRule

![Rules Structure](RulesView.svg)

#### Purpose

`NewLinesRule` implements the yamllint rule `new-lines`: every line must end with the line terminator that the option
`type` names. It keeps a repository from mixing Unix and Windows line endings.

#### Data Model

`NewLinesRule` is an internal sealed immutable class that implements `IFixableRule` (which extends `ILintRule`). It
holds the expected terminator (`"\n"` or `"\r\n"`), which is chosen once when the rule is created. It exposes a static
`RuleDescriptor` with the identifier `new-lines`. The option is `type`: `unix` (the default, a line feed), `dos` (a
carriage return and a line feed), or `platform` (`Environment.NewLine` of the machine that runs the check, resolved when
the rule is created).

#### Key Methods

**Descriptor.Create(options)**: Reads the option `type` as a choice among `unix`, `dos`, and `platform`, compared
case-sensitively. An unknown value, a value that is not text, and any other option are all reported together as
problems; otherwise the rule is created with the terminator that the value selects.

**Check(document)**: Returns at most one finding. It finds the first line whose terminator is not empty and is not
the expected one, and reports `wrong new line character: expected \n` (or `\r\n`, written with backslashes, as
yamllint writes it) on that line, in the column just after its last character. Reporting once per document, at the
first mismatch, is a deliberate difference from yamllint, which only examines the first line: the first mismatch is
enough to find the problem, and it also finds a mismatch that starts later in the file. A last line without a
terminator is not a mismatch (the rule `new-line-at-end-of-file` covers it), and a document without any terminator
complies. The null check is done when the method is called.

**Analyze(document, context)**: Yields the fix of the one finding that `Check` reports, which returns the findings of
`Analyze`. The fix has one edit for every line terminator of the text that is not the expected one, each replacing
exactly that terminator by the expected one (for the type `platform` the terminator of the platform that the code runs
on), so that the one finding is repaired by one fix. A last line without a terminator does not get one, because the rule
`new-line-at-end-of-file` adds it, and a lone carriage return is not a terminator. The fix is in the layout phase, needs
no data relaxation, and the descriptor states the fixability full. A `null` document or context throws
`ArgumentNullException` when the method is called.

#### Error Handling

Invalid options are reported as data by `Create`. A `null` document throws `ArgumentNullException`. There is no other
failure mode.

#### Dependencies

- **RuleOptions** — `OptionReader.ReadChoice` for the option `type`, and `RuleCreation` for the creation result.
- **SourceDocument** — the lines and their terminators.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.
- **FixableRule** — the fixable rule contract and the edits.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.

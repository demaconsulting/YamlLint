### DocumentLinter

![Linting Structure](LintingView.svg)

#### Purpose

`DocumentLinter` checks one document with the rules that settings enable and turns the findings into problems. It
is the only consumer of the rule catalog, and it is where levels, per-rule ignore patterns, directives, the syntax
problem, and the ordering of problems come together.

#### Data Model

- `ConfiguredRule` (internal sealed record): the `ILintRule`, the `RuleLevel` of its settings, and the optional
  `IgnorePatternSet` of its settings.
- The pseudo-rule identifier `syntax` is a constant of the unit; it is not in the rule catalog.

The unit has no state.

#### Key Methods

**Configure(settings)**: Creates the rules of the enabled settings.

- *Returns*: one `ConfiguredRule` for each enabled rule that this version implements, in catalog order.
- *Preconditions*: `settings` is not `null`.
- *Postconditions*: a rule that is enabled but not implemented is skipped; if any option of any enabled rule is
  invalid, an `ArgumentException` is thrown whose message lists every problem, naming the rule and the option.

Algorithm: for each rule name in catalog order, read its settings; skip a rule that is not enabled; create the rule
through the catalog with the explicit options; collect the option problems of all rules; throw one exception
for all problems at the end.

**Lint(document, displayPath, ignorePath, rules)**: Checks a document.

- *Returns*: the problems ordered by line, column, rule identifier (ordinal), and message.
- *Preconditions*: `document`, `displayPath`, and `rules` are not `null`; `ignorePath` is the path relative to the
  root of the settings with `/` separators, or `null` when the file is outside the root.

Algorithm: (1) create the `DirectiveMap` of the document; when it says the file is disabled (a `disable-file`
directive on the first line), return no problems at all, a syntax problem included: this is the single exception to
the rule that a syntax problem is always reported, and it follows yamllint, which returns before it parses the file.
(2) Ask `SyntaxChecker` for a syntax error; if there is one, add the problem `syntax` at level error. The other
directives (`disable`, `enable`, `disable-line`) and the ignore patterns of the rules are not consulted for it. (3) For each configured rule: skip it when `ignorePath` is not `null`
and the rule's ignore set matches it; run it on the document, and for each finding that the directives do not
disable for the finding's line, add a problem with the rule's identifier and level. (4) Sort the problems by line,
then column, then rule identifier with ordinal comparison, then message. (5) When there is a syntax problem, remove
exactly one other problem that has the same line and column as it: the first one in the order of (4). yamllint
reports the syntax problem in place of the first rule finding at its position, so a position is not reported twice;
a second finding at the position stays. yamllint takes the first finding in the order in which it runs the rules,
which is the order of the configuration; this unit takes the first in the order of the problems, which is the order
of the rule identifiers, so they can differ when more than one rule reports at that position.

The line-based rules run whether or not the document parsed, because they look at lines and not at YAML structure.
The token-based rules run too, on the tokens that the scanner read before the syntax error; they check the text before
the error.

#### Error Handling

Invalid options throw `ArgumentException` from `Configure`, so a bad configuration is found before any file is
read. `Lint` throws `ArgumentNullException` for null arguments and nothing else: findings and syntax errors are
data. The unit is synchronous and not cancelable.

#### Dependencies

- **RuleCatalog**, **ILintRule**, **RuleFinding** (rules subsystem) — creation and running of the rules.
- **SyntaxChecker** — the syntax problem.
- **DirectiveMap** — the suppressions.
- **IgnorePatternSet** (file selection subsystem) — the per-rule ignore patterns.
- **YamlLintSettings**, **RuleSettings**, **RuleLevel** (configuration subsystem) — what to run and at which level.
- **SourceDocument** (rules subsystem) — the line and token views of the document.

#### Callers

- **YamlLinter** — configures the rules once per call and lints each document.

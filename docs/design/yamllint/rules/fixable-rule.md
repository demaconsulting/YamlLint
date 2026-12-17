### FixableRule

![Rules Structure](RulesView.svg)

#### Purpose

`FixableRule` is the contract that lets a rule repair the problems it reports. A rule opts in by implementing
`IFixableRule`; the fixing engine of the `Fixing` subsystem knows nothing about a rule except this contract and the
fixability in its descriptor. The contract keeps the report and the fix of a rule together, so that they cannot disagree
about what is wrong.

#### Data Model

- `IFixableRule` (internal interface, extends `ILintRule`): `Phase` (the `FixPhase` of its fixes), `Safety` (the
  `FixSafety`: whether its fixes are applied by default), `Relaxation` (the `DataRelaxation` that its fixes may cause),
  and `Analyze(document, context)`, which yields one `RuleFix` for every finding that `Check` reports, in document
  order. `Check` of a fixable rule returns the findings of `Analyze`.
- `RuleFix` (internal readonly record struct): the `RuleFinding` and the read-only list of `TextEdit`, which is a copy
  that the fix takes when it is created, so that a later change of the collection that was passed does not change the
  fix (missing edits throw `ArgumentNullException`); `IsFixable` is true when the list is not empty. `Safety` (safe by
  default) lets a safe rule mark one fix as unsafe, which the engine then applies only with the unsafe fixes; `Reason`
  (none by default) tells the user why a finding without edits cannot be fixed. `Fallback` (empty by default; a
  read-only copy like the edits, and `null` throws `ArgumentNullException`) holds the edits of a safe fix of the same
  finding that the engine applies when it refuses the fix, such as the in-place wrap behind the unsafe fold of
  `line-length`. `Unfixable(finding)`, `Unfixable(finding, reason)`, and `Of(finding, edits)` create fixes.
- `TextEdit` (internal readonly record struct): `Start` (a UTF-16 offset into `SourceDocument.Text`), `Length`, and
  `Replacement`; `End` is `Start + Length`; `Insert`, `Delete`, and `Replace` create edits; `ConflictsWith` tells
  whether two edits cannot be applied together. An edit always refers to the text that the rule checked.
- `FixContext` (internal sealed record): the line terminator `NewLine` that a fix writes when it adds a line, and the
  longest line `MaxLineLength` that the `line-length` rule allows (`Unlimited` when the rule is off), so that a fix that
  writes new lines does not write lines that the rule reports. `MaxEmptyLines` is the most blank lines in a row that
  the `empty-lines` rule allows (`Unlimited` when the rule is off), and `UnsafeFixes` tells whether the run applies
  unsafe fixes (false by default), so that a rule with a safe and an unsafe way to fix a finding can choose. `Default`
  has a line feed; `For(document)` takes the terminator of the first line that has one, `For(document, maxLineLength)`
  also the limit, and `For(document, maxLineLength, maxEmptyLines, unsafeFixes)` every value.
- `FixPhase` (internal enumeration): `Content`, `Layout`, `Wrapping`, in the order in which a pass applies them.
- `DataRelaxation` (internal flags enumeration): `None`, `KeyOrder` (the order of the keys of a mapping may change),
  and `Yaml12Values` (the data must stay identical under YAML 1.1, but the YAML 1.2 reading of a rewritten value may
  differ). No relaxation removes or collapses an entry, so a repeated key can never be fixed. Only a rule with unsafe
  fixes declares a relaxation: the engine gives a safe rule none, whatever it declares.
- `FixSafety` (public enumeration): `Safe` (the default) and `Unsafe`. A safe fix changes formatting only and keeps the
  data identical under YAML 1.1 and YAML 1.2; it is applied by default. An unsafe fix rewrites how a value is written
  or the order of the keys and is applied only when `FixOptions.UnsafeFixes` is set; the rules `truthy`,
  `octal-values`, `float-values`, and `key-ordering` are unsafe. A rule without a fix is safe, which has no meaning for
  it. A safe rule may still mark a single fix as unsafe: the fold of a quoted value with line breaks into a folded block
  by `line-length`.
- *Style contract*: a fix never changes how a scalar is written. A literal or folded block scalar stays one, and a plain
  or quoted scalar keeps its quotes. The line-based rules (`trailing-spaces`, `empty-lines`, `new-line-at-end-of-file`)
  delete or add only white space and line breaks, and only where a `ScalarTextFixer` shows that the values of all the
  scalars stay the same; what they cannot fix that way is given as an unfixable finding with a reason
  (`RuleFix.Unfixable(finding, reason)`), which the engine reports as a refused fix. A new fix never writes a scalar in
  another style to get around a refusal.
- `RuleFixability` (public enumeration): `None`, `Partial`, and `Full`, which the help card of a rule states as
  `Fixable: no`, `partial`, or `yes` (`unsafe` for a rule whose fixes are unsafe).
- The `Fixability` and the `Safety` of the `RuleDescriptor` (see *RuleCatalog*): none and safe by default; a rule that
  implements `IFixableRule` must state partial or full, and the safety that its `Safety` states.

#### Key Methods

**Analyze(document, context)**: Yields the fixes of a document.

- *Returns*: one `RuleFix` per finding, in line and column order; a finding that cannot be fixed has no edits.
- *Preconditions*: `document` and `context` are not `null`. The sequence may be lazily evaluated, so callers enumerate
  it once.
- *Postconditions*: the edits of one fix belong together, refer to the text that was checked, and do not conflict with
  each other; applying them removes the finding and keeps the loaded data under YAML 1.1 and YAML 1.2 (except for the
  relaxation of an unsafe rule), or the engine refuses the fix.

**TextEdit.ConflictsWith(other)**: Two insertions at one offset conflict, because their order would be arbitrary; an
insertion conflicts with a replacement only when it lies strictly inside it, so touching is fine; two replacements
conflict when their ranges intersect.

**FixContext.For(document, maxLineLength)**: The terminator of the first line that has one, because a document of mixed
endings is normalized by the `new-lines` rule, and a line feed when there is none (also for a lone carriage return,
which is not a line terminator).

How a rule becomes fixable: see the checklist in the design of the `Fixing` subsystem.

#### Error Handling

`Analyze` throws `ArgumentNullException` for null arguments, from the call and not from the enumeration. A finding that
cannot be fixed is data (a fix without edits), not an error. The data types perform no I/O and have no failure mode.

#### Dependencies

- **SourceDocument**, **RuleFinding**, **ILintRule** (rules subsystem) — the document that is analyzed and the finding
  that a fix removes.

#### Callers

- **Fixable rules** — implement the contract and build fixes.
- **DocumentLinter** (linting subsystem) — runs `Analyze` for the fixable rules and marks the problems that have a fix,
  as fixable or, for an unsafe rule while the unsafe fixes are off, as fixable only with the unsafe fixes.
- **DocumentFixer**, **TextEditor**, and **DataSnapshot** (fixing subsystem) — read the phase, the safety, the
  relaxation, the edits, and the conflicts.

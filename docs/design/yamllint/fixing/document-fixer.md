### DocumentFixer

![Fixing Structure](FixingView.svg)

#### Purpose

`DocumentFixer` is the fixing loop for one document: check, collect the fixes, apply them, verify that the data did not
change, and repeat until nothing more can be fixed. It is where the rules of the engine live: the order of the phases,
the waiting of overlapping fixes, the refusal of a fix that changes the data or, in the last phase, adds a problem, the
report of the problems that their rule explains, and the end of the loop.

#### Data Model

- `DocumentFixer` (internal static class): no state.
- `FixOutcome` (internal sealed record): the final text, the number of passes that changed the text, whether the loop
  stopped at the pass limit, the lists of applied and refused fixes, and the problems of the final text. It carries the
  lists without copying them; `YamlFixer` turns it into the public `FixedFile`.
- A private record of one pass: the text after the pass (null when no fix was applied), the applied fixes, and the
  refused fixes.
- A private record of how the loop lints a text (the display path, the ignore path, the rules, and the unsafe fixes
  option), and a private record of what the fixes of one phase must keep (the text before the pass, its data, the lint
  settings for the last phase, and the number of problems of each rule before the pass).
- The unit uses `PlannedFix` (the rule, the finding with its edits, and the problem that the fix removes) and
  `DocumentAnalysis` (the problems, the planned fixes, the problems that their rule explains, and whether the text has a
  syntax error) of the linting subsystem.

#### Key Methods

**Fix(displayPath, text, ignorePath, rules, options, cancellationToken)**: Fixes a document.

- *Returns*: the `FixOutcome`.
- *Preconditions*: `displayPath`, `text` (without a byte order mark), `rules`, and `options` are not `null`.
- *Postconditions*: the text loads to the same data as before under YAML 1.1 and YAML 1.2, unless the data relaxation of
  an applied fix of an unsafe rule says otherwise; the remaining problems are those of the returned text.

Algorithm: analyze the text with `DocumentLinter.Analyze`, passing `FixOptions.UnsafeFixes`, so that the fixes of an
unsafe rule are collected only when the unsafe fixes are enabled and its problems are otherwise reported as
`UnsafeFixable` without a fix. While the analysis shows no syntax error: check the
cancellation token; keep the fixes that have at least one edit that changes the text (`TextEditor.IsNoOp`); when none is
left, stop with no refused fixes. When `MaxPasses` passes were made, stop and report the limit. Otherwise run a pass.
When the pass applied nothing, or its text is one that the loop has produced before, stop. Otherwise count the pass,
take its text and its applied fixes, and analyze the new text. At the end, add a `RefusedFix` for each entry of
`DocumentAnalysis.Unfixed` of the last analysis, with the reason of the rule, so the positions are those of the final
text. The line-based rules `trailing-spaces`, `empty-lines`, and `new-line-at-end-of-file` use this to report the
whitespace, blank lines, and final line break that are part of the value of a scalar and are left, so that a scalar is
never rewritten in another style.

**RunPass(current, candidates, problems, lint, passNumber)**: One pass.

Algorithm: read the data of the text (`DataSnapshot.TryRead`) as the baseline, and count the problems of the text by
rule. For each phase that has candidates, in the order of `FixPhase`: the check of the phase is the data, and for
`FixPhase.Wrapping`, the last phase, also the problems (nothing runs after it to clean up). Take the candidates of that
phase in the order of the rules; offer each one to a new
`TextEditor` with `TryAdd`, which accepts all the edits of a fix or none; the accepted fixes are selected, the others
wait. `Resolve` decides which of the selected fixes keep the data. If at least one fix is accepted, apply the accepted
edits with `TextEditor.Apply`, build the applied fixes with the pass number, and return; the next pass checks the
document again, so a later phase decides on the new text. If none is accepted, the fixes that waited get their turn in
the same phase (the refused fixes are out of the way now); when nobody is left, the next phase is tried.

**Resolve(check, accepted, pending, refused, pass)**: The refusal by bisecting.

Algorithm: try all accepted and pending fixes together (`Failure`), which is what happens for almost every file. When
they pass the check, they are all accepted. When a single fix is pending and it fails the check, it is refused: a
`RefusedFix` with the rule, position, and message of its problem and the reason of the failure. A single fix that has a
fallback (`RuleFix.Fallback`, the edits of a safe fix of the same problem) is not refused at once: when the fallback
overlaps no edit of the other fixes of the pass (`pass`, the fixes selected for the pass; checked with a new
`TextEditor`), the fix is replaced by a fix with the fallback edits and no fallback, which is resolved in the same way,
so it is accepted when it passes the check and refused with its own reason otherwise. Otherwise split the pending fixes
in two halves and resolve the first and then the second, so the accepted fixes of the first half are part of the check
of the second. The number of checks is at most twice the number of fixes (plus one for each fallback), and one in the
usual case.

**Failure(check, fixes)**: The check of a set of fixes. When the fixes do not keep the data (`KeepsData`), the reason is
"the fix would change the data that the file loads to". In the last phase, the text that the fixes produce is linted
with the rules of the run (`DocumentLinter.Analyze`) and the problems are counted by rule: when a rule that has no fix
in the set reports more problems than before, the reason is "the fix would add a problem (RULE, ...)" with the rules in
ordinal order; when a rule with `n` fixes in the set does not report at least `n` problems fewer than before, the reason
is "the fix would not remove the problem". The counts, not the positions, are compared, so a fix of the last phase must
remove its own problem without adding another of the same rule. Otherwise the set passes.

**KeepsData(current, baseline, fixes)**: Groups the fixes by the `DataRelaxation` that applies to them: the declared
relaxation of their rule when the rule is unsafe, and none for a rule with safe fixes, whatever it declares. When there
is more than one group, the fixes of each group are applied alone and must keep the data except for the relaxation of
that group, so that the relaxation of one rule never covers the fix of another rule. Then all fixes are applied
together and must keep the data except for the union of the relaxations of the groups. The data is compared under YAML
1.1 and YAML 1.2 (see `DataSnapshot`), and no relaxation allows the removal of an entry. A result that does not parse
does not keep the data.

#### Error Handling

A fix that changes the data or the syntax, and a fix of the last phase that adds a problem or keeps its own, is refused
and reported, not thrown. A document that does not parse ends the
loop without a change. Null arguments throw `ArgumentNullException`, and a canceled token throws
`OperationCanceledException` before the first pass and between passes, never inside a pass. The unit performs no I/O.

#### Dependencies

- **TextEditor** — the collection and application of edits.
- **DataSnapshot** — the parse-equivalence check.
- **DocumentLinter**, **PlannedFix**, **DocumentAnalysis**, **ConfiguredRule** (linting subsystem) — the analysis.
- **IFixableRule**, **FixPhase**, **FixSafety**, **DataRelaxation**, **SourceDocument**, **TextEdit** (rules subsystem)
  — the contract of the fixes.

#### Callers

- **YamlFixer** — fixes the text of a call and of each file.

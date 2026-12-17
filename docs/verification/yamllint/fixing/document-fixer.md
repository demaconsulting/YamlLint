### DocumentFixer

#### Verification Approach

`DocumentFixer` is verified with unit tests in `DocumentFixerTests.cs`. Two kinds of rules are used. The real rules,
created from settings, prove the loop with the behavior of real fixes: several problems in one pass, the order of the
phases, the directives, and the ignore patterns. A fake rule (`FakeFixableRule`), driven by a delegate in the test,
makes the engine meet combinations that no real rule produces: fixes that overlap, fixes that change the data, rules
that undo each other, a rule that needs more passes than allowed, and the data relaxations. The unit performs no I/O, so
nothing else is replaced. Each test runs `DocumentFixer.Fix` and asserts on the `FixOutcome` (the text, the passes, the
applied and refused fixes, and the remaining problems).

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- A document without a problem, and the empty document, are returned unchanged with no pass.
- All non-overlapping fixes of a phase are applied in one pass; fixes of different phases are applied in the order of
  the phases; an overlapping fix waits and is applied in a later pass.
- A fix that changes the data or the syntax is refused and listed, the other fixes are applied, and the refused fix is
  named exactly; a data relaxation allows only the difference that it names, only to a rule with unsafe fixes, and never
  the removal of an entry; a rule with safe fixes gets no relaxation, whatever it declares.
- A refused fix with a fallback gets the fallback in its place, checked in the same way, unless the fallback overlaps
  another fix of the pass.
- The fixes of a rule with unsafe fixes are applied only when the unsafe fixes are enabled; otherwise the text is left
  and the problems are reported as fixable only with the unsafe fixes.
- The loop ends at the cycle, at the pass limit, and on a syntax error, and a canceled token stops it with an exception.
- The directives and the ignore patterns are honored, and the remaining problems equal a lint of the fixed text.

#### Test Scenarios

**Nothing to fix**: A clean document, the empty document, and a problem without a fix give an unchanged text with no
pass, and the problem is remaining. Tested by `DocumentFixer_Fix_NoProblem_ReturnsTextUnchangedWithoutPasses`,
`DocumentFixer_Fix_EmptyText_ReturnsEmptyText`, and `DocumentFixer_Fix_ProblemWithoutFix_IsRemainingAndUnfixable`.

**One pass**: Several fixable problems of one phase are fixed in one pass, and each applied fix carries its rule,
position, message, and pass. Tested by `DocumentFixer_Fix_SeveralFixableProblems_AreFixedInOnePass`,
`DocumentFixer_Fix_FixesOfOnePhase_AreAppliedInOnePass`, and
`DocumentFixer_Fix_AppliedFix_CarriesRulePositionMessageAndPass`.

**Fixes that change nothing**: A fix whose edits are all no-ops is dropped without a pass, and a fix with a no-op edit
and a real edit is applied. Tested by `DocumentFixer_Fix_FixWithOnlyNoOpEdits_IsDroppedWithoutPass` and
`DocumentFixer_Fix_FixWithNoOpAndRealEdit_IsApplied`.

**Phases and overlap**: Fixes of different phases are applied in the order of the phases, an overlapping fix waits for
the next pass, and a fix that waited behind a refused fix is applied in the same pass. Tested by
`DocumentFixer_Fix_FixesOfDifferentPhases_AreAppliedInPhaseOrder`, `DocumentFixer_Fix_OverlappingFix_WaitsForNextPass`,
and `DocumentFixer_Fix_FixWaitingBehindRefusedFix_IsAppliedInSamePass`.

**Refusal**: A fix that changes the data, under YAML 1.1 or under YAML 1.2, is refused and the text stays, several
refused fixes are all listed, a refused
fix among good fixes leaves the others applied, a refusal in an earlier phase does not stop a later phase, and a fix
that breaks the syntax is refused. Tested by `DocumentFixer_Fix_FixChangesData_IsRefusedAndTextUnchanged`,
`DocumentFixer_Fix_SeveralRefusedFixes_AreAllListed`, `DocumentFixer_Fix_RefusedFixAmongGoodFixes_OthersAreApplied`,
`DocumentFixer_Fix_RefusedFixInEarlierPhase_LaterPhaseIsStillFixed`,
`DocumentFixer_Fix_SafeRuleChangingTheYamlOneTwoReading_IsRefused`, and `DocumentFixer_Fix_FixBreaksSyntax_IsRefused`.

**Data relaxations**: Reordering keys needs the key order relaxation, rewriting a value while keeping its YAML 1.1 value
needs the YAML 1.2 values relaxation, and removing an entry of a repeated key is refused with every relaxation. Tested
by `DocumentFixer_Fix_KeyReordering_NeedsKeyOrderRelaxation`,
`DocumentFixer_Fix_ValueRewriteKeepingYamlOneOne_NeedsYaml12ValuesRelaxation`, and
`DocumentFixer_Fix_DuplicateKeyRemoval_IsRefusedWithEveryRelaxation`.

**Relaxations per rule**: A relaxation covers only the fixes of the rule that declared it. A pass that mixes a rule with
the key order relaxation and a rule without a relaxation applies the first and refuses the second when it reorders keys;
rules with other relaxations than the ones their fixes need are both refused; rules that declare what they need are
applied together. Tested by `DocumentFixer_Fix_MixedRelaxedAndStrictFixes_OnlyRelaxedFixMayChangeTheData`,
`DocumentFixer_Fix_FixesOfRulesWithOtherRelaxations_EachNeedTheirOwnRelaxation`, and
`DocumentFixer_Fix_FixesOfRulesWithTheirOwnRelaxations_AreAppliedTogether`.

**Safe rules get no relaxation**: A rule with safe fixes that declares a relaxation is checked as if it declared none,
so
a fix that changes the data is refused. Tested by `DocumentFixer_Fix_SafeRuleDeclaringARelaxation_GetsNone`.

**Unsafe fixes**: A rule with unsafe fixes leaves the text unchanged without the unsafe fixes, and its problem is
reported as fixable only with them. Tested by
`DocumentFixer_Fix_UnsafeRuleWithoutUnsafeFixes_LeavesTheTextAndReportsUnsafeFixable`.

**The last phase adds no problem**: A fix of the wrapping phase that would add a problem of another enabled rule is
refused with that rule named, a fix of the wrapping phase that would leave its own problem is refused, and a fix of the
layout phase that adds a problem that a later pass removes is still applied. Tested by
`DocumentFixer_Fix_WrappingFixThatAddsAProblem_IsRefusedWithTheRule`,
`DocumentFixer_Fix_WrappingFixThatLeavesItsProblem_IsRefused`, and
`DocumentFixer_Fix_LayoutFixThatAddsAProblem_IsStillApplied`.

**Problems that their rule explains**: A problem that its rule cannot fix and for which it gives a reason is listed
next to the refused fixes, with that reason, at its position in the fixed text. Tested by
`DocumentFixer_Fix_UnfixedReason_IsListedWithTheRefusedFixesAtTheFinalPosition` and
`FixStability_BlockScalarsWithSpacesAndBlankLines_AreLeftAndStay`.

**Fallback of a refused fix**: A refused fix with a fallback that keeps the data gets the fallback applied in its place
and nothing is refused; a fallback that changes the data too is refused with the reason of the data check and the text
stays; a fallback that overlaps another fix of the pass is not tried, and the other fix is applied. Tested by
`DocumentFixer_Fix_RefusedFixWithFallback_AppliesTheFallback`,
`DocumentFixer_Fix_FallbackThatIsRefusedToo_IsRefusedWithItsReason`, and
`DocumentFixer_Fix_FallbackOverlappingAnotherFix_IsNotTried`.

**End of the loop**: Rules that undo each other, and a rule that toggles the text, stop at the cycle; a rule that needs
four passes honors the limit; a document with a syntax error is never changed; a canceled token, also between passes,
throws. Tested by `DocumentFixer_Fix_RulesThatUndoEachOther_StopAtTheCycle`,
`DocumentFixer_Fix_RuleThatTogglesText_StopsAtTheCycle`, `DocumentFixer_Fix_RuleThatNeedsFourPasses_HonorsPassLimit`,
`DocumentFixer_Fix_SyntaxError_IsNeverChanged`, `DocumentFixer_Fix_CanceledToken_ThrowsOperationCanceledException`, and
`DocumentFixer_Fix_CanceledBetweenPasses_ThrowsOperationCanceledException`.

**Directives and ignore patterns**: A disable-line directive, a disable and enable range for one rule and for all rules,
a disabled finding of a fake rule, a disable-file directive, an ignore pattern, and an ignore pattern for one rule only
decide what is fixed. Tested by `DocumentFixer_Fix_DisableLineDirective_SkipsThatLine`,
`DocumentFixer_Fix_DisableBlockForRule_SkipsOnlyThatRule`, `DocumentFixer_Fix_DisableBlockForAllRules_SkipsEveryRule`,
`DocumentFixer_Fix_DisabledFindingOfFakeRule_GivesNoProblemAndNoFix`,
`DocumentFixer_Fix_DisableFileDirective_LeavesFileAlone`, `DocumentFixer_Fix_RuleIgnorePattern_SkipsMatchingPaths`, and
`DocumentFixer_Fix_OneRuleIgnored_OtherRulesStillFix`.

**Remaining problems and arguments**: The remaining problems equal a lint of the fixed text, and null arguments are
rejected. Tested by `DocumentFixer_Fix_Remaining_EqualsLintOfFixedText` and
`DocumentFixer_Fix_NullArguments_ThrowArgumentNullException`.

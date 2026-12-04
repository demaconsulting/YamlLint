### DocumentLinter

#### Verification Approach

`DocumentLinter` is verified with unit tests in `DocumentLinterTests.cs`. The tests build settings in code, create
the real rules through the real catalog, and lint small documents built with the `Yaml` test helper; the real syntax
checker and directive map are used. Nothing is mocked. The tests that need a particular ordering use rules whose
findings are known: a line of 81 characters that ends with a space makes `line-length` and `trailing-spaces` report
at the same column.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Configuration creates the enabled rules in catalog order with their level and ignore set, and lists every invalid
  option of every rule in one exception.
- A rule reports problems with the file, line, column, level, rule, and message, and a rule that is not enabled does
  not report.
- A syntax problem is reported at error level without any enabled rule, together with the line-based findings, and is
  not suppressed by a directive or a rule ignore, but is skipped by `disable-file`.
- `disable-line` with a rule suppresses only that rule on that line, also for the token-based rules.
- The first rule finding at the position of the syntax problem is dropped, and every other finding is kept; the
  token-based rules run on the text before a syntax error.
- A rule ignore skips matching paths only, does not apply to an unknown path or to another rule.
- Problems are ordered by line, column, and rule identifier.
- A problem is marked fixable when its rule has a fix that a plain fixing run applies, as fixable only with the unsafe
  fixes (and not as fixable) when only an unsafe fix of its rule has one, and never as both.
- `null` arguments are rejected.

#### Test Scenarios

**DocumentLinter_Configure_NoRulesEnabled_ReturnsNoRules**: Settings with every rule disabled configure nothing. This
scenario is tested by `DocumentLinter_Configure_NoRulesEnabled_ReturnsNoRules`.

**DocumentLinter_Configure_EnabledRules_ReturnsRulesInCatalogOrderWithLevelAndIgnore**: Two enabled rules come in
catalog order with their level and ignore set. This scenario is tested by
`DocumentLinter_Configure_EnabledRules_ReturnsRulesInCatalogOrderWithLevelAndIgnore`.

**DocumentLinter_Configure_InvalidOptions_ThrowsListingEveryProblem**: Invalid options of two rules are both named in
the message of one `ArgumentException`. This scenario is tested by
`DocumentLinter_Configure_InvalidOptions_ThrowsListingEveryProblem`.

**DocumentLinter_Configure_NullSettings_ThrowsArgumentNullException**: `null` settings are rejected. This scenario is
tested by `DocumentLinter_Configure_NullSettings_ThrowsArgumentNullException`.

**DocumentLinter_Lint_EnabledRule_ReportsProblemWithAllFields**: A trailing space under a rule at warning level gives
one problem with every field set. This scenario is tested by
`DocumentLinter_Lint_EnabledRule_ReportsProblemWithAllFields`.

**DocumentLinter_Lint_RuleNotEnabled_ReportsNothing**: A rule that is not enabled does not report. This scenario is
tested by `DocumentLinter_Lint_RuleNotEnabled_ReportsNothing`.

**DocumentLinter_Lint_SyntaxError_ReportedAlwaysAtErrorLevel**: Invalid YAML is reported as `syntax` at error level
and the position of the error with no rule enabled. This scenario is tested by
`DocumentLinter_Lint_SyntaxError_ReportedAlwaysAtErrorLevel`.

**DocumentLinter_Lint_SyntaxError_LineRulesStillRun**: A trailing space and a syntax error in one document are both
reported. This scenario is tested by `DocumentLinter_Lint_SyntaxError_LineRulesStillRun`.

**DocumentLinter_Lint_TextThatYamllintRejects_ReportsTheSyntaxProblem**: A tab after a flow sequence and a bare document
after a document end marker are reported as `syntax` at error level, at the position that yamllint reports, with no rule
enabled. This scenario is tested by `DocumentLinter_Lint_TextThatYamllintRejects_ReportsTheSyntaxProblem`.

**DocumentLinter_Lint_SyntaxError_TokenRulesStillRun**: A document without a start marker whose last line has an
unclosed quote reports the missing marker and the syntax error. This scenario is tested by
`DocumentLinter_Lint_SyntaxError_TokenRulesStillRun`.

**DocumentLinter_Lint_FindingsAtSyntaxPosition_FirstIsDropped**: Two rule findings at the position of the syntax
problem and one elsewhere leave the syntax problem, the finding elsewhere, and only the second finding at that
position. This scenario is tested by `DocumentLinter_Lint_FindingsAtSyntaxPosition_FirstIsDropped`.

**DocumentLinter_Lint_FindingsAwayFromSyntaxPosition_AreKept**: A finding at a position other than the syntax
problem, and a finding in a document without a syntax problem, are kept. This scenario is tested by
`DocumentLinter_Lint_FindingsAwayFromSyntaxPosition_AreKept`.

**DocumentLinter_Lint_DirectiveForTokenRule_SuppressesItsFinding**: A disable-line comment on its own line, a
disable comment, and a trailing disable-line comment each suppress the finding of `document-start` for their line.
This scenario is tested by `DocumentLinter_Lint_DirectiveForTokenRule_SuppressesItsFinding`.

**DocumentLinter_Lint_SyntaxError_NotSuppressedByDirectivesOrRuleIgnore**: After a disable-all directive, and with
a rule that ignores the file, only the syntax problem remains. This scenario is tested by
`DocumentLinter_Lint_SyntaxError_NotSuppressedByDirectivesOrRuleIgnore`.

**DocumentLinter_Lint_DisableFile_ReportsNothing**: A first line `# yamllint disable-file` suppresses even the syntax
problem. This scenario is tested by `DocumentLinter_Lint_DisableFile_ReportsNothing`.

**DocumentLinter_Lint_DisableLineWithRule_SuppressesOnlyThatRuleOnThatLine**: Of three lines with trailing spaces,
the one with a `disable-line` for the right rule is suppressed, and the one with a `disable-line` for another rule is
not. This scenario is tested by `DocumentLinter_Lint_DisableLineWithRule_SuppressesOnlyThatRuleOnThatLine`.

**DocumentLinter_Lint_RuleIgnore_SkipsRuleForMatchingPathsOnly**: A rule that ignores `generated/` is skipped for a
path below it and runs for another path and for an unknown path. This scenario is tested by
`DocumentLinter_Lint_RuleIgnore_SkipsRuleForMatchingPathsOnly`.

**DocumentLinter_Lint_RuleIgnore_DoesNotAffectOtherRules**: The ignore of one rule leaves another rule running. This
scenario is tested by `DocumentLinter_Lint_RuleIgnore_DoesNotAffectOtherRules`.

**DocumentLinter_Lint_SeveralProblems_AreOrderedByLineColumnAndRule**: Two rules that report at the same position
come in rule order, before a later line. This scenario is tested by
`DocumentLinter_Lint_SeveralProblems_AreOrderedByLineColumnAndRule`.

**DocumentLinter_Lint_NullArguments_ThrowArgumentNullException**: Each `null` argument is rejected. This scenario is
tested by `DocumentLinter_Lint_NullArguments_ThrowArgumentNullException`.

**DocumentLinter_Lint_EachImplementedRule_ReportsProblemWithAllFields**: For each implemented rule (`trailing-spaces`,
`line-length`, `empty-lines`, `new-line-at-end-of-file`, and `new-lines`) a violating text is linted with only that
rule enabled; one problem results, with the file, line, column, level, rule, and message of yamllint. This scenario is
tested by `DocumentLinter_Lint_EachImplementedRule_ReportsProblemWithAllFields`.

**DocumentLinter_Lint_RuleSamples_CoverEveryImplementedRule**: The rules of the samples are exactly the implemented
rules, so that a new rule fails the test until it has a sample. This scenario is tested by
`DocumentLinter_Lint_RuleSamples_CoverEveryImplementedRule`.

**DocumentLinter_Lint_AllImplementedRulesEnabled_EachReportsItsOwnProblem**: A text that breaks every implemented rule
is linted with all of them enabled; every rule reports. This scenario is tested by
`DocumentLinter_Lint_AllImplementedRulesEnabled_EachReportsItsOwnProblem`.

**DocumentLinter_Analyze_Problems_AreTheProblemsOfLint**: The problems of the analysis of a document are the problems
that `Lint` returns, and a clean document has none and no fix. This scenario is tested by
`DocumentLinter_Analyze_Problems_AreTheProblemsOfLint` and
`DocumentLinter_Analyze_CleanDocument_HasNoProblemsAndNoFixes`.

**DocumentLinter_Analyze_FixableProblem_IsMarkedAndHasFix**: A problem whose rule has a fix is marked fixable and has a
planned fix, a finding without a fix is not marked and has none, and the fixes are in the order of the rules. This
scenario is tested by `DocumentLinter_Analyze_FixableProblem_IsMarkedAndHasFix`,
`DocumentLinter_Analyze_FindingWithoutFix_IsNotFixableAndHasNoPlannedFix`, and
`DocumentLinter_Analyze_Fixes_AreInRuleOrder`.

**DocumentLinter_Lint_EachImplementedRule_ReportsProblemWithAllFields** also covers the unsafe fixable mark: the problem
of each implemented rule is fixable when its rule has a fix, and fixable only with the unsafe fixes for `truthy`,
`octal-values`, `float-values`, and `key-ordering`, and neither for `key-duplicates`. This scenario is tested by
`DocumentLinter_Lint_EachImplementedRule_ReportsProblemWithAllFields`.

**DocumentLinter_Analyze_UnsafeFixOfSafeRule_IsPlannedOnlyWithUnsafeFixes**: A safe rule that marks its fix as unsafe
has the fix planned only with the unsafe fixes, and its problem is otherwise fixable only with the unsafe fixes. This
scenario is tested by `DocumentLinter_Analyze_UnsafeFixOfSafeRule_IsPlannedOnlyWithUnsafeFixes`.

**DocumentLinter_Analyze_FindingWithReason_IsListedAsUnfixed**: A finding that its rule cannot fix and explains is
listed with the reason and its problem; a finding without a reason is not listed. This scenario is tested by
`DocumentLinter_Analyze_FindingWithReason_IsListedAsUnfixed`.

**DocumentLinter_Analyze_Context_CarriesTheLimitsAndUnsafeFixes**: The context that a fixable rule gets has the `max`
of the line-length rule, the `max` of the empty-lines rule, and the unsafe fixes option. This scenario is tested by
`DocumentLinter_Analyze_Context_CarriesTheLimitsAndUnsafeFixes`.

**DocumentLinter_Analyze_SyntaxError_HasNoFixesAndNoFixableProblems**: A document with a syntax error has no fix and no
fixable problem and says that it has the error; a valid document says that it has none. This scenario is tested by
`DocumentLinter_Analyze_SyntaxError_HasNoFixesAndNoFixableProblems` and
`DocumentLinter_Analyze_ValidDocument_HasNoSyntaxError`.

**DocumentLinter_Analyze_DisableFile_GivesEmptyAnalysis**: A disabled file, a finding that a directive disables, and a
rule that an ignore pattern skips give no problem and no fix. This scenario is tested by
`DocumentLinter_Analyze_DisableFile_GivesEmptyAnalysis`,
`DocumentLinter_Analyze_DirectiveDisabledFinding_GivesNoProblemAndNoFix`, and
`DocumentLinter_Analyze_RuleIgnorePattern_SkipsRuleAndItsFixes`.

**DocumentLinter_Analyze_NullArguments_ThrowArgumentNullException**: Null arguments are rejected. This scenario is
tested by `DocumentLinter_Analyze_NullArguments_ThrowArgumentNullException`.

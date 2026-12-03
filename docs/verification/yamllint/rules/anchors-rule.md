### AnchorsRule

#### Verification Approach

`AnchorsRule` is verified with unit tests in `AnchorsRuleTests.cs`, which also cover the anchor map. The rule depends on
`SourceDocument` (with its token view) and `OptionReader`, which are real in the tests, so no mocking is used. The tests
build documents with the `Yaml` helper where line endings and a missing final line feed matter, create the rule through
its descriptor, and assert on the findings. The expected findings are the output of yamllint 1.38 for the same texts,
which was compared with the tool on those texts and on thousands of generated documents with every combination of the
options. Directive comments are applied by the linting engine and are verified in its tests.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The fix renames a repeated anchor with its aliases to an unused name, removes an unused anchor with the blanks that
  belong to it, keeping every alias and the data under YAML 1.1 and YAML 1.2, and leaves undeclared aliases, unusual
  names, and anchors on a key without text as problems that are not fixable.
- An alias whose anchor is not declared before it in its document is reported at the asterisk with `found undeclared
  alias "NAME"`, by default; declared aliases and text without aliases are not reported.
- An anchor whose name an earlier anchor of its document has is reported at the ampersand with `found duplicated anchor
  "NAME"` when `forbid-duplicated-anchors` is on; the same name in another document is not a repeat.
- The last anchor of a name that no alias uses is reported at the ampersand with `found unused anchor "NAME"` when
  `forbid-unused-anchors` is on, at the end of each document, and not when the scanner failed before the document ended.
- The three checks are independent, and findings at one anchor are reported in the order of the messages.
- The anchor map lists the declarations with their scope, repeat flag, use count, and last-of-scope flag, and the
  aliases with the declaration that each refers to.
- Each option accepts a boolean only, an unknown option and an invalid one are reported together, and the defaults apply
  when no option is set.
- Line feed and carriage return line feed endings, a missing final line break, astral characters, and a syntax error
  give the expected findings, and `null` arguments are rejected.

#### Test Scenarios

**AnchorsRule_Check_UndeclaredAlias_ReportsAtTheAlias**: Validates that, by default, an alias of an anchor that is not
declared before it is reported at the asterisk. This scenario is tested by
`AnchorsRule_Check_UndeclaredAlias_ReportsAtTheAlias`.

**AnchorsRule_Check_SeveralUndeclaredAliases_ReportsEach**: Every undeclared alias is reported, also when the name
repeats. This scenario is tested by `AnchorsRule_Check_SeveralUndeclaredAliases_ReportsEach`.

**AnchorsRule_Check_DeclaredOrNoAlias_ReportsNothing**: An alias of a declared anchor is not reported. This scenario is
tested by `AnchorsRule_Check_DeclaredOrNoAlias_ReportsNothing`.

**AnchorsRule_Check_UndeclaredOptionFalse_ReportsNothing**: The option set to false switches the check for undeclared
aliases off. This scenario is tested by `AnchorsRule_Check_UndeclaredOptionFalse_ReportsNothing`.

**AnchorsRule_Check_DuplicatedAnchor_ReportsAtTheRepeatOnlyWhenForbidden**: An anchor that repeats a name of its
document is reported at the ampersand when the option is on, and not by default. This scenario is tested by
`AnchorsRule_Check_DuplicatedAnchor_ReportsAtTheRepeatOnlyWhenForbidden`.

**AnchorsRule_Check_AnchorThreeTimes_ReportsEachRepeat**: Every repeat of a name is reported, not only the second. This
scenario is tested by `AnchorsRule_Check_AnchorThreeTimes_ReportsEachRepeat`.

**AnchorsRule_Check_SameNameInNextDocument_IsNotDuplicated**: The same name in different documents is not a repeat. This
scenario is tested by `AnchorsRule_Check_SameNameInNextDocument_IsNotDuplicated`.

**AnchorsRule_Check_UnusedAnchor_ReportsAtTheAnchorOnlyWhenForbidden**: An anchor that no alias uses is reported at the
ampersand when the option is on, and not by default. This scenario is tested by
`AnchorsRule_Check_UnusedAnchor_ReportsAtTheAnchorOnlyWhenForbidden`.

**AnchorsRule_Check_UnusedAnchorInEachDocument_ReportsEach**: The anchors of every document are checked at the end of
that document. This scenario is tested by `AnchorsRule_Check_UnusedAnchorInEachDocument_ReportsEach`.

**AnchorsRule_Check_UsedAnchor_ReportsNothingWhenUnusedForbidden**: Anchors that are used, or whose name is used after a
repeat, are not reported as unused. This scenario is tested by
`AnchorsRule_Check_UsedAnchor_ReportsNothingWhenUnusedForbidden`.

**AnchorsRule_Check_UnusedAnchorBeforeScannerFailure_IsNotReported**: An anchor of a document that the scanner failed in
is not reported as unused. This scenario is tested by
`AnchorsRule_Check_UnusedAnchorBeforeScannerFailure_IsNotReported`.

**AnchorsRule_Check_RepeatedAndUnusedAnchor_ReportsBothAtTheSamePlace**: A repeated anchor that is also unused is
reported twice, in the order of the messages. This scenario is tested by
`AnchorsRule_Check_RepeatedAndUnusedAnchor_ReportsBothAtTheSamePlace`.

**AnchorsRule_Check_UndeclaredOffOthersOn_ReportsOnlyThoseOthers**: The three checks are independent of each other. This
scenario is tested by `AnchorsRule_Check_UndeclaredOffOthersOn_ReportsOnlyThoseOthers`.

**AnchorsRule_Check_CrlfAndLf_GiveSameFindings**: Carriage return line feed endings give the same findings as line feed
endings. This scenario is tested by `AnchorsRule_Check_CrlfAndLf_GiveSameFindings`.

**AnchorsRule_Check_NoFinalLineBreak_ReportsLikeWithOne**: A text without a final line break is checked like one with
it. This scenario is tested by `AnchorsRule_Check_NoFinalLineBreak_ReportsLikeWithOne`.

**AnchorsRule_Check_AstralCharacterBeforeAlias_ReportsCodePointColumn**: The column counts code points, so that an
astral character does not shift a finding. This scenario is tested by
`AnchorsRule_Check_AstralCharacterBeforeAlias_ReportsCodePointColumn`.

**AnchorsRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError**: An alias before a syntax error is checked, and
that a syntax error after the anchors does not stop the rule from reporting the unused ones when the scanner read the
whole text. This scenario is tested by `AnchorsRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError`.

**AnchorsRule_Check_FailureBeforeContent_ReportsNothing**: A failure before any token was settled leaves nothing to
check and does not throw. This scenario is tested by `AnchorsRule_Check_FailureBeforeContent_ReportsNothing`.

**AnchorMap_Read_AnchorsAndAliases_ReturnsDeclarationsAndReferences**: The declarations and aliases that a fixer needs
are read with their token indexes, the scope, the repeat flag, the number of uses, and the declaration that each alias
refers to. This scenario is tested by `AnchorMap_Read_AnchorsAndAliases_ReturnsDeclarationsAndReferences`.

**AnchorMap_Read_ScannerFailure_LastScopeIsNotComplete**: The anchors of a scope that the scanner did not finish are not
marked as last of the scope. This scenario is tested by `AnchorMap_Read_ScannerFailure_LastScopeIsNotComplete`.

**AnchorMap_Read_NullStream_ThrowsArgumentNullException**: The reader rejects a null token view. This scenario is tested
by `AnchorMap_Read_NullStream_ThrowsArgumentNullException`.

**AnchorsRule_Create_NoOptions_CreatesRuleWithId**: The rule has its identifier and is created from no options. This
scenario is tested by `AnchorsRule_Create_NoOptions_CreatesRuleWithId`.

**AnchorsRule_Check_NoOptions_UsesDefaults**: An alias is reported by default and an anchor is not, with no option set.
This scenario is tested by `AnchorsRule_Check_NoOptions_UsesDefaults`.

**AnchorsRule_Create_OptionOfWrongKind_ReportsOptionProblem**: A value of the wrong kind is reported with the option
name and no rule is created. This scenario is tested by `AnchorsRule_Create_OptionOfWrongKind_ReportsOptionProblem`.

**AnchorsRule_Create_UnknownAndInvalidOptions_AreReportedTogether**: An unknown option is reported together with an
invalid one. This scenario is tested by `AnchorsRule_Create_UnknownAndInvalidOptions_AreReportedTogether`.

**AnchorsRule_Check_NullDocument_ThrowsArgumentNullException**: A null document is rejected when the rule is called, not
when the findings are read. This scenario is tested by `AnchorsRule_Check_NullDocument_ThrowsArgumentNullException`.

**AnchorsRule_Fix_DuplicatedAnchors_AreRenamedWithTheirAliases**: A repeated anchor and the aliases that refer to it get
a new name that nothing in the text uses, scopes of documents are respected, and the data stays the same. This scenario
is tested by `AnchorsRule_Fix_DuplicatedAnchors_AreRenamedWithTheirAliases`.

**AnchorsRule_Fix_UnusedAnchors_AreRemoved**: An unused anchor is removed with the blanks that belong to it, and a line
with nothing else disappears. This scenario is tested by `AnchorsRule_Fix_UnusedAnchors_AreRemoved`.

**AnchorsRule_Fix_ProblemWithoutFix_StaysReported**: An undeclared alias, an anchor with an unusual name, and an unused
anchor on a key without text stay as problems that are not fixable. This scenario is tested by
`AnchorsRule_Fix_ProblemWithoutFix_StaysReported`.

**AnchorsRule_Fix_DuplicatedAndUnusedAnchors_EndsWithoutAnchorProblems**: A repeated anchor that no alias uses is
renamed and then removed in the passes that follow. This scenario is tested by
`AnchorsRule_Fix_DuplicatedAndUnusedAnchors_EndsWithoutAnchorProblems`.

**AnchorsRule_Analyze_DuplicatedAnchor_RenamesTheAnchorAndItsAliases**: The edits are the anchor first and then its
aliases in text order. This scenario is tested by `AnchorsRule_Analyze_DuplicatedAnchor_RenamesTheAnchorAndItsAliases`.

**AnchorsRule_Analyze_Contract_PartialFixabilityContentPhaseAndNoRelaxation**: The rule is partially fixable, in the
content phase, without a relaxation, and null arguments are rejected. This scenario is tested by
`AnchorsRule_Analyze_Contract_PartialFixabilityContentPhaseAndNoRelaxation`.

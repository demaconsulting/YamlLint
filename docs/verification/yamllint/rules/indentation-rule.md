### IndentationRule

#### Verification Approach

`IndentationRule` is verified with unit tests in `IndentationRuleTests.cs`. The rule depends on `SourceDocument` (with
its token view) and `OptionReader`, which are real in the tests, so no mocking is used. The tests build documents with
the `Yaml` helper where line endings and a missing final line feed matter, create the rule through its descriptor, and
assert on the findings, written as `line:column message`. The expected findings are the output of yamllint 1.38 for the
same texts, which was compared with the tool on those texts, on the YAML files of the repository, and on thousands of
generated variants of them with changed indentation, with the default options and with several other combinations of the
three options. Directive comments are applied by the linting engine and are verified in its tests. The expected
indentation that a fix needs is verified through `GetExpectedIndentation`. The fix is verified in two ways: the tests of
the rule analyze a text and apply the edits, and fix it end to end through the public entry point with only this rule
enabled (`FixSupport`), which also checks that the data that the text loads to is unchanged and that fixing the result
again changes nothing; the subsystem test of the fixable rules covers the rule through the catalog. The fix was also run
on a corpus of 4,572 YAML files (real-world files and the YAML test suites) with the default options, with 4 spaces, and
with the other values of `indent-sequences`, with and without `check-multi-line-strings`, together with
`comments-indentation`, comparing the data before and after with two YAML loaders; this tool run is a verification
activity of the repository, not a test of the suite.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The keys of block mappings, the entries of block sequences, the content after a hyphen, the lines of flow
  collections and their closing brackets, the keys and values of question mark keys, and the values that start with an
  anchor or a tag are compared with the indentation of their level, and a difference is reported as `wrong indentation:
  expected N but found M` at the first character of the line.
- The option `spaces` sets the number of spaces of every level, and `consistent` takes it from the first nested level of
  the document and requires it for the rest; the rule does not carry it from one document to the next.
- The option `indent-sequences` requires the sequences under mapping keys to be indented (`true`), forbids it (`false`),
  accepts both (`whatever`), or accepts both in one way throughout the document (`consistent`).
- An unindented sequence under a key before any level has shown the number of spaces is reported as `wrong indentation:
  expected at least N`.
- The continuation lines of plain, quoted, literal, and folded scalars are checked only with
  `check-multi-line-strings`, blank lines are never checked, and comments are never checked.
- Every document of a stream starts at column 0, and empty text, comments, and markers give no finding.
- With no option, the number of spaces is taken from the document, sequences have to be indented, and multi-line
  scalars are not checked.
- The options `spaces`, `indent-sequences`, and `check-multi-line-strings` accept their documented values only, and
  every invalid or unknown option is reported together, naming the option.
- Line feed and carriage return line feed endings, a missing final line break, astral characters, and several documents
  give the expected findings.
- A syntax error does not stop the rule from checking the text before it, and a `null` document is rejected.
- The expected indentation is available for every line, with its marks for continuation lines, and a line for which
  no indentation is right has a negative expected indentation.
- The fix moves a line to the expected indentation together with the lines nested under it, sets sequences under keys as
  `indent-sequences` says (2 spaces when the document shows no level), moves comments with the lines they are indented
  like, moves the lines of multi-line scalars and flow collections with their parent, keeps the relative indentation of
  the lines of a block scalar, gives no fix for a block scalar line that differs from the first line, fixes every
  document, keeps the line endings, and leaves clean, disabled, and broken text alone; the data is unchanged.
- The rule states the fixability partial, the layout phase, and no data relaxation, and rejects null arguments.

#### Test Scenarios

**IndentationRule_Check_BlockMappings_ReportsWrongIndentation**: The keys of block mappings are compared with the
indentation of their level, with the number of spaces taken from the document or set by the option. This scenario is
tested by `IndentationRule_Check_BlockMappings_ReportsWrongIndentation`.

**IndentationRule_Check_BlockSequences_ReportsWrongIndentation**: The entries of block sequences and the content after a
hyphen are compared with their level. This scenario is tested by
`IndentationRule_Check_BlockSequences_ReportsWrongIndentation`.

**IndentationRule_Check_IndentSequencesTrue_RequiresIndentedSequences**: With `indent-sequences: true`, a sequence that
is the value of a key has to be indented. This scenario is tested by
`IndentationRule_Check_IndentSequencesTrue_RequiresIndentedSequences`.

**IndentationRule_Check_IndentSequencesFalse_RequiresUnindentedSequences**: With `indent-sequences: false`, such a
sequence must not be indented. This scenario is tested by
`IndentationRule_Check_IndentSequencesFalse_RequiresUnindentedSequences`.

**IndentationRule_Check_IndentSequencesWhatever_AcceptsBoth**: With `indent-sequences: whatever`, such a sequence may be
indented or not, and only a wrong amount of indentation is reported. This scenario is tested by
`IndentationRule_Check_IndentSequencesWhatever_AcceptsBoth`.

**IndentationRule_Check_IndentSequencesConsistent_RequiresTheSameWay**: With `indent-sequences: consistent`, the first
sequence under a key decides for the others. This scenario is tested by
`IndentationRule_Check_IndentSequencesConsistent_RequiresTheSameWay`.

**IndentationRule_Check_FlowCollections_ReportsWrongIndentation**: The lines inside flow collections and their closing
brackets are checked. This scenario is tested by `IndentationRule_Check_FlowCollections_ReportsWrongIndentation`.

**IndentationRule_Check_ExplicitKeys_ReportsWrongIndentation**: Mappings with explicit keys are checked, including keys
and values that hold sequences and block scalars. This scenario is tested by
`IndentationRule_Check_ExplicitKeys_ReportsWrongIndentation`.

**IndentationRule_Check_AnchorOrTagBeforeValue_ReportsWrongIndentation**: An anchor or a tag that ends its line does not
change the indentation of the value after it. This scenario is tested by
`IndentationRule_Check_AnchorOrTagBeforeValue_ReportsWrongIndentation`.

**IndentationRule_Check_MultiLineStringsOff_ReportsNothingForContinuationLines**: By default, the continuation lines of
scalars are not checked. This scenario is tested by
`IndentationRule_Check_MultiLineStringsOff_ReportsNothingForContinuationLines`.

**IndentationRule_Check_MultiLineStringsOn_PlainAndQuoted_ChecksContinuationLines**: With `check-multi-line-strings`,
the continuation lines of plain and quoted scalars are indented like the first character of the text. This scenario is
tested by `IndentationRule_Check_MultiLineStringsOn_PlainAndQuoted_ChecksContinuationLines`.

**IndentationRule_Check_MultiLineStringsOn_BlockScalars_ChecksContent**: With `check-multi-line-strings`, the content of
literal and folded scalars is indented by the number of spaces from its parent, in mappings, sequences, and explicit
keys. This scenario is tested by `IndentationRule_Check_MultiLineStringsOn_BlockScalars_ChecksContent`.

**IndentationRule_Check_BlankLineInScalar_IsNotChecked**: A blank line inside a scalar is not a continuation line, with
either line ending. This scenario is tested by `IndentationRule_Check_BlankLineInScalar_IsNotChecked`.

**IndentationRule_Check_Comments_AreNotChecked**: Comments are not checked, wherever they are indented, and text that
looks like a comment inside a block scalar is not taken for one. This scenario is tested by
`IndentationRule_Check_Comments_AreNotChecked`.

**IndentationRule_Check_Documents_ChecksEachDocumentFromZero**: Every document of a stream starts at column 0, and empty
text, comments, and markers give no finding. This scenario is tested by
`IndentationRule_Check_Documents_ChecksEachDocumentFromZero`.

**IndentationRule_Check_SequenceNotIndentedBeforeSpacesKnown_ReportsExpectedAtLeast**: An unindented sequence under a
key before any level has shown the number of spaces is reported as `expected at least`. This scenario is tested by
`IndentationRule_Check_SequenceNotIndentedBeforeSpacesKnown_ReportsExpectedAtLeast`.

**IndentationRule_Check_Spaces_SetsTheIndentationOfEveryLevel**: The option `spaces` sets the number of spaces of every
level, for 1, 2, 3, 4, and 8, and one space more is reported. This scenario is tested by
`IndentationRule_Check_Spaces_SetsTheIndentationOfEveryLevel`.

**IndentationRule_Check_SpacesConsistent_TakesTheFirstNestedLevel**: With `spaces: consistent`, the first nested level
sets the number for every other level. This scenario is tested by
`IndentationRule_Check_SpacesConsistent_TakesTheFirstNestedLevel`.

**IndentationRule_Check_SameRuleTwice_DoesNotShareState**: The number of spaces that one document showed does not leak
into another check made with the same rule. This scenario is tested by
`IndentationRule_Check_SameRuleTwice_DoesNotShareState`.

**IndentationRule_Check_NoOptions_UsesDefaults**: The defaults are the number of spaces from the document, indented
sequences, and no check of continuation lines. This scenario is tested by
`IndentationRule_Check_NoOptions_UsesDefaults`.

**IndentationRule_Check_CrlfAndLf_GiveSameFindings**: Carriage return line feed endings give the same findings as line
feed endings. This scenario is tested by `IndentationRule_Check_CrlfAndLf_GiveSameFindings`.

**IndentationRule_Check_NoFinalLineBreak_ReportsLikeWithOne**: A text without a final line break is checked like one
with it. This scenario is tested by `IndentationRule_Check_NoFinalLineBreak_ReportsLikeWithOne`.

**IndentationRule_Check_Unicode_CountsCodePoints**: The columns count code points, so that characters outside the Basic
Multilingual Plane do not shift a finding. This scenario is tested by `IndentationRule_Check_Unicode_CountsCodePoints`.

**IndentationRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError**: A syntax error does not stop the rule from
checking the text before the error. This scenario is tested by
`IndentationRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError`.

**IndentationRule_Check_FailureBeforeContent_ReportsNothing**: A failure before any token was settled leaves nothing to
check and does not throw. This scenario is tested by `IndentationRule_Check_FailureBeforeContent_ReportsNothing`.

**IndentationRule_Create_NoOptions_CreatesRuleWithId**: The option defaults are accepted and the rule has its
identifier. This scenario is tested by `IndentationRule_Create_NoOptions_CreatesRuleWithId`.

**IndentationRule_Create_IndentSequencesValue_IsAccepted**: `true`, `false`, `whatever`, and `consistent` are accepted
for `indent-sequences`. This scenario is tested by `IndentationRule_Create_IndentSequencesValue_IsAccepted`.

**IndentationRule_Create_SpacesBoundary_IsAccepted**: The smallest and the largest whole number are accepted for
`spaces`. This scenario is tested by `IndentationRule_Create_SpacesBoundary_IsAccepted`.

**IndentationRule_Create_SpacesInvalid_ReportsOptionProblem**: A boolean, text, a quoted number, a list, zero, and a
negative number for `spaces` are reported with the option name and no rule is created. This scenario is tested by
`IndentationRule_Create_SpacesInvalid_ReportsOptionProblem`.

**IndentationRule_Create_IndentSequencesInvalid_ReportsOptionProblem**: A number, other text, a quoted `true`, and a
list for `indent-sequences` are reported with the option name. This scenario is tested by
`IndentationRule_Create_IndentSequencesInvalid_ReportsOptionProblem`.

**IndentationRule_Create_CheckMultiLineStringsInvalid_ReportsOptionProblem**: A number, text, a quoted `true`, and a
list for `check-multi-line-strings` are reported with the option name. This scenario is tested by
`IndentationRule_Create_CheckMultiLineStringsInvalid_ReportsOptionProblem`.

**IndentationRule_Create_UnknownAndInvalidOptions_AreReportedTogether**: An unknown option is reported together with an
invalid one. This scenario is tested by `IndentationRule_Create_UnknownAndInvalidOptions_AreReportedTogether`.

**IndentationRule_Check_NullDocument_ThrowsArgumentNullException**: A null document is rejected when the rule is called,
not when the findings are read. This scenario is tested by
`IndentationRule_Check_NullDocument_ThrowsArgumentNullException`.

**IndentationRule_GetExpectedIndentation_Document_ListsFoundAndExpectedPerLine**: The expected indentation of every line
is listed with the indentation that the line has. This scenario is tested by
`IndentationRule_GetExpectedIndentation_Document_ListsFoundAndExpectedPerLine`.

**IndentationRule_GetExpectedIndentation_MultiLineStrings_ListsContinuationLines**: The lines that continue a scalar are
listed and marked as such when they are checked. This scenario is tested by
`IndentationRule_GetExpectedIndentation_MultiLineStrings_ListsContinuationLines`.

**IndentationRule_GetExpectedIndentation_UnknownIndentation_IsNegative**: A line for which no indentation can be right
has a negative expected indentation, and its message asks for at least one space more. This scenario is tested by
`IndentationRule_GetExpectedIndentation_UnknownIndentation_IsNegative`.

**IndentationRule_GetExpectedIndentation_NullDocument_ThrowsArgumentNullException**: A null document is rejected by the
method that gives the expected indentation. This scenario is tested by
`IndentationRule_GetExpectedIndentation_NullDocument_ThrowsArgumentNullException`.

**IndentationRule_Fix_Mappings_ReindentsBlocksConsistently**: Block mappings that are indented by another number of
spaces than the option or the first nested level gives are moved level by level, with the children of a moved line.
This scenario is tested by `IndentationRule_Fix_Mappings_ReindentsBlocksConsistently`.

**IndentationRule_Analyze_Findings_AreFixedByTheEditsOfTheirBlock**: The edits of the lines that belong to a moved line
are in the fix of the finding of that line. This scenario is tested by
`IndentationRule_Analyze_Findings_AreFixedByTheEditsOfTheirBlock`.

**IndentationRule_Analyze_CleanText_ReturnsNoFixes**: A text that is indented as required has no fix. This scenario is
tested by `IndentationRule_Analyze_CleanText_ReturnsNoFixes`.

**IndentationRule_Fix_Sequences_FollowsTheIndentSequencesOption**: Sequences under keys are indented, moved back to the
key, or left as they are for every value of `indent-sequences`, with their nested content. This scenario is tested by
`IndentationRule_Fix_Sequences_FollowsTheIndentSequencesOption`.

**IndentationRule_Fix_NoNestedLevelYet_UsesTwoSpaces**: A sequence that has to be indented gets 2 spaces when the
document shows no other nested level. This scenario is tested by `IndentationRule_Fix_NoNestedLevelYet_UsesTwoSpaces`.

**IndentationRule_Fix_Comments_MoveWithTheContentTheyAreIndentedLike**: Comments before, between, and after the lines
move with the line that they are indented like, inline comments stay on their line, and consecutive comments move
together. This scenario is tested by `IndentationRule_Fix_Comments_MoveWithTheContentTheyAreIndentedLike`.

**IndentationRule_Fix_WithCommentsIndentation_ReachesAStableText**: With the rule `comments-indentation` enabled too,
the fix reaches a text that both rules accept, and a second run changes nothing. This scenario is tested by
`IndentationRule_Fix_WithCommentsIndentation_ReachesAStableText`.

**IndentationRule_Fix_MultiLineScalarsAndFlows_MoveWithTheirParent**: Block scalars (literal, folded, kept, and with an
indentation indicator), plain and quoted scalars that span lines, and flow sequences and mappings that span lines move
with their key and keep their relative indentation. This scenario is tested by
`IndentationRule_Fix_MultiLineScalarsAndFlows_MoveWithTheirParent`.

**IndentationRule_Fix_CheckMultiLineStrings_AlignsScalarsAndKeepsBlockScalarContent**: With `check-multi-line-strings`,
a block scalar moves as a whole to the expected indentation of its first line, and the continuation lines of plain and
quoted scalars are aligned. This scenario is tested by
`IndentationRule_Fix_CheckMultiLineStrings_AlignsScalarsAndKeepsBlockScalarContent`.

**IndentationRule_Analyze_BlockScalarLineOfOtherIndentation_HasNoFix**: A line of a block scalar that is indented
differently from its first line is reported and has no edit. This scenario is tested by
`IndentationRule_Analyze_BlockScalarLineOfOtherIndentation_HasNoFix`.

**IndentationRule_Fix_CrlfAndSeveralDocuments_KeepsEndingsAndFixesEachDocument**: Every document of a stream is fixed
and carriage return line feed endings stay. This scenario is tested by
`IndentationRule_Fix_CrlfAndSeveralDocuments_KeepsEndingsAndFixesEachDocument`.

**IndentationRule_Fix_CleanDisabledOrBrokenText_IsNotChanged**: Empty text, text that is indented as required, a region
in which the rule is disabled by a directive, and text with a syntax error are not changed. This scenario is tested by
`IndentationRule_Fix_CleanDisabledOrBrokenText_IsNotChanged`.

**IndentationRule_Analyze_Contract_PhaseRelaxationAndNullArguments**: The fixes are in the layout phase without a data
relaxation, the descriptor states the fixability partial, and a null document or context is rejected by the call. This
scenario is tested by `IndentationRule_Analyze_Contract_PhaseRelaxationAndNullArguments`.

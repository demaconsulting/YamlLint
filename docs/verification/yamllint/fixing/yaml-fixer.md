### YamlFixer

#### Verification Approach

`YamlFixer` and its public types are verified with unit tests in `YamlFixerTests.cs` (text), `YamlFixerFilesTests.cs`
(files), `FixedFileTests.cs`, `FixResultTests.cs`, `FixFilesRequestTests.cs`, `FixOptionsTests.cs`, and
`AppliedFixTests.cs`. The unit is tested with the real rules, engine, and settings, because its behavior is the fix of
real text; the helpers `FixSupport` and `TempDirectory` build settings that enable one rule and a folder for each test,
and `Yaml` makes spaces, line endings, and the final line feed explicit. The tests of files use real files in a unique
temporary folder, including files in several encodings. `FixInvariantTests.cs` fixes a set of documents with many
settings and checks the properties that every fix has to have: the data is unchanged and a second run changes nothing.

#### Test Environment

N/A - standard test environment. The tests of the permissions, attributes, and access control entries of a file run on
the systems that have them and the test of the write failure of a read-only file on Windows; they are skipped elsewhere.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- A text with a fixable problem is fixed with the options and level of its rule; a clean text and the empty text are
  unchanged; a byte order mark character is ignored; the display path is kept.
- Only enabled rules fix, the ignore patterns and the directives of the text apply, and a text with `disable-file` or a
  syntax error is unchanged.
- A fix that changes the data is refused with a reason and the others are applied; the remaining problems equal the
  problems of a lint of the fixed text.
- The pass limit is honored and reported, and is validated between 1 and 1000.
- Invalid options and null arguments are rejected as the contract says; the result is the same for the same input, also
  from many threads.
- Files are selected like the linter selects them, fixed in order, written once, only when changed, through a temporary
  file that is not left behind, with their encoding, byte order mark, line endings, and permissions kept; a dry run
  writes nothing.
- A missing path, an unreadable file, and a file that cannot be written are failures while the other files are fixed;
  a file with a syntax error is not written; cancellation throws.
- The result counts files, changes, fixes, and problems by level; its lists are read-only copies; its constructors
  reject invalid values; a fixed file creates its diff.

#### Test Scenarios

**Fix of a text**: A rule with default options fixes its problem, a long comment is wrapped within the default limit, a
clean text and the empty text are unchanged, and the display path is kept. Tested by
`YamlFixer_FixText_FixableRuleWithDefaultOptions_FixesItsProblem`,
`YamlFixer_FixText_LongComment_IsWrappedWithinTheDefaultLimit`, `YamlFixer_FixText_CleanText_IsUnchanged`,
`YamlFixer_FixText_EmptyText_IsUnchanged`, and `YamlFixer_FixText_DisplayPath_IsKeptAsGivenAndShownInProblems`.

**Byte order mark**: A leading mark character, and a text that is only the mark, are ignored. Tested by
`YamlFixer_FixText_LeadingByteOrderMark_IsIgnored` and `YamlFixer_FixText_OnlyByteOrderMark_IsEmptyText`.

**Settings select the fixes**: Only the enabled rules fix, no enabled rule changes nothing, a rule at warning level
fixes too, the ignore patterns of a rule skip matching paths and not the other rules, and the directives disable the fix
on their lines or for the whole file. Tested by `YamlFixer_FixText_OnlyEnabledRulesFix`,
`YamlFixer_FixText_NoEnabledRule_ChangesNothing`, `YamlFixer_FixText_RuleAtWarningLevel_FixesToo`,
`YamlFixer_FixText_RuleIgnorePattern_SkipsMatchingDisplayPaths`,
`YamlFixer_FixText_RuleIgnorePattern_OtherRulesStillFix`, `YamlFixer_FixText_Directives_DisableTheFixOfTheDisabledRule`,
and `YamlFixer_FixText_DisableFileDirective_LeavesFileAlone`.

**Line endings**: Lines that a fix adds use the line ending of a CRLF text, including the lines of a wrapped comment;
the `new-lines` rule converts the endings to CRLF or to those of the platform. Tested by
`YamlFixer_FixText_CrlfFile_KeepsCrlfWhenInsertingLines`, `YamlFixer_FixText_CrlfFile_WrappedCommentUsesCrlf`,
`YamlFixer_FixText_NewLinesDos_ConvertsLfToCrlf`, and `YamlFixer_FixText_NewLinesPlatform_UsesLineEndingOfThePlatform`.

**Syntax error**: A text that does not parse comes back unchanged with its syntax problem. Tested by
`YamlFixer_FixText_SyntaxError_IsReturnedUnchangedWithSyntaxProblem`.

**Fixed point**: The text that a fix returns is not changed by fixing it again, and the pass limit is not the reason a
fix stops, for a long run of comments whose indentation depends on each other, a trailing comma in a flow collection, a
paragraph of long comments, and scalars whose whitespace or blank lines are part of their value. Tested by
`FixStability_CommentsOfWrongIndentation_AreFixedInOnePass`,
`FixStability_TrailingCommaInFlowCollection_ConvergesAndStays`, `FixStability_LongCommentParagraph_IsWrappedOnce`,
`FixStability_CommentsWithUrlsListsAndCode_AreWrappedAndStable`,
`FixStability_BlockScalarsWithSpacesAndBlankLines_AreLeftAndStay`, and
`YamlFixer_FixText_BlankLinesInsideBlockScalar_AreRefusedAndKeepTheBlock`.

**Refused fixes**: A fix that changes the data is refused with a reason, and the other fixes of the text are applied.
Blank lines inside a block scalar are refused and reported with the reason of the rule, and the block scalar keeps its
style. Tested by
`YamlFixer_FixText_FixThatChangesData_IsRefusedWithReason`,
`YamlFixer_FixText_BlankLinesInsideBlockScalar_AreRefusedAndKeepTheBlock`, and
`YamlFixer_FixText_RefusedFixAmongOtherFixes_OtherFixesAreApplied`.

**Problems that their rule explains**: A long line in a literal block scalar is left, listed with the refused fixes
with the reason of the rule at the position of its problem, and stays a remaining problem. Tested by
`YamlFixer_FixText_ProblemThatItsRuleExplains_IsListedWithTheReason`.

**Repeated key next to a long line**: With the unsafe fixes, a long value of a repeated key is broken, both entries of
the key stay, and the repeat is the only problem left, neither fixable nor fixable with the unsafe fixes. Tested by
`YamlFixer_FixText_RepeatedKeyWithLongLineAndUnsafeFixes_FixesTheLineAndKeepsBothKeys`.

**Remaining problems**: The remaining problems equal the problems of a lint of the fixed text, and an unfixable problem
keeps the level of its rule. Tested by `YamlFixer_FixText_RemainingProblems_AreWhatLintTextReportsForFixedText` and
`YamlFixer_FixText_UnfixableProblem_KeepsLevelOfRule`.

**Pass limit**: One pass stops and reports the limit, two passes finish and the applied fixes carry their pass, the
largest limit is accepted. Tested by `YamlFixer_FixText_MaxPassesOne_StopsAfterOnePassAndReportsLimit`,
`YamlFixer_FixText_MaxPassesTwo_FinishesAndAppliedFixesCarryTheirPass`, and
`YamlFixer_FixText_MaxPassesLargest_IsAccepted`.

**Arguments and determinism**: Invalid options are listed in one exception, null arguments are rejected, null options
mean the defaults, the same input gives the same result, and parallel calls with shared settings give equal results.
Tested by `YamlFixer_FixText_InvalidRuleOptions_ThrowsArgumentExceptionListingEveryProblem`,
`YamlFixer_FixText_NullArguments_ThrowArgumentNullException`, `YamlFixer_FixText_NullOptions_MeansDefaultOptions`,
`YamlFixer_FixText_SameInputTwice_GivesSameResult`, and
`YamlFixer_FixText_ParallelCallsWithSameSettings_GiveEqualResults`.

**Selection and fix of files**: A changed file is written, an absolute path is fixed, a directory is selected with the
YAML file patterns and the ignore patterns of the settings, no path means the working directory, a relative path is
shown with `/`, the settings root is the base of the ignore patterns, and the counts of several files are computed.
Tested by `YamlFixer_FixFilesAsync_ChangedFile_IsWritten`, `YamlFixer_FixFilesAsync_AbsolutePath_IsFixed`,
`YamlFixer_FixFilesAsync_Directory_UsesYamlFilesAndIgnorePatternsOfSettings`,
`YamlFixer_FixFilesAsync_NoPaths_MeansWorkingDirectory`,
`YamlFixer_FixFilesAsync_RelativePath_IsRelativeToWorkingDirectoryAndDisplayedWithSlash`,
`YamlFixer_FixFilesAsync_SettingsRoot_IsBaseOfIgnorePatterns`, and
`YamlFixer_FixFilesAsync_SeveralFiles_ResultCountsAreComputed`.

**Writing**: An unchanged file and an empty file are not written, a changed file leaves no temporary file and keeps its
permissions, the encoding and byte order mark are kept byte for byte, CRLF is kept, a dry run writes nothing and reports
the fixed text, and a second run changes nothing. Tested by `YamlFixer_FixFilesAsync_UnchangedFile_IsNotWritten`,
`YamlFixer_FixFilesAsync_EmptyFile_IsNotWritten`, `YamlFixer_FixFilesAsync_ChangedFile_LeavesNoTemporaryFile`,
`YamlFixer_FixFilesAsync_ChangedFile_KeepsUnixPermissions`,
`YamlFixer_FixFilesAsync_ChangedFile_KeepsWindowsAttributes`,
`YamlFixer_FixFilesAsync_ChangedFile_KeepsWindowsAccessControlEntries`,
`YamlFixer_FixFilesAsync_Encoding_IsPreservedByteForByte`,
`YamlFixer_FixFilesAsync_CrlfFile_KeepsCrlf`,
`YamlFixer_FixFilesAsync_WriteChangesFalse_WritesNothingAndReportsFixedText`,
`YamlFixer_FixFilesAsync_SecondRun_ChangesNothing`, and
`YamlFixer_FixFilesAsync_MaxPassesOne_StopsAfterOnePassAndWritesWhatWasFixed`.

**Failures of files**: A file with a syntax error is not written, an unreadable file and a missing path are failures
with the other files fixed in order, and a read-only file is a write failure with the fixed text in the result. Tested
by `YamlFixer_FixFilesAsync_SyntaxErrorFile_IsNotWrittenAndReportsSyntaxProblem`,
`YamlFixer_FixFilesAsync_UnreadableFile_IsFailureAndOthersAreFixedInOrder`,
`YamlFixer_FixFilesAsync_MissingPath_IsFailureAndRunContinues`, and
`YamlFixer_FixFilesAsync_ReadOnlyFile_IsWriteFailureWithFixedTextInResult`.

**Cancellation and arguments of the files fix**: A canceled token throws and leaves the file untouched, invalid options
throw from the call, and null arguments are rejected. Tested by
`YamlFixer_FixFilesAsync_CanceledToken_ThrowsOperationCanceledException`,
`YamlFixer_FixFilesAsync_InvalidRuleOptions_ThrowsArgumentExceptionFromCall`, and
`YamlFixer_FixFilesAsync_NullArguments_ThrowArgumentNullException`.

**Fixed file**: The constructor stores every value, a missing written flag is false, empty values are accepted, the
changed flag follows the texts, the diff has the display path and is empty for an unchanged file, lists are copies and
read-only, and invalid values are rejected. Tested by `FixedFile_Constructor_ValidArguments_StoresEveryValue`,
`FixedFile_Constructor_WasWrittenOmitted_IsFalse`, `FixedFile_Constructor_EmptyValues_AreAccepted`,
`FixedFile_IsChanged_EqualTexts_IsFalse`, `FixedFile_IsChanged_DifferentTexts_IsTrue`,
`FixedFile_ToUnifiedDiff_ChangedFile_ReturnsDiffWithDisplayPath`,
`FixedFile_ToUnifiedDiff_UnchangedFile_ReturnsEmptyString`, `FixedFile_Lists_AreCopiesOfTheSource`,
`FixedFile_Lists_AreReadOnly`, `FixedFile_Constructor_NullArguments_ThrowArgumentNullException`,
`FixedFile_Constructor_NullListElements_ThrowArgumentNullException`, and
`FixedFile_Constructor_NegativePassCount_ThrowsArgumentOutOfRangeException`.

**Result**: Counts are zero for no files, are computed from the files, count failures separately, count a clean file as
checked only, flatten the remaining problems in file order, and the lists are read-only copies; null values are
rejected. Tested by `FixResult_Constructor_NoFilesAndNoFailures_HasZeroCounts`,
`FixResult_Constructor_Files_ComputesCounts`, `FixResult_RemainingProblems_AreFlattenedInFileOrder`,
`FixResult_Constructor_Failures_AreKeptAndNotCounted`, `FixResult_Constructor_CleanUnchangedFile_IsOnlyChecked`,
`FixResult_Lists_AreReadOnlyCopies`, `FixResult_Constructor_NullArguments_ThrowArgumentNullException`, and
`FixResult_Constructor_NullElements_ThrowArgumentNullException`.

**Request, options, and fix records**: A request has its defaults, stores its properties, copies its paths and rejects
null paths; the options default to 10 passes, accept 1 to 1000, and reject other values also through a copy; the applied
and refused fix store their values and compare by value. Tested by
`FixFilesRequest_Defaults_AreWriteWithDefaultOptionsAndNoPaths`, `FixFilesRequest_Properties_AreStored`,
`FixFilesRequest_Paths_AreCopiedAndReadOnly`, `FixFilesRequest_Paths_NullListOrNullElement_ThrowsArgumentNullException`,
`FixOptions_MaxPasses_Default_IsTen`, `FixOptions_Default_HasDefaultValuesAndIsShared`,
`FixOptions_LargestMaxPasses_IsOneThousand`, `FixOptions_MaxPasses_ValidValue_IsStored`,
`FixOptions_MaxPasses_InvalidValue_ThrowsArgumentOutOfRangeException`, `FixOptions_With_ChangesCopyAndValidates`,
`AppliedFix_Constructor_StoresEveryValue`, `AppliedFix_Equality_IsByValueAndWithChangesCopy`,
`RefusedFix_Constructor_StoresEveryValue`, and `RefusedFix_Equality_IsByValueAndWithChangesCopy`.

### YamlLinter

#### Verification Approach

`YamlLinter` is verified with unit tests in two classes. `YamlLinterTests.cs` lints texts with `LintText` and uses the
real rules, so it also proves each of the five line rules and each of the eighteen token-based rules end to end through
the
engine, and the directive edge cases that are visible at the public API. `YamlLinterFilesTests.cs` lints files with
`LintFilesAsync`: it builds directory trees and files (including files in other encodings and a file that another stream
holds open) in a unique temporary folder and passes the working directory explicitly. The real file selection, settings,
rules, and syntax checker are used; nothing is mocked. The test of a file that cannot be read relies on the operating
system refusing a read while another stream has the file open without sharing.

#### Test Environment

N/A - standard test environment with a writable temporary folder.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- A clean document has no problems, and a violation of each of `trailing-spaces`, `line-length`,
  `new-line-at-end-of-file`, `new-lines`, and `empty-lines` is reported with the message and position of yamllint.
- A violation of each of the token-based rules `braces`, `brackets`, `colons`, `comments`, `comments-indentation`,
  `commas`, `hyphens`, `indentation`, `document-start`, `document-end`, `truthy`, `octal-values`, `float-values`,
  `empty-values`, `anchors`, `key-duplicates`, `key-ordering`, and `quoted-strings` is reported with the message,
  position, and level of yamllint; the 23 implemented rules are therefore all proved through the engine at this level.
- Levels and options come from the settings; the relaxed preset reports `line-length` as a warning.
- A leading byte order mark does not change columns; the display path is reported as given and matches rule ignores.
- Directive comments suppress by line, by range, for all rules, and for the file, are not found in block scalars,
  and do not suppress a syntax problem.
- Invalid options and `null` arguments are rejected by the call, also for `LintFilesAsync`.
- The same settings give identical results from 64 concurrent calls.
- Files in directories are selected with the YAML file patterns and ignore patterns relative to the settings root,
  and a named file is linted whatever its name; the order is the same in every run.
- A missing path, a file that is not valid UTF-8, and a file that cannot be read are failures, in that order, and the
  other files are still linted and counted.
- UTF-8 and UTF-16 files with a mark are linted without shifted columns.
- A canceled token ends the run with an operation canceled exception.
- A result copies its lists, exposes them read-only, counts levels, and rejects invalid arguments; a files request
  copies its paths and rejects null paths, and a linted text counts as one checked file.

#### Test Scenarios

**YamlLinter_LintText_CleanDocument_HasNoProblems**: A document that complies with the default settings has no
problem, no failure, and one file checked. This scenario is tested by
`YamlLinter_LintText_CleanDocument_HasNoProblems`.

**YamlLinter_LintText_TrailingSpaces_ReportsProblem**: Two trailing spaces are reported after the last character.
This scenario is tested by `YamlLinter_LintText_TrailingSpaces_ReportsProblem`.

**YamlLinter_LintText_LineTooLong_ReportsProblem**: A line of 81 characters is reported at column 81 with the count
in the message. This scenario is tested by `YamlLinter_LintText_LineTooLong_ReportsProblem`.

**YamlLinter_LintText_NoFinalNewline_ReportsProblem**: A last line without a terminator is reported. This scenario
is tested by `YamlLinter_LintText_NoFinalNewline_ReportsProblem`.

**YamlLinter_LintText_CrlfLineEndings_ReportsProblemOnce**: Carriage return line feed endings under the default type
are reported once, on the first line. This scenario is tested by
`YamlLinter_LintText_CrlfLineEndings_ReportsProblemOnce`.

**YamlLinter_LintText_TooManyBlankLines_ReportsProblem**: Three blank lines are reported on the last of them. This
scenario is tested by `YamlLinter_LintText_TooManyBlankLines_ReportsProblem`.

**YamlLinter_LintText_ProblemsOfSeveralRules_AreInLineOrder**: Problems of three rules come in line order. This
scenario is tested by `YamlLinter_LintText_ProblemsOfSeveralRules_AreInLineOrder`.

**YamlLinter_LintText_TokenRuleViolation_ReportsProblemOfThatRule**: For each of the eighteen token-based rules
(`braces`, `brackets`, `colons`, `comments`, `comments-indentation`, `commas`, `hyphens`, `indentation`,
`document-start`, `document-end`, `truthy`, `octal-values`, `float-values`, `empty-values`, `anchors`,
`key-duplicates`, `key-ordering`, and `quoted-strings`, with `document-end`, `octal-values`, `empty-values`,
`key-ordering`, `quoted-strings` (for strings that match `QUOTE` only), and `float-values` (with its option that forbids
values that are not numbers) turned on in the settings), a text that violates only that rule is linted with the default
settings. Exactly one problem is reported, with the rule, the message and position of yamllint, and the level of the
settings (a warning for `comments`, `comments-indentation`, `document-start`, and `truthy`; an error for the others),
and the field that says whether the problem is fixable is `true` only for a rule that has a fix that a plain fixing run
applies, and the field that says that only the unsafe fixes fix it is `true` for the problems of `truthy`,
`octal-values`, `float-values`, and `key-ordering`. This
scenario is tested by `YamlLinter_LintText_TokenRuleViolation_ReportsProblemOfThatRule`.

**YamlLinter_LintText_RelaxedPreset_ReportsLineLengthAsWarning**: Under the relaxed preset a long line is a warning
and a trailing space is an error, and the counts follow. This scenario is tested by
`YamlLinter_LintText_RelaxedPreset_ReportsLineLengthAsWarning`.

**YamlLinter_LintText_RuleDisabledInSettings_ReportsNothing**: A rule that the settings disable does not report.
This scenario is tested by `YamlLinter_LintText_RuleDisabledInSettings_ReportsNothing`.

**YamlLinter_LintText_RuleOptionsInSettings_ChangeResult**: A maximum of 5 for `line-length` changes the message.
This scenario is tested by `YamlLinter_LintText_RuleOptionsInSettings_ChangeResult`.

**YamlLinter_LintText_InvalidYaml_ReportsSyntaxAndLineRuleProblems**: A syntax error and a trailing space in one text
are both reported. This scenario is tested by `YamlLinter_LintText_InvalidYaml_ReportsSyntaxAndLineRuleProblems`.

**YamlLinter_LintText_LeadingByteOrderMark_IsIgnored**: A leading mark character does not shift the column. This
scenario is tested by `YamlLinter_LintText_LeadingByteOrderMark_IsIgnored`.

**YamlLinter_LintText_RuleIgnore_UsesDisplayPath**: A rule ignore matches the display path, also with backslashes or
a leading `./`, and does not match a path that leaves the root or a name that is not a path. This scenario is tested
by `YamlLinter_LintText_RuleIgnore_UsesDisplayPath`.

**YamlLinter_LintText_DisplayPath_IsReportedAsGiven**: The problem carries the display path as given. This scenario
is tested by `YamlLinter_LintText_DisplayPath_IsReportedAsGiven`.

**YamlLinter_LintText_TrailingDisableLine_SuppressesItsLine**: A trailing `disable-line` with a rule suppresses its
line only. This scenario is tested by `YamlLinter_LintText_TrailingDisableLine_SuppressesItsLine`.

**YamlLinter_LintText_OwnLineDisableLine_SuppressesNextLineOnly**: A `disable-line` on its own line suppresses the
next line only. This scenario is tested by `YamlLinter_LintText_OwnLineDisableLine_SuppressesNextLineOnly`.

**YamlLinter_LintText_DisableEnableRange_SuppressesLinesInBetween**: Lines from the `disable` comment to before the
`enable` comment are suppressed; the lines of both comments show when the directives take effect. This scenario is
tested by `YamlLinter_LintText_DisableEnableRange_SuppressesLinesInBetween`.

**YamlLinter_LintText_DisableAll_SuppressesEveryRuleUntilEnable**: A `disable` without a rule list suppresses every
rule until `enable`. This scenario is tested by `YamlLinter_LintText_DisableAll_SuppressesEveryRuleUntilEnable`.

**YamlLinter_LintText_DisableFile_SuppressesEverything**: A disabled file reports nothing but still counts as
checked. This scenario is tested by `YamlLinter_LintText_DisableFile_SuppressesEverything`.

**YamlLinter_LintText_DirectiveTextInBlockScalar_DoesNotSuppress**: A directive inside a block scalar is not one.
This scenario is tested by `YamlLinter_LintText_DirectiveTextInBlockScalar_DoesNotSuppress`.

**YamlLinter_LintText_DisableAllThenSyntaxError_SyntaxStillReported**: A disable-all directive does not hide a
syntax problem. This scenario is tested by `YamlLinter_LintText_DisableAllThenSyntaxError_SyntaxStillReported`.

**YamlLinter_LintText_InvalidRuleOptions_ThrowsArgumentException**: A `max` of the wrong kind throws an exception
that names the rule. This scenario is tested by `YamlLinter_LintText_InvalidRuleOptions_ThrowsArgumentException`.

**YamlLinter_LintText_NullArguments_ThrowArgumentNullException**: Each `null` argument is rejected. This scenario is
tested by `YamlLinter_LintText_NullArguments_ThrowArgumentNullException`.

**YamlLinter_LintText_SameSettingsFromManyThreads_GiveIdenticalResults**: 64 parallel calls with the same settings
give the result of the sequential call. This scenario is tested by
`YamlLinter_LintText_SameSettingsFromManyThreads_GiveIdenticalResults`.

**LintResult_Constructor_CopiesListsAndCountsLevels**: A result is not affected when the source lists are cleared,
and counts errors and warnings. This scenario is tested by `LintResult_Constructor_CopiesListsAndCountsLevels`.

**LintResult_Constructor_InvalidArguments_Throw**: `null` lists, `null` elements, and a negative count are rejected.
This scenario is tested by `LintResult_Constructor_InvalidArguments_Throw`.

**LintResult_Lists_AreReadOnlyWhenCast**: The lists of a result are not `List<T>` and refuse changes when a consumer
casts them to a collection interface. This scenario is tested by `LintResult_Lists_AreReadOnlyWhenCast`.

**YamlLinter_LintText_AnyText_CountsOneCheckedFile**: A clean text and a text with a problem each count as one
checked file and have no failure. This scenario is tested by `YamlLinter_LintText_AnyText_CountsOneCheckedFile`.

**YamlLinter_LintFilesAsync_RequestPaths_AreCopiedAndReadOnly**: Changing the list that was assigned to the request
after creating it does not change the run, and the list of the request refuses changes. This scenario is tested by
`YamlLinter_LintFilesAsync_RequestPaths_AreCopiedAndReadOnly`.

**YamlLinter_LintFilesAsync_Failures_ListSelectionFailuresBeforeReadFailures**: A file that cannot be decoded is
named before a missing path; the failure of the selection is listed first. This scenario is tested by
`YamlLinter_LintFilesAsync_Failures_ListSelectionFailuresBeforeReadFailures`.

**YamlLinter_LintFilesAsync_Directory_LintsYamlFilesWithDisplayPaths**: A directory with YAML files and a text file
gives the problems of the YAML files only, in order, with relative display paths. This scenario is tested by
`YamlLinter_LintFilesAsync_Directory_LintsYamlFilesWithDisplayPaths`.

**YamlLinter_LintFilesAsync_IgnoreAndYamlFiles_SelectFiles**: The ignore patterns and the file patterns of the
settings select the files. This scenario is tested by `YamlLinter_LintFilesAsync_IgnoreAndYamlFiles_SelectFiles`.

**YamlLinter_LintFilesAsync_SettingsRoot_IsBaseOfIgnorePatterns**: An anchored ignore pattern is relative to the
settings root. This scenario is tested by `YamlLinter_LintFilesAsync_SettingsRoot_IsBaseOfIgnorePatterns`.

**YamlLinter_LintFilesAsync_RuleIgnore_RelativeToRootAndNeverOutsideIt**: A rule ignore skips a file inside the
settings root and does not skip a file outside it. This scenario is tested by
`YamlLinter_LintFilesAsync_RuleIgnore_RelativeToRootAndNeverOutsideIt`.

**YamlLinter_LintFilesAsync_MissingPathAndInvalidEncoding_AreFailuresAndRunContinues**: A missing path and a file
that is not UTF-8 are failures, in that order, and the other files are linted. This scenario is tested by
`YamlLinter_LintFilesAsync_MissingPathAndInvalidEncoding_AreFailuresAndRunContinues`.

**YamlLinter_LintFilesAsync_LockedFile_IsFailure**: A file that is held open without sharing is a failure that names
its display path, and the other file is checked. This scenario is tested by
`YamlLinter_LintFilesAsync_LockedFile_IsFailure`.

**YamlLinter_LintFilesAsync_Utf16FileWithMark_IsLinted**: A UTF-16 file with a mark is linted at the right column.
This scenario is tested by `YamlLinter_LintFilesAsync_Utf16FileWithMark_IsLinted`.

**YamlLinter_LintFilesAsync_Utf8FileWithMark_ColumnsAreNotShifted**: A UTF-8 file with a mark is linted at the right
column. This scenario is tested by `YamlLinter_LintFilesAsync_Utf8FileWithMark_ColumnsAreNotShifted`.

**YamlLinter_LintFilesAsync_TwoRuns_GiveSameOrderedProblems**: Two runs over files in several directories give the
same problems in the ordinal order of their paths. This scenario is tested by
`YamlLinter_LintFilesAsync_TwoRuns_GiveSameOrderedProblems`.

**YamlLinter_LintFilesAsync_ExplicitFile_IsLintedWhateverItsName**: A named file that does not match the YAML file
patterns is linted. This scenario is tested by `YamlLinter_LintFilesAsync_ExplicitFile_IsLintedWhateverItsName`.

**YamlLinter_LintFilesAsync_CanceledToken_ThrowsOperationCanceledException**: A token that is already canceled ends
the run. This scenario is tested by `YamlLinter_LintFilesAsync_CanceledToken_ThrowsOperationCanceledException`.

**YamlLinter_LintFilesAsync_InvalidRuleOptions_ThrowsArgumentExceptionFromCall**: Invalid options are thrown by the
call, not by the task. This scenario is tested by
`YamlLinter_LintFilesAsync_InvalidRuleOptions_ThrowsArgumentExceptionFromCall`.

**YamlLinter_LintFilesAsync_NullArguments_ThrowArgumentNullException**: A `null` request and a request without
settings are rejected by the call; a `null` list of paths and a `null` path are rejected when they are assigned to
the request. This scenario is tested by
`YamlLinter_LintFilesAsync_NullArguments_ThrowArgumentNullException`.

**YamlLinter_LintFilesAsync_CleanFile_IsCountedAsChecked**: A file without a problem counts as checked. This scenario
is tested by `YamlLinter_LintFilesAsync_CleanFile_IsCountedAsChecked`.

**YamlLinter_LintFilesAsync_InvalidYamlFile_ReportsSyntaxAndLineRuleProblems**: A file with a syntax error and a
trailing space gives both problems in order. This scenario is tested by
`YamlLinter_LintFilesAsync_InvalidYamlFile_ReportsSyntaxAndLineRuleProblems`.

**YamlLinter_LintText_FixableFlag_IsTrueOnlyForProblemsWithFix**: A problem of a rule that has a fix is marked fixable
and one without a fix is not, including a missing start marker, trailing spaces inside a block scalar, and the problem
of a syntax error. This scenario is tested by `YamlLinter_LintText_FixableFlag_IsTrueOnlyForProblemsWithFix`,
`YamlLinter_LintText_MissingDocumentStart_IsFixable`, `YamlLinter_LintText_ForbiddenFlowMapping_IsNotFixable`,
`YamlLinter_LintText_TrailingSpacesInBlockScalar_IsNotFixable`, and `YamlLinter_LintText_SyntaxProblem_IsNotFixable`.

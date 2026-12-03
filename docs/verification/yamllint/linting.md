## Linting

### Verification Approach

The `Linting` subsystem is verified by integration tests in `LintingSubsystemTests.cs`. The tests use the real
rules from the catalog, the real file selection, and settings that are loaded from configuration text with the real
`SettingsLoader`; files are written to a unique temporary folder. The tests of the individual units are unit tests;
the subsystem tests prove that the engine, the rules, the settings, and the file selection fit together the way the
tool and applications use them. No mocking is used.

### Test Environment

N/A - standard test environment with a writable temporary folder. Every test uses its own folder and passes the
working directory explicitly, so the tests do not depend on the current directory.

### Acceptance Criteria

- All subsystem tests pass with zero failures.
- A problem is marked fixable exactly when its rule has a fix for it that a plain fixing run applies, never for a text
  with a syntax error, and a text
  that was decoded from a file is encoded back to the bytes of the file.
- Every implemented rule has a sample text that makes it report through the engine, and the sample reports exactly
  that rule; a rule that is added to the catalog fails the test until its sample is added.
- A syntax error is reported as an error-level `syntax` problem, together with the problems of the line-based rules and
  of the token-based rules before the error, also for text that the YAML reader accepts and yamllint rejects; the first
  rule finding at the position of the syntax problem is replaced by it.
- Directive comments suppress by rule, by line, and by file, and do not suppress the syntax problem, except that a
  `disable-file` first line skips the whole file, as yamllint does, so that nothing is reported for it.
- Ranges that are disabled and enabled again suppress only the lines in between, and directive-like text inside
  quoted and block scalars suppresses nothing.
- The levels, the disabled rules, and the per-rule ignore patterns of loaded settings are honored.
- Problems are in file order and then in line, column, and rule order, with every field of each problem, and the
  counts of errors and warnings follow their levels.
- Invalid options of several rules are reported together, by the call, before any file is checked.
- Files in UTF-8, UTF-16, and UTF-32 with a byte order mark are decoded and their problems are at the columns of
  the text.
- Many concurrent runs with one settings instance give the results of a sequential run.
- The lists of a result cannot be changed by a consumer.
- A loaded configuration with an ignore block, a file pattern, and a rule level selects and lints the expected files.
- A missing path and a file with invalid bytes are failures and the other files are still linted.
- A canceled token stops the run with an operation canceled exception.

### Test Scenarios

**LintingSubsystem_ImplementedRules_EachReportsThroughEngine**: A violating sample for each implemented rule is linted
with the default settings and the rules that the default settings leave off turned on (the document end, the key order,
and the quoted strings, the last for strings that match `QUOTE` only); each reports exactly its own rule, and the set of
samples equals the set of implemented rules. This scenario is tested by
`LintingSubsystem_ImplementedRules_EachReportsThroughEngine`.

**LintingSubsystem_InvalidYaml_ReportsSyntaxProblemAndLineRulesStillRun**: A text with a bad indentation, a
trailing space, and no final line feed gives the trailing-spaces problem, the syntax problem, and the
new-line-at-end-of-file problem, in position order. This scenario is tested by
`LintingSubsystem_InvalidYaml_ReportsSyntaxProblemAndLineRulesStillRun`.

**LintingSubsystem_TextThatYamllintRejects_ReportsSyntaxProblem**: A tab after a flow sequence and a bare document after
a document end marker, the two texts of the bug report, give the `syntax` problem at the position that yamllint reports,
with the finding of `trailing-spaces` at the same position giving way to it. This scenario is tested by
`LintingSubsystem_TextThatYamllintRejects_ReportsSyntaxProblem`.

**LintingSubsystem_EdgeInputs_NeverThrow**: Every written edge case, every prefix of a document that uses many features
of YAML, and that document with one extra character inserted at every position are linted with every rule enabled; no
text throws, and every problem has a position and a rule. This scenario is tested by
`LintingSubsystem_EdgeInputs_NeverThrow`.

**LintingSubsystem_TagThatIsNotAUri_ReportsSyntaxProblem**: A verbatim tag that is not a valid URI gives a syntax
problem and the line rules still report. This scenario is tested by
`LintingSubsystem_TagThatIsNotAUri_ReportsSyntaxProblem`. **LintingSubsystem_Directives_SuppressByRuleLineAndFile**: A
rule list, a disable-line comment, and a disable-file comment each suppress what they name, and a disable-all comment
does not suppress a syntax problem. This scenario is tested by `LintingSubsystem_Directives_SuppressByRuleLineAndFile`.

**LintingSubsystem_LevelsDisabledRulesAndRuleIgnore_AreHonored**: Settings loaded from text with a warning level, a
disabled rule, and a per-rule ignore block are used on a path that is ignored by the block and on one that is not.
This scenario is tested by `LintingSubsystem_LevelsDisabledRulesAndRuleIgnore_AreHonored`.

**LintingSubsystem_Problems_AreOrderedAndCounted**: A text with errors and warnings from four rules under the
relaxed preset gives the problems in line order, the counts of both levels, and a problem with all its fields. This
scenario is tested by `LintingSubsystem_Problems_AreOrderedAndCounted`.

**LintingSubsystem_ConfigurationFile_LintsSelectedFiles**: A configuration file with a preset, an ignore block, a
file pattern, and a rule level is loaded, and the files of its folder are linted with the folder as settings root;
the ignored folder and the file that does not match are not linted, and the problem has the configured level. This
scenario is tested by `LintingSubsystem_ConfigurationFile_LintsSelectedFiles`.

**LintingSubsystem_MissingAndInvalidFiles_DoNotStopRun**: A missing path, a file with invalid bytes, and a file with a
problem are linted together; two failures, one checked file, and one problem result, and the failure of the file with
invalid bytes names the encoding (UTF-8). This scenario is tested by
`LintingSubsystem_MissingAndInvalidFiles_DoNotStopRun`.

**LintingSubsystem_UnreadableFile_IsFailureAndDoesNotStopRun**: A file that cannot be read (held open exclusively on
Windows, with all permissions removed on other systems, and skipped where the user can read it anyway) and a file with a
problem are linted together; the unreadable file is a failure whose message starts with "cannot read the file", and the
other file is checked. This scenario is tested by `LintingSubsystem_UnreadableFile_IsFailureAndDoesNotStopRun`.

**LintingSubsystem_InvalidOptions_AreReportedTogetherBeforeAnyFileIsChecked**: Settings with invalid options for
three rules are given to `LintText` and `LintFilesAsync`; both throw an exception whose message names all three
rules, and `LintFilesAsync` throws from the call itself, so that no run is started and no file is read. This
scenario is tested by `LintingSubsystem_InvalidOptions_AreReportedTogetherBeforeAnyFileIsChecked`.

**LintingSubsystem_EncodedFile_IsDecodedAndLinted**: For each of UTF-8, UTF-16 in both byte orders, and UTF-32 in
both byte orders, a file behind its byte order mark is linted; the one problem is at the line and column of the
text, and no failure is reported. This scenario is tested by `LintingSubsystem_EncodedFile_IsDecodedAndLinted`.

**LintingSubsystem_SharedSettings_ConcurrentRuns_GiveIdenticalResults**: Many file runs and text runs that share one
settings instance run at the same time; each gives the problems and counts of the sequential run. This scenario is
tested by `LintingSubsystem_SharedSettings_ConcurrentRuns_GiveIdenticalResults`.

**LintingSubsystem_DirectiveRangesAndScalarText_SuppressOnlyInRealComments**: A range that disables a rule and
enables it again suppresses only the lines between its comments, and directive-like text in a quoted scalar and in
a block scalar suppresses nothing. This scenario is tested by
`LintingSubsystem_DirectiveRangesAndScalarText_SuppressOnlyInRealComments`.

**LintingSubsystem_ProblemsOfSeveralFiles_AreOrderedWithCompleteFields**: Three files, two of which have two problems
at the same line and column, give every problem with its file, line, column, level, rule, and message, in file
order, with the rule identifiers breaking the tie. This scenario is tested by
`LintingSubsystem_ProblemsOfSeveralFiles_AreOrderedWithCompleteFields`.

**LintingSubsystem_Result_ListsCannotBeChanged**: The lists of a result refuse changes through their collection
interfaces. This scenario is tested by `LintingSubsystem_Result_ListsCannotBeChanged`.

**LintingSubsystem_RequestPaths_CannotBeChangedByCallerOrConsumer**: A request made from a list that the caller then
changes keeps its own copy of the paths, its list refuses changes through the collection interface, and the run lints
only the paths of the copy. This scenario is tested by
`LintingSubsystem_RequestPaths_CannotBeChangedByCallerOrConsumer`.

**LintingSubsystem_CanceledToken_ThrowsOperationCanceledException**: A token that is already canceled stops the run.
Cancellation between two files or during a read cannot be triggered at a deterministic moment from a test, so only
the already-canceled case is tested; the check of the token before each file and while a file is read is a design
and review item. This scenario is tested by `LintingSubsystem_CanceledToken_ThrowsOperationCanceledException`.

**LintingSubsystem_InvalidYaml_TokenRulesStillRunBeforeTheError**: A document without a start marker, with a trailing
space and an unclosed quote, reports the missing marker, the trailing space, and the syntax error, in line and column
order. This scenario is tested by `LintingSubsystem_InvalidYaml_TokenRulesStillRunBeforeTheError`.

**LintingSubsystem_FindingAtSyntaxPosition_IsReplacedBySyntaxProblem**: A text that starts with a closing bracket has
its syntax problem at 1:1, where `document-start` also reports; with that rule alone only the syntax problem remains,
and with `document-end` enabled too, which reports at the same position and comes first, only the finding of
`document-end` is dropped. This scenario is tested by
`LintingSubsystem_FindingAtSyntaxPosition_IsReplacedBySyntaxProblem`.

**LintingSubsystem_Directives_SuppressTokenRuleFindings**: Directives with a rule list, a disable-line, and a disable
without a list each suppress the finding of `document-start`, and a directive for another rule does not. This
scenario is tested by `LintingSubsystem_Directives_SuppressTokenRuleFindings`.

**LintingSubsystem_Directives_SuppressSpacingRuleFindings**: A disable-line directive suppresses a finding of `colons`
and one of `commas`, a disable and enable pair suppresses the finding of `hyphens` inside the range only, and a
directive for another rule does not suppress a finding of `colons`. This scenario is tested by
`LintingSubsystem_Directives_SuppressSpacingRuleFindings`.

**LintingSubsystem_Directives_SuppressFlowCollectionRuleFindings**: A disable-line directive suppresses a finding of
`braces`, a disable and enable pair suppresses a finding of `brackets` inside the range only, and a directive for
another rule does not suppress a finding of `braces`. This scenario is tested by
`LintingSubsystem_Directives_SuppressFlowCollectionRuleFindings`.

**LintingSubsystem_Directives_SuppressCommentRuleFindings**: A disable-line directive suppresses the findings of
`comments`, a disable and enable pair suppresses a finding of `comments-indentation` inside the range only, and a
directive for the other comment rule does not suppress a finding of `comments`. This scenario is tested by
`LintingSubsystem_Directives_SuppressCommentRuleFindings`.

**LintingSubsystem_Problems_AreMarkedFixableOnlyWhenARuleCanFixThem**: A trailing space is marked fixable, a forbidden
flow mapping and trailing spaces inside a block scalar are not, and no problem of a text with a syntax error is. This
scenario is tested by `LintingSubsystem_Problems_AreMarkedFixableOnlyWhenARuleCanFixThem`.

**LintingSubsystem_EncodedFile_EncodesBackToTheSameEncodingAndMark**: A file in each encoding with a byte order mark is
decoded and its text encoded again, which gives the bytes of the file. This scenario is tested by
`LintingSubsystem_EncodedFile_EncodesBackToTheSameEncodingAndMark`.

**LintingSubsystem_TextThatCannotBeEncoded_IsReportedNotThrown**: A text with an unpaired surrogate is not encoded: the
call reports a failure that names the encoding, returns no bytes, and does not throw. This scenario is tested by
`LintingSubsystem_TextThatCannotBeEncoded_IsReportedNotThrown`.

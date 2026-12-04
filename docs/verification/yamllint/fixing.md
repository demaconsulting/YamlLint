## Fixing

### Verification Approach

The `Fixing` subsystem is verified by integration tests in `FixingSubsystemTests.cs`. The tests call the public API
(`YamlFixer.FixText` and `YamlFixer.FixFilesAsync`) with real settings, the real rule catalog, the real rules, the real
engine, and real files in a temporary folder, so the rules, the loop, the guard that keeps the loaded data, and the
writing of files are proven to fit together. Every fix goes through the shared helper `FixSupport.FixChecked`, which
also checks what every fix has to satisfy: the data that the text loads to is unchanged under YAML 1.1 and YAML 1.2 (for
the unsafe fixes only the YAML 1.1 data and the declared difference) and fixing the fixed text again
changes nothing. The tests of the individual units are unit tests; the one test of the deliberate rewrites uses a rule
of its own (`FakeFixableRule`) with the engine, to run each relaxation and the unsafe fixes without a rule that rewrites
data. No mocking of
the file system is used.

### Test Environment

N/A - standard test environment. The tests that write files use a unique temporary folder per test
(`TempDirectory`), so they can run in parallel. The test of the permissions of a file and the test of a read-only
file apply to the systems that have the permission model they exercise and are skipped on the others.

### Acceptance Criteria

- All subsystem tests pass with zero failures.
- A document that breaks many rules of the default settings is fixed in one run into a document that lints clean with
  the same settings and loads to the same data; fixing the fixed text again changes nothing.
- A fix that would change the loaded data is refused and reported with its problem and a reason, the other fixes are
  applied, and the problem stays among the remaining problems.
- A text or a file that does not parse is not changed and reports its syntax problem.
- Files are written only when they changed, with their encoding, byte order mark, and line endings kept, and no
  temporary file is left; a dry run writes nothing, not even a time stamp, and reports the fixed text and its unified
  diff.
- `# yamllint` directives, including `disable-file`, rule settings, rule options, and the ignore patterns of a rule
  decide what is fixed.
- The pass limit is honored and reported; a file that does not exist is a failure while the other files are fixed; a
  canceled token stops the run before a file is changed; invalid options are reported together before anything is fixed.
- A problem that a lint run reports as fixable is fixed or refused by a fix run, and every other problem is still
  reported; the remaining problems equal what a lint of the fixed file reports.
- The lists of a result cannot be changed by the caller.
- A rule with unsafe fixes that declares a data relaxation may reorder keys or rewrite a value while keeping its YAML
  1.1
  value, but only in its own fixes and only when the unsafe fixes are enabled; the removal of an entry and any other
  change of the data are refused.

### Test Scenarios

**FixingSubsystem_MessyDocument_IsFixedToCleanDocumentWithSameData**: A document with trailing spaces, spacing problems,
comments, blank lines, a mixed line ending, long lines, and a missing start marker and final line feed is fixed with the
default settings. The fixed text lints clean, loads to the same data, has no refused fix, and ends with a line feed.
This scenario is tested by `FixingSubsystem_MessyDocument_IsFixedToCleanDocumentWithSameData`.

**FixingSubsystem_MessyDocument_EveryAppliedFixIsOfAReportedRule**: Every applied fix of the messy document names a rule
that reported a problem, and the passes count up from one. This scenario is tested by
`FixingSubsystem_MessyDocument_EveryAppliedFixIsOfAReportedRule`.

**FixingSubsystem_FixTwice_SecondRunIsNoOp**: Fixing the fixed text again makes no pass and changes nothing. This
scenario is tested by `FixingSubsystem_FixTwice_SecondRunIsNoOp`.

**FixingSubsystem_FixThatChangesData_IsRefusedAndOthersAreApplied**: A text of two documents with a trailing space, and
a setting that forbids the document start marker, is fixed. The space is fixed, the marker that separates the documents
stays, and the refusal is listed with its rule, position, and reason and remains a problem. This scenario is tested by
`FixingSubsystem_FixThatChangesData_IsRefusedAndOthersAreApplied`.

**FixingSubsystem_LongLineFixThatWouldAddAProblem_IsRefusedWithTheRule**: A flow sequence that is too long is fixed with
the line-length rule at 120 and the indentation rule. The break after a comma would add an indentation problem, so the
line is left as it was and the refusal names the indentation rule. This scenario is tested by
`FixingSubsystem_LongLineFixThatWouldAddAProblem_IsRefusedWithTheRule`.

**FixingSubsystem_RuleRelaxations_AllowOnlyWhatTheRuleDeclares**: A rule that rewrites a whole text is run with the
engine, with the unsafe fixes enabled, and with different relaxations. The reordering of keys is applied with the key
order relaxation and refused without it, the rewrite of a value that keeps its YAML 1.1 value is applied with the YAML
1.2 values relaxation, the removal of an entry (the first or the last of a repeated key) and a change of a value are
refused. This scenario is tested by
`FixingSubsystem_RuleRelaxations_AllowOnlyWhatTheRuleDeclares`.

**FixingSubsystem_SyntaxErrorText_IsNotModified**: A text with an unclosed flow sequence and many problems comes back
unchanged, with no pass, and its syntax problem and the other problems are not fixable. This scenario is tested by
`FixingSubsystem_SyntaxErrorText_IsNotModified`.

**FixingSubsystem_EdgeInputs_NeverThrowAndNeverBreakTheText**: The same texts as for the linter are fixed with every
rule enabled; no text throws, a text that does not parse comes back unchanged, and a text that parses still parses. This
scenario is tested by `FixingSubsystem_EdgeInputs_NeverThrowAndNeverBreakTheText`.

**FixingSubsystem_TagThatIsNotAUri_IsNotModifiedAndReported**: A text with a verbatim tag that is not a valid URI comes
back unchanged with its syntax problem. This scenario is tested by
`FixingSubsystem_TagThatIsNotAUri_IsNotModifiedAndReported`.
**FixingSubsystem_SyntaxErrorFile_IsNotModified**: A file that does not parse next to a file that can be fixed is not
written and reports its syntax problem, while the other file is written. This scenario is tested by
`FixingSubsystem_SyntaxErrorFile_IsNotModified`.

**FixingSubsystem_Files_AreWrittenOnlyWhenChangedAndKeepEncodingAndLineEndings**: A UTF-16 file with CRLF endings, a
UTF-8 file with a mark that needs nothing, and a plain file are fixed. The first and third are written byte for byte as
they should be, the clean file keeps its content and its time stamp, no other file is in the folder, and the counts of
the result are right. This scenario is tested by
`FixingSubsystem_Files_AreWrittenOnlyWhenChangedAndKeepEncodingAndLineEndings`.

**FixingSubsystem_DryRun_WritesNothingAndReportsFixedTextAndDiff**: A file with a problem and an old time stamp is fixed
with a request that does not write. The file and its time stamp are unchanged, the folder holds no other file, and the
result has the fixed text, the count of changed files, and the exact unified diff. This scenario is tested by
`FixingSubsystem_DryRun_WritesNothingAndReportsFixedTextAndDiff`.

**FixingSubsystem_Directives_DisableTheFixOfTheDisabledRule**: Problems of two rules, each disabled once by a directive
and once not, are fixed only where no directive disables the rule. This scenario is tested by
`FixingSubsystem_Directives_DisableTheFixOfTheDisabledRule`.

**FixingSubsystem_DisableFileDirective_LeavesFileAlone**: A file whose first line is `# yamllint disable-file` is left
alone although it has a syntax error and many problems, and nothing is reported. This scenario is tested by
`FixingSubsystem_DisableFileDirective_LeavesFileAlone`.

**FixingSubsystem_RuleSettingsAndIgnorePatterns_SelectWhatIsFixed**: A text with a trailing space and a wide gap after a
colon is fixed with settings that enable only the colons rule with different limits, and with settings whose colons rule
ignores one path. A rule that is not enabled does not fix, the limit decides the gap, and the ignore pattern skips that
rule for that path only. This scenario is tested by `FixingSubsystem_RuleSettingsAndIgnorePatterns_SelectWhatIsFixed`.

**FixingSubsystem_PassLimit_IsHonored**: A document that needs two passes is fixed with limits 1, 2, and 10. With one
pass the limit is reported and the problem that the second pass would fix is left; with more the run finishes. This
scenario is tested by `FixingSubsystem_PassLimit_IsHonored`.

**FixingSubsystem_FixableFlag_IsTrueExactlyForProblemsThatAreFixed**: For many texts the problems that a lint run marks
fixable are fixed or refused by a fix run and the others remain, with the settings that forbid flow collections and
without. This scenario is tested by `FixingSubsystem_FixableFlag_IsTrueExactlyForProblemsThatAreFixed`.

**FixingSubsystem_FixableFlag_DistinguishesFixableFromUnfixableProblems**: A forbidden flow mapping, a trailing space,
and trailing spaces inside a block scalar give one fixable problem and two that are not. This scenario is tested by
`FixingSubsystem_FixableFlag_DistinguishesFixableFromUnfixableProblems`.

**FixingSubsystem_RemainingProblems_AreWhatALintOfTheWrittenFileReports**: After the fix of a file with a fixable
problem and one that cannot be fixed, the remaining problems equal the problems that a lint of the written file reports,
with the same level and flag. This scenario is tested by
`FixingSubsystem_RemainingProblems_AreWhatALintOfTheWrittenFileReports`.

**FixingSubsystem_MissingPath_IsFailureAndOtherFilesAreFixed**: A path that does not exist is a failure of the result
and the file after it is fixed. This scenario is tested by `FixingSubsystem_MissingPath_IsFailureAndOtherFilesAreFixed`.

**FixingSubsystem_CanceledToken_ThrowsOperationCanceledException**: A token that is canceled before the call stops the
run and the file is as it was. This scenario is tested by
`FixingSubsystem_CanceledToken_ThrowsOperationCanceledException`.

**FixingSubsystem_InvalidRuleOptions_AreReportedBeforeAnyFileIsChanged**: Settings with two invalid options make the
fixing of a text and of files throw an `ArgumentException` whose message names every rule and option, from the call.
This scenario is tested by `FixingSubsystem_InvalidRuleOptions_AreReportedBeforeAnyFileIsChanged`.

**FixingSubsystem_Result_ListsCannotBeChanged**: A result and its files, and the paths of its request, cannot be changed
through the lists that the caller gave or through casts of the lists that the result exposes. This scenario is tested by
`FixingSubsystem_Result_ListsCannotBeChanged`.

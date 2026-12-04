# YamlLint

## Verification Approach

System-level verification combines four kinds of evidence. Requirement evidence comes from package
inspection, assembly inspection, and functional tests of the public API; the project configuration check is a
design-constraint guard that is not linked to a requirement:

- **Package inspection**: after packing the library, the build pipeline runs FileAssert
  (`.fileassert.yaml`, tag `packages`) against the real `DemaConsulting.YamlLint.<version>.nupkg`
  and its `.snupkg`. The checks assert the package id, the `lib/net10.0` and `lib/net11.0` assemblies and XML
  documentation, and the publisher, license, README, and icon metadata, and (through the ApiMark OTS assertion,
  `ApiMark_NuGetPackageContainsDocs`, selected by the same `packages` tag) the Markdown API reference in the `api/`
  folder. This is the evidence for the NuGet package requirements, because it inspects the artifact that is actually
  published.
  The library package id is a prefix of the tool package id, so the build asserts the library
  package after packing only the library and before packing the tool.
- **Project configuration** *(guard, not requirement evidence)*: FileAssert (tag `library-project`)
  checks that the library project file enables `IsAotCompatible` and `TreatWarningsAsErrors`,
  guarding the Trimming and Native AOT design constraint described in the system design.
- **Assembly inspection**: unit-test-style checks in `YamlLintTests.cs` load the compiled
  `DemaConsulting.YamlLint` assembly by name and inspect its identity, metadata, target framework,
  trim-compatibility marker, and referenced assemblies through reflection. No mocking is used.
- **Functional tests of the public API**: further tests in `YamlLintTests.cs` use the library the way an embedding
  application does, through public types only: they load configuration files and text, build settings in code,
  select and lint files in a temporary folder, lint texts, and check the problems, failures, counts, and
  exceptions that come back. They run the real subsystems and the real YamlDotNet; nothing is mocked. Each system
  requirement for functionality is linked to at least one such test; the details are verified by the subsystem and
  unit tests that the requirements trace to. The tests use only interfaces of the public API (read-only collections
  and records), so they do not depend on the concrete collection types that the library returns.

The trim and AOT analyzers run on every build with warnings treated as errors, so any trim- or
AOT-unsafe construct fails the build; the assembly-level test confirms the resulting assembly
carries the trim-compatibility marker. These checks verify analyzer configuration only and are not
linked to a requirement, because Native AOT support is a design constraint in this release and no
Native AOT consumer is published or run.

Correctness against Python yamllint and of the fixer is verified at development time by the corpus verifier
`tools/YamlLint.Verify`, a non-shipping development tool that is not part of this system; see the verification
introduction.

## Test Environment

Package and project checks run in the build job on Windows, Linux, and macOS, against the package
produced by `dotnet pack` in that job; FileAssert is the only tool required. Assembly and functional tests run
under xUnit on .NET 10.0 and .NET 11.0 on the same platforms. The test project references the
library project, so the library assembly is present beside the test assembly. The functional tests use a unique
temporary folder for each test. No services or special configuration are required.

## Acceptance Criteria

- All FileAssert package and project checks pass on every build.
- The library package contains exactly one `net10.0` and one `net11.0` assembly, each with its XML
  documentation, and its nuspec names the package `DemaConsulting.YamlLint` with the publisher, MIT
  license, README, and icon metadata.
- A symbols package is produced alongside the library package.
- The package contains the Markdown API reference: an `api/api.md` that names the `Linting` namespace, one page per
  namespace, and at least 50 pages in all.
- The library project enables `IsAotCompatible` and `TreatWarningsAsErrors` (design-constraint
  guard).
- All system-level tests pass on every supported platform with zero failures.
- The platform requirements are evidenced per platform (Windows, Linux, macOS) and per runtime (.NET 10, .NET 11)
  by the assembly-load test and the line-rule and directory linting tests passing there.
- The library assembly name equals the NuGet package name.
- The product and company metadata identify the package and DEMA Consulting.
- The assembly targets the .NET runtime it runs on (.NET 10 and .NET 11).
- The assembly declares itself trimmable.
- The assembly does not reference the tool assembly.
- A configuration file loads into settings with its preset, level, and options; an invalid configuration reports
  every error with its position.
- Inline configuration data (a preset name or YAML text) loads into settings, and invalid inline data reports
  positioned errors.
- The resolver uses an explicit file over explicit data, explicit data over the nearest file (found in a parent
  folder, with that folder as the settings root), and reports errors of invalid data under the source name
  `<config-data>`.
- Settings built in code control which rules run and at which level.
- Settings shared by 16 threads give every one of 200 concurrent runs the problems of a sequential run.
- Linting a directory selects the YAML files, including those in hidden folders, and honors the ignore patterns.
- All 23 implemented rules report through the public API (the five line rules, and the rules for document markers,
  spacing, indentation, flow collections, comments, the values of scalars, anchors, keys, and quoted strings, each with
  its own system test); invalid YAML is a `syntax`
  problem with a position; directive comments suppress problems; levels and disabled rules are honored.
- A file with a syntax error and a line-rule violation reports both problems.
- A first-line `disable-file` directive suppresses the problems of the rules; this system test does not assert
  how syntax problems are treated.
- The ignore patterns of one rule skip the files that they name for that rule only.
- Each of the five line rules and the `syntax` check reports the message of yamllint at its line and column, at the
  level `error`.
- Each problem carries file, line, column, level, rule, and message, in a deterministic order, and a repeated run
  gives the same problems.
- A missing path and a file that is not text are failures and the other files are still linted.
- A canceled token stops linting.
- A text with problems of several rules is fixed into a text that lints clean with the same settings; values that YAML
  1.1 reads as a boolean or an octal number, quoted values, anchors and aliases, and block scalar content stay as they
  are. A default fixing run fixes formatting only: a truthy word, an octal number, and the order of keys stay as they
  are and are reported as fixable only with the unsafe fixes, a repeated key stays and is reported as not fixable, and
  with the unsafe fixes the values are rewritten and the keys sorted while both entries of the repeated key stay.
- A fix that would change the data is refused and reported with a reason while the other fixes are applied; a file that
  does not parse is not modified and reports its syntax problem.
- Fixed files keep their encoding, byte order mark, and line endings, only the files that changed are written, and a dry
  run writes nothing and reports the fixed text and its unified diff.
- The rule settings, the directive comments, and the ignore patterns of a rule decide what is fixed.
- A lint run says for each problem whether it is fixable, whether only the unsafe fixes fix it, or whether it is not
  fixable, and the problems that remain after a fix are those that a lint
  of the fixed text reports.
- A missing path is a failure of a fix run while the other files are fixed, and a canceled token stops fixing.

## Test Scenarios

**YamlLint_Package_Packed_ContainsLibraryAssemblies**: FileAssert inspects the produced library
package and finds exactly one `lib/net10.0/DemaConsulting.YamlLint.dll` and one
`lib/net11.0/DemaConsulting.YamlLint.dll` (and no other framework folder), their XML documentation
files, and the companion `.snupkg`. This scenario is tested by
`YamlLint_Package_Packed_ContainsLibraryAssemblies`.

**ApiMark_NuGetPackageContainsDocs**: FileAssert inspects the produced library package and finds the API index
`api/api.md`, one page for each namespace, and at least 50 pages under `api/`. This scenario is tested by
`ApiMark_NuGetPackageContainsDocs`, which is selected by the same `packages` tag and also serves as the evidence
for the ApiMark OTS requirement.

**YamlLint_Package_Packed_HasPackageMetadata**: FileAssert inspects the nuspec inside the produced
library package and finds the id `DemaConsulting.YamlLint`, the author, the MIT license expression,
and the README and icon references, with `README.md` and `Icon.png` present in the package. This
scenario is tested by `YamlLint_Package_Packed_HasPackageMetadata`.

**YamlLint_Project_Configured_EnablesTrimAotAnalyzersAsErrors**: FileAssert inspects the library
project file and finds `IsAotCompatible` and `TreatWarningsAsErrors` both set to `true`. This is a
design-constraint guard and is not linked to a requirement. This scenario is tested by
`YamlLint_Project_Configured_EnablesTrimAotAnalyzersAsErrors`.

**YamlLint_Assembly_Loaded_HasPackageName**: The library assembly is loaded by name and its simple
name is `DemaConsulting.YamlLint`. This scenario also serves as the per-platform evidence that the
library builds and runs on Windows, Linux, and macOS. This scenario is tested by
`YamlLint_Assembly_Loaded_HasPackageName`.

**YamlLint_Assembly_Loaded_HasPackageMetadata**: The loaded assembly's product metadata is
`DemaConsulting.YamlLint` and its company metadata is `DEMA Consulting`. This scenario is tested by
`YamlLint_Assembly_Loaded_HasPackageMetadata`.

**YamlLint_Assembly_Loaded_TargetsRunningRuntime**: The loaded assembly's target framework attribute
names the major .NET version the test runs on. Run under each target framework of the test project,
it proves the library supports the .NET 10 and .NET 11 runtimes. This scenario is tested by
`YamlLint_Assembly_Loaded_TargetsRunningRuntime`.

**YamlLint_Assembly_Loaded_IsMarkedTrimCompatible**: The loaded assembly carries the `IsTrimmable`
assembly metadata set to `True`, guarding the Trimming and Native AOT design constraint: the marker
is emitted only when the project enables `IsAotCompatible`. This is not linked to a requirement.
This scenario is tested by `YamlLint_Assembly_Loaded_IsMarkedTrimCompatible`.

**YamlLint_Assembly_Loaded_DoesNotReferenceTool**: The loaded assembly's referenced-assembly list
does not include `DemaConsulting.YamlLint.Tool`, proving the library is usable without the tool
and that the dependency direction (tool depends on library) is not inverted. This scenario is
tested by `YamlLint_Assembly_Loaded_DoesNotReferenceTool`.

**YamlLint_Configuration_YamllintFile_LoadsSettings**: A configuration file that extends the default configuration,
changes the level and maximum of `line-length`, and disables `empty-lines` is loaded; the settings hold the changed
and the inherited rules. This scenario is tested by `YamlLint_Configuration_YamllintFile_LoadsSettings`.

**YamlLint_Configuration_InvalidFile_ReportsPositionedErrors**: A configuration with an unknown rule and an invalid
option value reports two errors, each with the file, line, and column, and no settings. This scenario is tested by
`YamlLint_Configuration_InvalidFile_ReportsPositionedErrors`.

**YamlLint_Settings_BuiltInCode_ControlLinting**: Settings built in code that enable only `trailing-spaces` as a
warning make a text with a trailing space and a long line report only the warning. This scenario is tested by
`YamlLint_Settings_BuiltInCode_ControlLinting`.

**YamlLint_Configuration_InlineData_LoadsPresetAndTextOrReportsErrors**: The preset name `relaxed`, a YAML text that
extends `default` and sets `max: 20` for `line-length`, and a YAML text with an unknown rule are loaded as inline
data; the first two give settings, the third gives positioned errors and no settings. This scenario is tested by
`YamlLint_Configuration_InlineData_LoadsPresetAndTextOrReportsErrors`.

**YamlLint_Configuration_Resolver_AppliesPrecedence**: A folder holds a `.yamllint.yaml` that disables
`trailing-spaces` and an explicit file that sets `max: 10`. Resolving from a nested folder gives the parent's file
and settings root; adding the data `relaxed` gives the preset and no file; adding an explicit file as well gives that
file; invalid data reports errors named `<config-data>`. This scenario is tested by
`YamlLint_Configuration_Resolver_AppliesPrecedence`.

**YamlLint_Lint_SharedSettings_ConcurrentUse_GivesIdenticalResults**: One settings instance is used to lint the same
text 200 times from up to 16 threads; every result equals the sequential result, which holds problems. This scenario
is tested by `YamlLint_Lint_SharedSettings_ConcurrentUse_GivesIdenticalResults`.

**YamlLint_Lint_Directory_SelectsYamlFilesAndHonorsIgnore**: A working directory with a YAML file, a workflow in a
hidden folder, an ignored folder, and a text file is linted; the first two give problems and the others do not. This
scenario is tested by `YamlLint_Lint_Directory_SelectsYamlFilesAndHonorsIgnore`.

**YamlLint_Lint_LineRuleViolations_ReportsProblems**: A text that violates all five line rules gives a
problem of each. This scenario is tested by `YamlLint_Lint_LineRuleViolations_ReportsProblems`.

**YamlLint_Lint_InvalidYaml_ReportsSyntaxProblem**: A mapping with a wrongly indented key gives one error-level
`syntax` problem at line 3, column 2. This scenario is tested by `YamlLint_Lint_InvalidYaml_ReportsSyntaxProblem`.

**YamlLint_Lint_TextThatYamllintRejects_ReportsSyntaxProblem**: A tab after a flow sequence and a bare document after a
document end marker, the two texts of the bug report, each give the error-level `syntax` problem at the position that
yamllint reports (line 1, column 6, and line 4, column 1). This scenario is tested by
`YamlLint_Lint_TextThatYamllintRejects_ReportsSyntaxProblem`.

**YamlLint_Lint_SyntaxErrorAndLineRule_ReportsBoth**: A wrongly indented key on a line with a trailing space gives the
`syntax` problem at line 3, column 2 and the `trailing-spaces` problem at line 3, column 6, in that order. This
scenario is tested by `YamlLint_Lint_SyntaxErrorAndLineRule_ReportsBoth`.

**YamlLint_Lint_EachRule_ReportsMessageAndLocation**: One text per rule is linted with the default settings; each
gives exactly one error-level problem with the full yamllint message at the yamllint position (`trailing spaces` at
2:5, `line too long (84 > 80 characters)` at 2:81, `no new line character at the end of file` at 2:5,
`wrong new line character: expected \n` at 1:5, `too many blank lines (3 > 2)` at 4:1), and the syntax text gives a
`syntax` problem at 3:2 with a message. This scenario is tested by `YamlLint_Lint_EachRule_ReportsMessageAndLocation`.

**YamlLint_Lint_TokenRuleViolations_ReportsProblems**: A first document without a start marker followed by a second one
is linted with the marker rules required, and a text with both markers is linted with them forbidden; each reports its
message at the position of yamllint. This scenario is tested by `YamlLint_Lint_TokenRuleViolations_ReportsProblems`.

**YamlLint_Lint_IndentationRuleViolations_ReportsProblems**: A nested key that is indented one space too far is linted
with the default settings and with settings that set four spaces and the level of a warning; the findings have the
message and position of yamllint and the level of the settings. This scenario is tested by
`YamlLint_Lint_IndentationRuleViolations_ReportsProblems`.

**YamlLint_Lint_IndentationRulePresets_FollowTheirDefinition**: A document in which no sequence under a key is indented
gives two errors with the default settings, which require indented sequences, and nothing with the relaxed settings,
whose first sequence decides. This scenario is tested by `YamlLint_Lint_IndentationRulePresets_FollowTheirDefinition`.

**YamlLint_Lint_TokenRulePresets_FollowTheirDefinition**: The default settings require the start marker as a warning and
leave the end marker off, and the relaxed settings leave both off. This scenario is tested by
`YamlLint_Lint_TokenRulePresets_FollowTheirDefinition`.

**YamlLint_Lint_SpacingRuleViolations_ReportsProblems**: Spaces around colons, commas, and hyphens are reported with the
message and position of yamllint, at the level of the default settings. This scenario is tested by
`YamlLint_Lint_SpacingRuleViolations_ReportsProblems`.

**YamlLint_Lint_SpacingRulePresets_FollowTheirDefinition**: The default settings report the spacing rules as errors with
the default limits, and the relaxed settings as warnings with the same limits. This scenario is tested by
`YamlLint_Lint_SpacingRulePresets_FollowTheirDefinition`.

**YamlLint_Lint_FlowCollectionViolations_ReportsProblems**: Spaces inside braces and brackets, and a forbidden flow
sequence, are reported with the message and position of yamllint. This scenario is tested by
`YamlLint_Lint_FlowCollectionViolations_ReportsProblems`.

**YamlLint_Lint_FlowCollectionPresets_FollowTheirDefinition**: The default settings allow no space inside braces and
brackets, and the relaxed settings allow one and report the violation as a warning. This scenario is tested by
`YamlLint_Lint_FlowCollectionPresets_FollowTheirDefinition`.

**YamlLint_Lint_CommentRuleViolations_ReportsProblems**: A close comment without a starting space and a comment that is
indented like neither entry are reported with the message and position of yamllint, and the options change what is
reported. This scenario is tested by `YamlLint_Lint_CommentRuleViolations_ReportsProblems`.

**YamlLint_Lint_CommentRulePresets_FollowTheirDefinition**: The default settings report the comment rules as warnings,
and the relaxed settings do not check comments. This scenario is tested by
`YamlLint_Lint_CommentRulePresets_FollowTheirDefinition`.

**YamlLint_Lint_ValueRuleViolations_ReportsProblems**: A document with a truthy word, an octal number, an infinite
value, and an empty value is linted with the default settings plus the three rules that the default settings leave off;
the four problems are reported with the message and position of yamllint, the truthy problem as a warning and the others
as errors; the truthy and octal problems are marked fixable only with the unsafe fixes, and the other two are as before.
This scenario is tested by `YamlLint_Lint_ValueRuleViolations_ReportsProblems`.

**YamlLint_Lint_ValueRulePresets_FollowTheirDefinition**: The default settings report truthy words as warnings and leave
the octal, float, and empty values rules off, and the relaxed settings leave all four off. This scenario is tested by
`YamlLint_Lint_ValueRulePresets_FollowTheirDefinition`.

**YamlLint_Lint_KeyAndStringRuleViolations_ReportsProblems**: A document with an alias that no anchor declares, a
repeated key, a key out of order, and a plain string is linted with the default settings, which report the alias and the
repeated key as errors, and with settings that turn on the key order and the quoted strings, which add the other two;
each is reported with the message and position of yamllint; the repeated key is not fixable, not even with the unsafe
fixes, and the key order problem is marked fixable only with the unsafe fixes. This scenario is tested by
`YamlLint_Lint_KeyAndStringRuleViolations_ReportsProblems`.

**YamlLint_Lint_KeyAndStringRulePresets_FollowTheirDefinition**: The default and the relaxed settings report the alias
and the repeated key as errors and do not check the key order or the quoted strings. This scenario is tested by
`YamlLint_Lint_KeyAndStringRulePresets_FollowTheirDefinition`.

**YamlLint_Lint_TokenRulesOnInvalidYaml_ReportsSyntaxAndEarlierProblems**: A document without a start marker whose last
line has a quoted scalar that is never closed gives the missing-marker warning before the error and the `syntax`
problem, in order. This scenario is tested by `YamlLint_Lint_TokenRulesOnInvalidYaml_ReportsSyntaxAndEarlierProblems`.

**YamlLint_Lint_TokenRulesAndDirectives_SuppressProblems**: Three documents that lack the start marker, each with a
directive that covers its first line, report nothing, and a directive for another rule does not suppress the problem.
This scenario is tested by `YamlLint_Lint_TokenRulesAndDirectives_SuppressProblems`.

**YamlLint_Lint_DirectiveComments_SuppressProblems**: A disable-line comment, a disabled range, and a trailing
disable-line comment suppress their trailing spaces and the uncovered line is reported. This scenario is tested by
`YamlLint_Lint_DirectiveComments_SuppressProblems`.

**YamlLint_Lint_DisableFileDirective_SuppressesRuleProblems**: A text with a trailing space and a long line reports
problems; the same text with `# yamllint disable-file` as its first line reports none. This scenario is tested by
`YamlLint_Lint_DisableFileDirective_SuppressesRuleProblems`.

**YamlLint_Lint_DisableFileDirective_SkipsSyntaxCheck**: A text with a wrongly indented key reports one `syntax`
problem; the same text with `# yamllint disable-file` as its first line reports nothing, so the syntax check is skipped
too. This scenario is tested by `YamlLint_Lint_DisableFileDirective_SkipsSyntaxCheck`.

**YamlLint_Lint_RuleIgnorePatterns_SkipNamedFilesForThatRule**: Two files with a trailing space are linted with
`trailing-spaces` ignoring one of them; both files are checked and only the other reports. This scenario is tested by
`YamlLint_Lint_RuleIgnorePatterns_SkipNamedFilesForThatRule`.

**YamlLint_Lint_RuleLevelsAndDisable_AreHonored**: Under the relaxed preset with `trailing-spaces` disabled, only the
long line is reported, as a warning. This scenario is tested by `YamlLint_Lint_RuleLevelsAndDisable_AreHonored`.

**YamlLint_Lint_Problem_CarriesLocationLevelRuleAndMessage**: Two problems on one line carry the display path,
position, level, rule, and message, in the same order in two runs. This scenario is tested by
`YamlLint_Lint_Problem_CarriesLocationLevelRuleAndMessage`.

**YamlLint_LintFiles_MissingAndInvalidFiles_ReportFailures**: A missing path and a file with invalid bytes are
failures with messages, and the third file is linted and counted. This scenario is tested by
`YamlLint_LintFiles_MissingAndInvalidFiles_ReportFailures`.

**YamlLint_LintFiles_CanceledToken_ThrowsOperationCanceled**: A token that is already canceled stops the run. This
scenario is tested by `YamlLint_LintFiles_CanceledToken_ThrowsOperationCanceled`.

**YamlLint_Fix_ProblemsOfSeveralRules_AreFixedAndLintClean**: A text with trailing spaces, spacing problems, blank
lines, a long comment, a missing start marker, and a missing final line feed is fixed with the default settings; the
result lints clean, nothing is refused, and nothing remains. This scenario is tested by
`YamlLint_Fix_ProblemsOfSeveralRules_AreFixedAndLintClean`.

**YamlLint_Fix_ValueKeyAndQuoteProblems_AreFixedSafelyAndWithUnsafeFixes**: A text with a truthy word, an octal number,
an empty value, a repeated key, repeated anchors with an alias, keys out of order, and an unquoted string is fixed with
the settings that switch those checks on, by default and with the unsafe fixes. The default run fixes the empty value,
renames the later anchor with its alias, and quotes the string, leaves the truthy word, the octal number, the order of
the keys, and the repeated key, and refuses nothing. The run with the unsafe fixes also rewrites the values and sorts
the keys, keeps both entries of the repeated key, and leaves only that problem, not fixable. This scenario is tested by
`YamlLint_Fix_ValueKeyAndQuoteProblems_AreFixedSafelyAndWithUnsafeFixes`.

**YamlLint_Fix_ValuesAndStructure_AreKeptAsTheyAre**: A document with `yes`, `010`, a quoted `'010'`, an anchor and its
alias, and a block scalar with a trailing space is fixed; the spacing is fixed, the values, the anchor, and the alias
are not changed, and the block scalar is rewritten as a double-quoted scalar that keeps its value, trailing space
included, so no problem remains. This scenario is tested by
`YamlLint_Fix_ValuesAndStructure_AreKeptAsTheyAre`.

**YamlLint_Fix_ChangeOfData_IsRefusedAndReported**: With settings that forbid the marker that separates two documents,
the trailing space is fixed, the marker stays, and the refusal is reported with its reason. This scenario is tested by
`YamlLint_Fix_ChangeOfData_IsRefusedAndReported`.

**YamlLint_Fix_LongLineFixThatWouldAddAProblem_IsRefusedAndReported**: A flow sequence that is too long, whose break
after a comma would be indented less than the indentation rule of the default settings expects, is left as it was and
reported with a reason that names the indentation rule. This scenario is tested by
`YamlLint_Fix_LongLineFixThatWouldAddAProblem_IsRefusedAndReported`.

**YamlLint_Fix_LongLines_KeepHowValuesAreWrittenAndAreReportedWithAReason**: With a limit of 60, a long plain value is
broken at a single space, while a literal script line and a SHA-pinned action with its version comment are left as they
were and reported with reasons. This scenario is tested by
`YamlLint_Fix_LongLines_KeepHowValuesAreWrittenAndAreReportedWithAReason`.

**YamlLint_Fix_FileThatDoesNotParse_IsNotModifiedAndReported**: A file with an unclosed flow sequence is as it was after
the run and reports its syntax problem. This scenario is tested by
`YamlLint_Fix_FileThatDoesNotParse_IsNotModifiedAndReported`.

**YamlLint_Fix_FileThatYamllintRejects_IsNotModifiedAndReported**: A file with a tab after a value and a trailing space,
and a file with a bare document after a document end marker and a trailing space, are as they were after the run and
report their syntax problem. This scenario is tested by `YamlLint_Fix_FileThatYamllintRejects_IsNotModifiedAndReported`.

**YamlLint_LintAndFix_EdgeInputs_NeverThrow**: Every written edge case (the tricky and malformed texts that crashed or
confused a YAML reader before) is linted and fixed through the public API with every rule enabled; nothing throws. This
scenario is tested by `YamlLint_LintAndFix_EdgeInputs_NeverThrow`.
**YamlLint_Fix_Files_KeepEncodingByteOrderMarkAndLineEndings**: A UTF-16 file with a byte order mark and carriage return
and line feed endings is fixed and written with the same encoding, mark, and endings. This scenario is tested by
`YamlLint_Fix_Files_KeepEncodingByteOrderMarkAndLineEndings`.

**YamlLint_Fix_Files_AreWrittenOnlyWhenChanged**: A clean file keeps its time stamp, the other file is written, and the
result counts both. This scenario is tested by `YamlLint_Fix_Files_AreWrittenOnlyWhenChanged`.

**YamlLint_Fix_RuleSettingsDirectivesAndIgnorePatterns_AreHonored**: A rule that is not enabled, a line that a directive
names, and a path that the ignore patterns of a rule match are not fixed. This scenario is tested by
`YamlLint_Fix_RuleSettingsDirectivesAndIgnorePatterns_AreHonored`.

**YamlLint_Lint_Problems_ReportWhetherTheyAreFixable**: A trailing space is fixable; a forbidden flow mapping and
trailing spaces inside a block scalar are not; no problem of a text that does not parse is. This scenario is tested by
`YamlLint_Lint_Problems_ReportWhetherTheyAreFixable`.

**YamlLint_Fix_RemainingProblems_AreThoseOfTheFixedText**: The remaining problems of a fix equal the problems of a lint
of the fixed text, with their levels, and the result counts them by level. This scenario is tested by
`YamlLint_Fix_RemainingProblems_AreThoseOfTheFixedText`.

**YamlLint_Fix_DryRun_WritesNothingAndReportsTheFix**: A request that does not write leaves the file as it is and
reports the fixed text and its unified diff. This scenario is tested by
`YamlLint_Fix_DryRun_WritesNothingAndReportsTheFix`.

**YamlLint_FixFiles_MissingPath_IsFailureAndOthersAreFixed**: A missing path is a failure and the file after it is
fixed. This scenario is tested by `YamlLint_FixFiles_MissingPath_IsFailureAndOthersAreFixed`.

**YamlLint_FixFiles_CanceledToken_ThrowsOperationCanceled**: A token that is already canceled stops fixing. This
scenario is tested by `YamlLint_FixFiles_CanceledToken_ThrowsOperationCanceled`.

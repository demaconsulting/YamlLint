# YamlLint

## Verification Approach

System-level verification combines four kinds of evidence. Requirement evidence comes from package
inspection, assembly inspection, and functional tests of the public API; the project configuration check is a
design-constraint guard that is not linked to a requirement:

- **Package inspection**: after packing the library, the build pipeline runs FileAssert
  (`.fileassert.yaml`, tag `packages`) against the real `DemaConsulting.YamlLint.<version>.nupkg`
  and its `.snupkg`. The checks assert the package id, the `lib/net10.0` and `lib/net11.0` assemblies and XML
  documentation, and the publisher, license, README, and icon metadata. This is the evidence for
  the NuGet package requirement, because it inspects the artifact that is actually published.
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
  requirement for functionality is verified by one such test; the details are verified by the subsystem and unit
  tests that the requirements trace to.

The trim and AOT analyzers run on every build with warnings treated as errors, so any trim- or
AOT-unsafe construct fails the build; the assembly-level test confirms the resulting assembly
carries the trim-compatibility marker. These checks verify analyzer configuration only and are not
linked to a requirement, because Native AOT support is a design constraint in this release and no
Native AOT consumer is published or run.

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
- The library project enables `IsAotCompatible` and `TreatWarningsAsErrors` (design-constraint
  guard).
- All system-level tests pass on every supported platform with zero failures.
- The library assembly name equals the NuGet package name.
- The product and company metadata identify the package and DEMA Consulting.
- The assembly targets the .NET runtime it runs on (.NET 10 and .NET 11).
- The assembly declares itself trimmable.
- The assembly does not reference the tool assembly.
- A configuration file loads into settings with its preset, level, and options; an invalid configuration reports
  every error with its position.
- Settings built in code control which rules run and at which level.
- Linting a directory selects the YAML files, including those in hidden folders, and honors the ignore patterns.
- All five implemented rules report through the public API; invalid YAML is a `syntax` problem with a position;
  directive comments suppress problems; levels and disabled rules are honored.
- Each problem carries file, line, column, level, rule, and message, in a deterministic order, and a repeated run
  gives the same problems.
- A missing path and a file that is not text are failures and the other files are still linted.
- A canceled token stops linting.

## Test Scenarios

**YamlLint_Package_Packed_ContainsLibraryAssemblies**: FileAssert inspects the produced library
package and finds exactly one `lib/net10.0/DemaConsulting.YamlLint.dll` and one
`lib/net11.0/DemaConsulting.YamlLint.dll` (and no other framework folder), their XML documentation
files, and the companion `.snupkg`. This scenario is tested by
`YamlLint_Package_Packed_ContainsLibraryAssemblies`.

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

**YamlLint_Lint_Directory_SelectsYamlFilesAndHonorsIgnore**: A working directory with a YAML file, a workflow in a
hidden folder, an ignored folder, and a text file is linted; the first two give problems and the others do not. This
scenario is tested by `YamlLint_Lint_Directory_SelectsYamlFilesAndHonorsIgnore`.

**YamlLint_Lint_LineRuleViolations_ReportsProblems**: A text that violates all five implemented rules gives a
problem of each. This scenario is tested by `YamlLint_Lint_LineRuleViolations_ReportsProblems`.

**YamlLint_Lint_InvalidYaml_ReportsSyntaxProblem**: A mapping with a wrongly indented key gives one error-level
`syntax` problem at line 3, column 2. This scenario is tested by `YamlLint_Lint_InvalidYaml_ReportsSyntaxProblem`.

**YamlLint_Lint_DirectiveComments_SuppressProblems**: A disable-line comment, a disabled range, and a trailing
disable-line comment suppress their trailing spaces and the uncovered line is reported. This scenario is tested by
`YamlLint_Lint_DirectiveComments_SuppressProblems`.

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

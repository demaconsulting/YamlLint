### Validation

![SelfTest Structure](SelfTestView.svg)

#### Purpose

`Validation` orchestrates the self-validation test suite. Its single responsibility is to run a
fixed set of internal tests that exercise the tool's own functionality, print a summary to the
provided `Context`, and optionally serialize the results to a file. It does not define the
tool's requirements; it verifies that the tool behaves correctly in the deployment environment.

#### Data Model

`Validation` holds no instance state. The class is `internal static`; all state is local to
`Run` and the private test methods. Three constants hold the text of the files that the lint-based
tests write: `ProblemYaml` (a document start marker on line 1, which the default preset requires so that
the file has no other problem, trailing spaces on line 2, and a line of more than 80 characters on line 3,
written with `\u0020` escapes so that no tool trims them), `CleanYaml` (it too starts with the marker),
and `ConfigurationYaml` (`line-length` as a warning, `trailing-spaces` disabled, extending `default`).

#### Key Methods

**Run**: Entry point for the self-validation suite.

- *Parameters*: `Context context` — the output channel and results configuration.
- *Returns*: `void`.
- *Preconditions*: `context` is not null.
- *Postconditions*: A summary has been printed; if `context.ResultsFile` was set, a results
  file has been written or an error has been recorded for an unsupported extension.

Calls `PrintValidationHeader`, constructs a `TestResults` object named
`"YamlLint Tool Self-Validation"`, calls `RunVersionTest`, `RunHelpTest`, and the four lint-based
test runners, prints totals (using `WriteError` if any tests failed), and calls
`WriteResultsFile` if `context.ResultsFile` is set.

**RunVersionTest**: Verifies that `--version` produces a version string.

- *Parameters*: `Context context`, `DemaConsulting.TestResults.TestResults testResults`.
- *Returns*: `void`.

Creates a `TemporaryDirectory`, constructs a log path with `PathHelpers.SafePathCombine`,
invokes `Program.Run` with `["--silent", "--log", logFile, "--version"]`, reads the log, and
asserts the content matches a semver-like regex (`\b\d+\.\d+\.\d+`). Records pass or fail.
Any exception is caught by a broad `catch (Exception)` and recorded via `HandleTestException`.

**RunHelpTest**: Verifies that `--help` produces usage text.

- *Parameters*: `Context context`, `DemaConsulting.TestResults.TestResults testResults`.
- *Returns*: `void`.

Creates a `TemporaryDirectory`, constructs a log path with `PathHelpers.SafePathCombine`,
invokes `Program.Run` with `["--silent", "--log", logFile, "--help"]`, reads the log, and
asserts the content contains both `"Usage:"` and `"Options:"`. Records pass or fail. Any
exception is caught by a broad `catch (Exception)` and recorded via `HandleTestException`.

**RunLintDetectsProblemsTest** (`YamlLintTool_LintDetectsProblems`): Lints `ProblemYaml` with
`--format parsable --config-data default`. It passes when the exit code is 1 and the log contains
both `(trailing-spaces)` and `(line-length)`.

**RunLintAcceptsCleanFileTest** (`YamlLintTool_LintAcceptsCleanFile`): Lints `CleanYaml` with the
same options. It passes when the exit code is 0 and the log is empty.

**RunLintHonorsConfigurationTest** (`YamlLintTool_LintHonorsConfiguration`): Lints `ProblemYaml`
with `--format parsable --strict --config <file>`, where the file holds `ConfigurationYaml`. It
passes when the exit code is 2 (only a warning, and `--strict`) and the log contains
`(line-length)` but not `(trailing-spaces)`.

**RunFixRepairsProblemsTest** (`YamlLintTool_FixRepairsProblems`): Fixes `ProblemYaml` with
`--fix --format parsable --config-data default`. It passes when the exit code is 0 (every problem has a fix, so
nothing remains), the fixed file has no line that ends with a space and no line over 80 characters, and
linting the fixed file with the same configuration gives exit code 0 and an empty log.

**RunLintTest**: Runs one lint-based test in a `TemporaryDirectory`.

- *Parameters*: `Context context`, `TestResults testResults`, `string testName`,
  `Func<string, string?> check` — the check receives the directory and returns `null` for a pass,
  or the reason for the failure.
- *Returns*: `void`.

Records a pass or a failure with the reason, and records an exception through
`HandleTestException`, like the other test runners; it removes the repetition of the four lint-based
tests.

**RunLint**: Runs the tool silently with `--silent --log <file>` and the given arguments through
`Context.Create` and `Program.Run`, and returns the exit code and the text of the log.

**WriteFile**: Writes a text file into the temporary directory and returns its path.

**WriteResultsFile**: Serializes `testResults` to `context.ResultsFile`.

- *Parameters*: `Context context`, `DemaConsulting.TestResults.TestResults testResults`.
- *Returns*: `void`.

Determines the format from the file extension: `.trx` uses `TrxSerializer.Serialize`; `.xml`
uses `JUnitSerializer.Serialize`. Any other extension calls `context.WriteError` with a
descriptive message and returns without writing. Otherwise creates the folder of the file with
`PathHelpers.CreateParentDirectory` and writes it. File-write exceptions, including a folder that cannot be created,
are caught by a broad `catch (Exception)` and reported via `context.WriteError`.

**CreateTestResult**: Creates a `TestResult` pre-populated with class and code-base metadata.

- *Parameters*: `string testName`.
- *Returns*: `DemaConsulting.TestResults.TestResult` with `ClassName = "Validation"` and
  `CodeBase = "YamlLintTool"`.

**FinalizeTestResult**: Sets elapsed duration and appends the result to the collection.

- *Parameters*: `DemaConsulting.TestResults.TestResult test`, `DateTime startTime`,
  `DemaConsulting.TestResults.TestResults testResults`.
- *Returns*: `void`.

**HandleTestException**: Records a test failure from a caught exception.

- *Parameters*: `DemaConsulting.TestResults.TestResult test`, `Context context`,
  `string testName`, `Exception ex`.
- *Returns*: `void`.

Sets `test.Outcome` to `Failed`, records `ex.Message` as `test.ErrorMessage`, and calls
`context.WriteError` with a failure message.

**TemporaryDirectory** (nested class): Manages a temporary directory for test execution.
Implements `IDisposable`. The constructor calls `Directory.CreateDirectory` and wraps
`IOException`, `UnauthorizedAccessException`, and `ArgumentException` in
`InvalidOperationException`. `Dispose` attempts best-effort deletion of the directory tree;
`IOException` and `UnauthorizedAccessException` during cleanup are silently ignored.

#### Error Handling

`Run` throws `ArgumentNullException` if `context` is null. Each test runner wraps its body in
a broad `catch (Exception)` to ensure test-suite robustness: any unexpected exception is
recorded as a test failure via `HandleTestException` and execution continues with the next test.
`WriteResultsFile` catches file-write exceptions and reports them via `context.WriteError`.

An unsupported `context.ResultsFile` extension is treated as a user error: `WriteError` is
called with a descriptive message
(e.g., `"Error: Unsupported results file format '.json'. Use .trx or .xml extension."`) and
the method returns without writing a file, causing `context.ExitCode` to return 1.

#### Dependencies

- **Context** — output channel for header lines, test result lines, and summary totals.
- **Program** — `Program.Run` is called within each test runner to exercise the tool.
- **PathHelpers** — `CreateParentDirectory` creates the folder of the results file. `SafePathCombine` constructs log
  file paths inside temporary directories. The base
  is a directory that `Validation` created itself and the names are fixed, which satisfies the trusted-base
  requirement of `SafePathCombine` (it does not resolve symbolic links).
- **DemaConsulting.TestResults** — `TestResults`, `TestResult`, and `TestOutcome` types for
  accumulating and representing self-validation results.
- **DemaConsulting.TestResults.IO** — `TrxSerializer` and `JUnitSerializer` for serializing
  results to `.trx` and `.xml` files.

#### Callers

- **Program** — calls `Validation.Run(context)` when the `--validate` flag is set.

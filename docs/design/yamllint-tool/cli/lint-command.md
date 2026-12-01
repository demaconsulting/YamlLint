### LintCommand

![Cli Structure](CliView.svg)

#### Purpose

`LintCommand` runs the default action of the tool: it lints files. It is glue between the
command-line options of a `Context` and the `DemaConsulting.YamlLint` library: it decides which
configuration the user asked for, calls the library, reports failures, hands the result to
`ProblemFormatter`, and maps the outcome to an exit code. It contains **no linting logic**: file
discovery, ignore patterns, rules, directives, and problem ordering are all done by the library.

#### Data Model

**ErrorExitCode**: `int` constant — 1, the exit code for error-level problems and failures.

**WarningsExitCode**: `int` constant — 2, the exit code for warnings only with `--strict`.

The unit has no state; everything is passed through the `Context`. The configuration is resolved by the
library (`SettingsResolver`), whose `SettingsResolveResult` holds the settings (or `null`), the root directory
that ignore patterns are relative to, and the diagnostics.

#### Key Methods

**RunWithCancellation**: Runs the lint command for the options of a context.

- *Parameters*: `Context context` — options, output, and exit code; `CancellationToken
  cancellationToken` — cancels the run.
- *Returns*: `void`.
- *Preconditions*: `context` is not null.
- *Postconditions*: The report is written, failures are on stderr, and `context.ExitCode` is 0, 1,
  or 2.

Runs the asynchronous library calls to completion and catches `OperationCanceledException`, which
it reports with `context.WriteError("The lint run was canceled.")`. **Run** is the same with a token
that is never canceled.

Algorithm:

1. Resolve the settings with `SettingsResolver.ResolveAsync(workingDirectory, --config, --config-data)`.
   The library applies the precedence: the file of `--config` (the directory of the file is the root of
   the ignore patterns), else `--config-data` (the root is the working directory), else the nearest file
   that `SettingsLocator.Find` finds from the working directory up (loaded like `--config`), else
   `YamlLintSettings.Default` with the working directory as root. The result carries the settings, the
   root, and the diagnostics.
2. If the settings have diagnostics, write each one with `context.WriteError` (the library formats
   them as `file(line,col): error: message`), then a pointer to `yamllint help configuration`,
   write the JSON report with the diagnostics as `configuration` failures (the text formats print
   nothing to stdout), and stop. The exit code is 1.
3. With `--list-files`, call `FileSelector.Select` with the paths, the `yaml-files` and `ignore`
   settings, and the root, print the display paths with `ProblemFormatter.WriteFileList`, and write
   each selection failure to stderr. Stop.
4. Otherwise call `YamlLinter.LintFilesAsync` with the paths (the working directory when none),
   the settings, the working directory, and the root.
5. Write each failure of the result to stderr (`path: message`), compute the exit code, call
   `ProblemFormatter.Write`, write the note "No YAML files were found" when nothing was checked and
   nothing failed, and request the exit code.

**DetermineExitCode**: Maps the outcome to the exit code.

- *Parameters*: `bool strict`; `int failures`; `int errors`; `int warnings` (warnings that count,
  which is 0 with `--no-warnings`).
- *Returns*: `int` — 1 when `failures` or `errors` is above 0; otherwise 2 when `strict` is set and
  `warnings` is above 0; otherwise 0.

The failure rule is deliberate: a missing path or a configuration error must not look like a
warning-only run, so exit code 1 wins over 2.

#### Error Handling

Configuration errors, missing paths, unreadable or non-UTF-8 files, and cancellation are reported
with `Context.WriteError` and therefore make the exit code 1; the remaining files are still linted
when a path or a file fails. An invalid option of a rule cannot reach the library through the
command line, because `SettingsLoader` validates the options; an `ArgumentException` from the
library would propagate to `Program.Main`, which reports it as an expected error.

#### Dependencies

- **DemaConsulting.YamlLint** (library) — `SettingsResolver`, `SettingsResolveResult`, `SettingsDiagnostic`,
  `YamlLintSettings`, `FileSelector`, `YamlLinter`, `LintFilesRequest`, and `LintResult`.
- **Context** — options, `WriteError`, `WriteNote`, and `RequestExitCode`.
- **ProblemFormatter** — writes the report and the file list.
- **HelpCommand** — `ToolName`, for the help pointers in messages.

#### Callers

- **Program** — `Program.RunWithCancellation` calls `LintCommand.RunWithCancellation` when no
  version, help, or validate flag is set.

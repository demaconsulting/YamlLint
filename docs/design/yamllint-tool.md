# YamlLintTool

![YamlLintTool Structure](YamlLintToolView.svg)

## Architecture

The YamlLint Tool is a command-line application built on .NET. It is a **thin front-end** over
the `DemaConsulting.YamlLint` library (see the *YamlLint* design): it parses arguments, writes
console and log output, sets exit codes, runs self-validation, and calls the library. **All
linting and fixing logic** - configuration loading, file discovery, YAML parsing, the lint rules,
the fixes, and results - belongs in the library, and the tool must not contain any of it. The tool
depends on the library; the library never depends on the tool.

It is structured as one
system containing one top-level unit (`Program`), three subsystems (`Cli`, `SelfTest`,
`Utilities`), and the two runtime OTS items that it uses, HelpCards and TestResults. The OTS items
are parts of the system in the model (`docs/sysml2/model/ots.sysml`) but have no design of their own
here; each has an integration design in `docs/design/ots/`. The diagram shows the units and
subsystems and the two units that use an OTS item:

```mermaid
flowchart TD
    Program
    subgraph Cli
        Context
        HelpCommand
        LintCommand
        FixCommand
        ProblemFormatter
    end
    subgraph SelfTest
        Validation
    end
    subgraph Utilities
        PathHelpers
    end
    subgraph OTS[Runtime OTS]
        HelpCards
        TestResults
    end
    Program --> HelpCommand
    Program --> Context
    Program --> LintCommand
    Program --> Validation
    LintCommand --> Context
    LintCommand --> ProblemFormatter
    LintCommand --> FixCommand
    FixCommand --> Context
    FixCommand --> ProblemFormatter
    ProblemFormatter --> Context
    Validation --> Program
    Validation --> PathHelpers
    HelpCommand --> HelpCards
    Validation --> TestResults
```

`Program` is the entry point. It first offers the arguments to `HelpCommand`, which answers the
`help` command from the built-in help cards; otherwise it creates a `Context` from the `Cli`
subsystem, dispatches to `Validation` when `--validate` is passed, to the usage text when `--help`
is passed, and to `LintCommand` in every other case, and returns the exit code from `Context`.
`LintCommand` finds the configuration, calls the library to lint the files, and hands the result
to `ProblemFormatter`, which writes it in the format that `--format` selects. With `--fix`,
`LintCommand` hands the files to `FixCommand` instead, which calls the library to fix them, reports
what changed, and hands the problems that remain to `ProblemFormatter`. `Validation` calls
`Program.Run` recursively to exercise the tool during self-testing, and uses `PathHelpers` to
construct safe temporary file paths.

## External Interfaces

**Command-Line Interface**: The primary input interface for tool invocation.

- *Type*: CLI.
- *Role*: Consumer (the host environment invokes the system with command-line arguments).
- *Contract*: Accepts the `help` command as the first argument (see Help Command below), or
  `yamllint [options] [paths...]` with the options `-c`/`--config <file>`,
  `-d`/`--config-data <preset-or-yaml>`, `-f`/`--format <standard|parsable|github|json>`,
  `-s`/`--strict`, `--no-warnings`, `--list-files`, `--fix`, `--dry-run`, `--unsafe-fixes`, `-v`/`--version`,
  `-?`/`-h`/`--help`,
  `--silent`, `--validate`, `--results <file>`, `--result <file>` (legacy alias for
  `--results`), `--depth <n>`, and `--log <file>`. `--` ends the options; every argument that is not
  an option is a path, and without paths the current directory is linted. Exit codes: 0 when no
  error-level problem was found (warnings are allowed), 1 for error-level problems and for any
  configuration, usage, or file failure, 2 when only warnings were found and `--strict` is set.
  A run with `--no-warnings` does not report warnings, and they do not count for `--strict`. With `--fix` the
  files that have fixable problems are rewritten, with fixes that change formatting only and never a value, and the
  exit code is that of the problems that remain
  (with `--dry-run`, which writes nothing, at least 1 when a file would change). With `--fix --unsafe-fixes` the fixes
  that change how a value is written (`truthy`, `octal-values`, `float-values`) or the order of keys (`key-ordering`)
  are also applied. A repeated key (`key-duplicates`) is never fixed.
- *Constraints*: Unknown arguments cause exit code 1 and an error message on stderr (see Standard Error for how
  `--silent` and `--log` apply to errors). `--config` and `--config-data` cannot be used together. `--dry-run` and
  `--unsafe-fixes` need `--fix`, and `--fix` cannot be used with `--list-files`. An option that takes a value
  (`--log`, `--results`,
  `--result`, `--depth`, `-c`, `--config`, `-d`, `--config-data`, `-f`, `--format`) takes the next argument as its value
  unless that argument is itself a recognized option (or `--`), in which case the command line is rejected with exit
  code 1: `--results --validate` is an error, never a results file named `--validate`.

**Help Command**: Built-in help, answered from help cards embedded in the tool assembly.

- *Type*: CLI.
- *Role*: Provider.
- *Contract*: `yamllint help` prints the topic index and `yamllint help <topic>` prints a topic card with its examples;
  HelpCards adds `--example`, `--search`, `--tag`, and `--json`. The   index has thirty-two topics, including the
  `fixing` topic and one card for each rule that is checked, so that the id in a problem report is also the topic:
  `yamllint help line-length`. Returns exit code 0 for success, 2 for a wrong help argument or an unknown topic, and 70
  for a defective card catalog.
- *Constraints*: `help` must be the first argument. It is answered before the options are parsed,
  so `--silent` and `--log` do not apply and no banner is printed.

**Standard Output**: Normal program output written to `Console.Out`.

- *Type*: Standard I/O.
- *Role*: Provider.
- *Contract*: Writes the version, the banner with the help text or the validation summary, or the
  lint report, depending on the flags provided. A lint or fix run prints no banner: its stdout is the
  report in the selected format (with a fix run, the line of each changed file and the totals first, in
  the text formats; the standard format adds, after its summary, a line that tells how many problems only
  `--unsafe-fixes` can fix) and nothing else, so that `parsable` and `json` output can be
  parsed. Suppressed when `--silent` is active; the log file still receives all output.
- *Constraints*: The `standard` format is for people. The `parsable`, `github`, and `json`
  formats are contracts: `file:line:column: [level] message (rule)`, GitHub Actions workflow
  commands, and one JSON object with `fixable` and `unsafeFixable` fields for each problem, the count `unsafeFixable`
  in its summary, and, for a fix run, a `fix` object
  (see the *ProblemFormatter* design).

**Standard Error**: Error message output written to `Console.Error`.

- *Type*: Standard I/O.
- *Role*: Provider.
- *Contract*: Writes error messages in red when a failure occurs: configuration errors as
  `file(line,col): error: message`, files that could not be checked, and cancellation. Also
  writes notes that are not failures, such as "No YAML files were found" and the fixes that
  a fix run refused.
- *Errors, `--silent`, and `--log`*: Argument errors, and a log file that cannot be opened, are found before
  the context exists, so they are always printed as one `Error: {message}` line and never logged. Every later
  error goes through the context, so `--silent` hides it on the console and `--log` records it. The exit code is
  1 either way. A failure caused by arguments, files, input data, or an output that cannot be written that reaches
  `Program.Main` is printed as one `Error:` line with exit code 1; any other exception is printed as
  `Unexpected error: {message}` and re-thrown.
- *Constraints*: Color output requires a terminal that supports `ConsoleColor`.

**Log File**: Optional persistent output file.

- *Type*: File.
- *Role*: Provider.
- *Contract*: When `--log <file>` is supplied, all `Context.WriteLine` and `Context.WriteError`
  output is written to the file regardless of `--silent`. The file is truncated at open.
- *Constraints*: The folder of the file is created when it does not exist. A folder that cannot be created or a file
  that cannot be opened raises an `InvalidOperationException` and causes exit code 1. A later write failure does not
  stop the run: the log is dropped, the loss is reported once on stderr, and the exit code is 1.

**YAML Files (fix)**: The files that `--fix` rewrites.

- *Type*: File.
- *Role*: Provider.
- *Contract*: With `--fix`, each selected file whose text changed is written by the library, with its
  encoding, byte order mark, and line terminators kept. With `--dry-run` no file is written. The unsafe fixes are
  requested from the library only with `--unsafe-fixes`.
- *Constraints*: A file with a syntax error is never changed. A file that cannot be written is a failure that
  causes exit code 1; the other files are still fixed. A repeated key is left as it is, with or without
  `--unsafe-fixes`, and stays among the remaining problems.

**Results File**: Optional self-validation results file.

- *Type*: File.
- *Role*: Provider.
- *Contract*: When `--results <file>` is supplied alongside `--validate`, self-validation results
  are serialized to the file. Extension `.trx` selects MSTest TRX format; `.xml` selects JUnit
  XML format.
- *Constraints*: Any other extension causes an error message and exit code 1; no file is written.
  The folder of the file is created when it does not exist. A file that cannot be written (for example because a
  file stands where its folder must be) causes an error message and exit code 1.

## Dependencies

- **DemaConsulting.YamlLint** (library, same repository): the tool depends on this project for
  all linting and fixing functionality. `LintCommand` calls `SettingsResolver`,
  `FileSelector`, and `YamlLinter`, `FixCommand` calls `YamlFixer`, and `ProblemFormatter` reads the
  `LintResult`, `LintProblem`, and `FixResult` types; see the *YamlLint* design.
- **DemaConsulting.TestResults** (runtime OTS): provides `TestResults`, `TestResult`, and `TestOutcome` for
  accumulating self-validation results, and `TrxSerializer` and `JUnitSerializer` (namespace
  `DemaConsulting.TestResults.IO`) for writing results files; used by `Validation` (see *TestResults*, the OTS
  integration design).
- **DemaConsulting.HelpCards** (runtime OTS): loads, validates, and serves the built-in help cards for the
  `help` command; used by `HelpCommand` (see *HelpCards*, the OTS integration design).

## Risk Control Measures

N/A - not a safety-classified software item.

## Data Flow

1. The host environment starts the tool process and passes command-line arguments to
   `Program.Main`.
2. `Program.Main` offers the arguments to `HelpCommand.TryRun`. When the first argument is
   `help`, the help command builds the card catalog, writes its answer to the console, and
   `Program.Main` returns its exit code. Any other first argument returns at once without
   building the catalog.
3. `Program.Main` calls `Context.Create(args)`, which parses the arguments and opens the log
   file if `--log` was specified. An `ArgumentException` or `InvalidOperationException` at
   this point is caught, written to stderr, and causes exit code 1.
4. `Program.Main` runs `Program.RunWithCancellation(context, token)`, where the token is canceled
   by Ctrl+C. The method inspects the parsed flags and dispatches to one handler:
   - `--version` flag → `context.WriteLine(Version)`, then return.
   - `--help` flag → the banner, then `PrintHelp(context)`, which ends with the pointer to the help
     command, then return.
   - `--validate` flag → the banner, then `Validation.Run(context)`.
   - Otherwise → `LintCommand.RunWithCancellation(context, token)`, without a banner. It loads the
     settings (`--config`, else `--config-data`, else the nearest `.yamllint`, `.yamllint.yaml`, or
     `.yamllint.yml` of the working directory or its parents, else the default settings), calls
     `YamlLinter.LintFilesAsync` (or `FileSelector.Select` for `--list-files`), writes the failures
     to stderr, hands the result to `ProblemFormatter`, and requests exit code 2 for warnings
     with `--strict`. With `--fix` it calls `FixCommand` after the settings are loaded; the library
     fixes the files and writes the ones that changed (not with `--dry-run`), `FixCommand` writes
     the line of each changed file, the notes about refused fixes, and the remaining problems through
     `ProblemFormatter`, and the exit code is that of the remaining problems (at least 1 for a dry run
     that would change a file).
5. `Program.Main` returns `context.ExitCode`: 0 if no errors were reported, 1 if an error or
   failure was reported, 2 if only warnings were found with `--strict`.

## Design Constraints

- Platform: targets net10.0 only; the platform requirements apply on Windows, Linux, and macOS.
- Threading: single-threaded console application; no shared mutable state between invocations.
- Immutability: `Context` properties are set once at construction via `init` accessors and are
  read-only thereafter.
- Resource lifecycle: `Context` implements `IDisposable`; callers must dispose it to flush and
  close any open log file handle.
- Path safety: all caller-supplied path components are validated by `PathHelpers.SafePathCombine`
  before file-system use.
- Layering: the tool is a thin command-line front-end. No linting or fixing logic (configuration
  loading, file discovery, YAML parsing, rules, fixes, results) may be added to the tool; it
  belongs in the `DemaConsulting.YamlLint` library, which the tool calls.

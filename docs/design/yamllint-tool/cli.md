## Cli

![Cli Structure](CliView.svg)

### Overview

The `Cli` subsystem is the boundary between the host environment's command-line invocation and
the tool's internal logic. It owns argument parsing, output channel management, and exit-code
tracking. All other subsystems receive a `Context` object from this subsystem to read parsed
flags and write output. It also answers the built-in `help` command and runs the lint and fix commands. The
`Cli` subsystem contains five units: `Context`, `HelpCommand`, `LintCommand`, `FixCommand`, and
`ProblemFormatter`.

### Interfaces

**Context.Create**: Factory method that constructs a `Context` from a command-line argument array.

- *Type*: In-process .NET static method.
- *Role*: Provider.
- *Contract*: Parses `string[] args` into flag properties (including the paths, `--config`,
  `--config-data`, `--format`, `--strict`, `--no-warnings`, `--list-files`, `--fix`, `--dry-run`, and
  `--unsafe-fixes`) and opens the log
  file if `--log` is present. Returns a fully initialized `Context`. Accepts `--result` as a
  legacy alias for `--results`.
- *Constraints*: Throws `ArgumentException` for unknown or malformed arguments, for `--dry-run` or `--unsafe-fixes`
  without `--fix`,
  and for `--fix` together with `--list-files`; throws
  `InvalidOperationException` when the log file cannot be opened.

**Context.WriteLine**: Writes a message to stdout and to the log file.

- *Type*: In-process .NET instance method.
- *Role*: Provider.
- *Contract*: Writes `message` to `Console.Out` and to the log file if one is open. Stdout
  output is suppressed when `Silent` is true; the log file always receives the message.
- *Constraints*: Never throws. A log that can no longer be written is dropped, reported once on
  stderr, and makes the exit code 1.

**Context.WriteError**: Writes an error message and sets the error exit code.

- *Type*: In-process .NET instance method.
- *Role*: Provider.
- *Contract*: Sets `_hasErrors` to true, writes `message` in red to `Console.Error`, and writes
  to the log file if one is open. Stderr output is suppressed when `Silent` is true, but
  `ExitCode` is set to 1 regardless.
- *Constraints*: Once set, `ExitCode` cannot return to 0 within the same invocation.

**Context.ExitCode**: Derived property returning 0, 1, or 2.

- *Type*: In-process .NET property.
- *Role*: Provider.
- *Contract*: Returns the larger of 1 when `WriteError` has been called at least once (0
  otherwise) and the highest code passed to `RequestExitCode`; 2 therefore means warnings only
  with `--strict`.
- *Constraints*: Read-only.

**Context.WriteNote** and **Context.RequestExitCode**: Report without failing, and request an exit
code.

- *Type*: In-process .NET instance methods.
- *Role*: Provider.
- *Contract*: `WriteNote` writes a message to stderr and the log file without changing the exit
  code; `RequestExitCode` raises the exit code without writing a message.
- *Constraints*: Used by the lint and fix commands only.

**Context.Dispose**: Releases the log file `StreamWriter`.

- *Type*: In-process .NET method (`IDisposable`).
- *Role*: Provider.
- *Contract*: Disposes `_logWriter` and sets it to null; flushes any buffered content. Callers
  must use a `using` statement to guarantee disposal.
- *Constraints*: Safe to call multiple times (idempotent after first call).

**LintCommand.RunWithCancellation** (and **LintCommand.Run** without a token): Lints the files
the options select.

- *Type*: In-process .NET static method.
- *Role*: Provider.
- *Contract*: Resolves the settings, calls the library, writes failures to stderr, hands the
  result to `ProblemFormatter`, and sets the exit code (0, 1, or 2). See the LintCommand design.
- *Constraints*: Contains no linting logic; a cancellation is reported as a failure. With `--fix` it hands over
  to `FixCommand`.

**FixCommand.RunAsync**: Fixes the files the options select.

- *Type*: In-process .NET static method.
- *Role*: Provider.
- *Contract*: Calls the library to fix the files (with the unsafe fixes only for `--unsafe-fixes`), writes the changed
  files (not with `--dry-run`), reports each
  changed file and the total, writes notes about refused fixes to stderr, hands the remaining problems to
  `ProblemFormatter`, and sets the exit code. See the FixCommand design.
- *Constraints*: Contains no fixing logic; a cancellation propagates to `LintCommand`.

**ProblemFormatter.Write** and **ProblemFormatter.WriteFileList**: Format the report.

- *Type*: In-process .NET static methods.
- *Role*: Provider.
- *Contract*: Write the problems, or the selected files, in the format of the context; for a fix run, also
  the `fix` object of the JSON report. See the ProblemFormatter design.
- *Constraints*: Format only; they decide nothing about what is a problem.

**HelpCommand.TryRun**: Answers the `help` command from the built-in help cards.

- *Type*: In-process .NET instance method (on the shared `HelpCommand.Default` instance).
- *Role*: Provider.
- *Contract*: Returns `false`, writing nothing, when the first argument is not `help`. Otherwise
  writes the answer to the console, returns `true`, and sets the exit code (see *Help Command* in
  the system design).
- *Constraints*: Does not throw for user input; does not use `Context`.

**HelpCommand.Footer**: The sentence that points a reader of the usage text to the help command.

- *Type*: In-process .NET property.
- *Role*: Provider.
- *Contract*: Returns the one-line pointer that HelpCards supplies.
- *Constraints*: Reading it never builds the help catalog.

### Design

The `Cli` subsystem has no subsystem-level code of its own; its behavior is provided by the
`Context`, `HelpCommand`, `LintCommand`, `FixCommand`, and `ProblemFormatter` units. `Program.Main` offers the
arguments to `HelpCommand.TryRun` first. When the help command answers, the invocation ends
with its exit code and no `Context` is created. Otherwise `Program` creates a `Context` and
passes it to all other units that produce output. `LintCommand` is the glue of a lint run: it
reads the options from the `Context`, calls the library, and passes the result to
`ProblemFormatter`, which writes through the `Context`. With `--fix`, `LintCommand` resolves the configuration
the same way and then calls `FixCommand`, which calls the library to fix the files, reports what changed, and
passes the problems that remain to `ProblemFormatter`.

`HelpCommand` writes its answers to the console itself. It is the one exception to `Context`
owning all output, because the `help` command is answered before a `Context` exists.

The subsystem depends on the `DemaConsulting.YamlLint` library (`LintCommand`, `FixCommand`, and
`ProblemFormatter`) and has no dependencies on other tool subsystems. `Context` uses only .NET BCL
types (`Console`, `StreamWriter`); `HelpCommand` uses the HelpCards OTS library and reads the
tool version from `Program.Version`; `ProblemFormatter` uses `System.Text.Json` and also reads
`Program.Version`.

Error handling flows from `Context.Create` to `Program.Main`: argument parsing errors propagate
as `ArgumentException`; log-file errors propagate as `InvalidOperationException`. Both are
caught and handled in `Program.Main`, which writes the error to stderr and returns exit code 1.

When `--log` is active, `Context` holds an open `StreamWriter` for the duration of the
invocation. The `Program.Main` call site wraps the `Context` in a `using` statement to ensure
the file handle is released and buffered content is flushed on exit.

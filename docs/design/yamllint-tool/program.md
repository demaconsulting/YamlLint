## Program

![YamlLintTool Structure](YamlLintToolView.svg)

### Purpose

`Program` is the entry point and execution orchestrator for the YamlLint Tool. Its single
responsibility is to hand the `help` command to `HelpCommand`, otherwise create a `Context`
from the command-line arguments, dispatch to the appropriate handler based on the parsed flags
(version, help, self-validation, or linting and fixing), and return the exit code.

### Data Model

**Version**: `string` (static property) — The tool version read from
`AssemblyInformationalVersionAttribute` on every access, falling back to `AssemblyVersion`, then
`"0.0.0"`. No caching is applied; callers that need the value more than once should store it
locally.

### Key Methods

**Main**: Entry point for the tool process.

- *Parameters*: `string[] args` — command-line arguments from the host environment.
- *Returns*: `int` — exit code; 0 for success, 1 for errors, failures, and expected errors, 2
  for warnings only with `--strict`; for the `help` command, the exit code of `HelpCommand`
  (see *Help Command* in the system design).
- *Preconditions*: None.
- *Postconditions*: Exit code reflects whether any errors were reported during execution.

First calls `HelpCommand.Default.TryRun(args, out exitCode)`. The `help` command is not an option, so `Context.Create`
would reject it; when the help command answers, `Main` returns its exit code. Otherwise creates a `Context` using
`Context.Create(args)`, subscribes to `Console.CancelKeyPress` so that Ctrl+C cancels a `CancellationTokenSource`
instead of ending the process (the handler calls `RequestCancellation`), calls `RunWithCancellation(context, token)`,
and returns `context.ExitCode`. Catches every exception that `IsExpectedError` accepts — writes
`"Error: {message}"` to stderr and returns 1. Catches any other `Exception` — writes `"Unexpected error: {message}"` to
stderr and re-throws so the runtime can record it.

**IsExpectedError**: Internal; decides whether an exception that reached `Main` is an expected failure.

- *Parameters*: `Exception ex` — the exception; not null.
- *Returns*: `true` for `ArgumentException`, `InvalidOperationException`, `IOException` and its subclasses,
  `UnauthorizedAccessException`, `FormatException`, and `InvalidDataException`; otherwise `false`.

These failures come from what the user supplied or from the environment (for example a standard output that can no
longer be written). The tool parses its own arguments and makes no network calls. YAML is parsed only by the library,
which reports parse failures as problems and never throws a parser exception, so no YamlDotNet exception is listed: one
that reached `Main` would be a defect and stays on the unexpected-error path.

**RequestCancellation**: Internal; the logic of the Ctrl+C handler, separate from the console event so
that it can be tested without raising one.

- *Parameters*: `CancellationTokenSource cancellation` — the source of the token that the run observes;
  `Action<bool> setProcessCancel` — receives `true` so that the console does not end the process (the
  handler passes `ConsoleCancelEventArgs.Cancel`).
- *Returns*: `void`.
- *Preconditions*: Neither argument is null; otherwise `ArgumentNullException` is thrown.
- *Postconditions*: `setProcessCancel(true)` has been called and the source is canceled. The lint
  or fix command then reports the cancellation as a failure (exit code 1) instead of the process being
  killed in the middle of a report.

**Run**: Dispatches execution based on parsed flags, with a token that is never canceled; it is
`RunWithCancellation(context, CancellationToken.None)`. `Validation` and the tests call it.

**RunWithCancellation**: Dispatches execution based on parsed flags.

- *Parameters*: `Context context` — the parsed context; `CancellationToken cancellationToken` —
  cancels a lint run.
- *Returns*: `void`.
- *Preconditions*: `context` is not null.
- *Postconditions*: Exactly one handler has been called.

Inspects flags in priority order: (1) if `context.Version` is true, calls
`context.WriteLine(Version)` and returns; (2) if `context.Help` is true, calls `PrintBanner` and
`PrintHelp` and returns; (3) if `context.Validate` is true, calls `PrintBanner` and
`Validation.Run(context)`; (4) otherwise calls `LintCommand.RunWithCancellation(context, token)`, which lints
or, with `--fix`, fixes the files.
A lint or fix run prints no banner, so that its output can be parsed.

**PrintBanner**: Writes the tool name, version, the NuGet package name (`DemaConsulting.YamlLint.Tool`) with the
command name, and the copyright line to `context`.

- *Parameters*: `Context context` — output target.
- *Returns*: `void`.

**PrintHelp**: Writes the usage synopsis (`yamllint [options] [paths...]` and
`yamllint help [topic]`), the options table including the lint options (with `--results, --result <file>`
naming the legacy alias) and the fix options `--fix`, `--unsafe-fixes`, and `--dry-run`, the exit codes, and the install
instructions (`HelpCommand.InstallHeading` and `HelpCommand.InstallLines`: the package id, the local-manifest and the
global install, and the notes that the library and Python's `yamllint` are different programs) to
`context`, and ends with `HelpCommand.Default.Footer`, the pointer to the help command.

- *Parameters*: `Context context` — output target.
- *Returns*: `void`.

### Error Handling

`Main` handles errors at two levels. Expected errors, as decided by `IsExpectedError`, are written to stderr as
`"Error: {message}"` and cause exit code 1 without a stack trace. Unexpected errors (`Exception`) are written to stderr
as `"Unexpected error: {message}"` and re-thrown so the runtime can record them in event logs. `Run`,
`RunWithCancellation`, `PrintBanner`, and `PrintHelp` do not catch exceptions; all errors propagate to `Main`.
`LintCommand` reports its own failures and cancellation through the `Context`.

### Dependencies

- **HelpCommand** — `Program.Main` offers the arguments to `HelpCommand.Default.TryRun` before
  the options are parsed, and `PrintHelp` writes `HelpCommand.Default.Footer`.
- **Context** — `Program` reads parsed flags from `Context` and calls `Context.WriteLine` and
  `Context.WriteError` for all output.
- **LintCommand** — `Program.RunWithCancellation` calls `LintCommand.RunWithCancellation` when no
  version, help, or validate flag is set.
- **Validation** — `Program.Run` calls `Validation.Run(context)` when the `--validate` flag is
  set.

### Callers

N/A - entry point, called by the host environment.

### Context

![Cli Structure](CliView.svg)

#### Purpose

`Context` handles command-line argument parsing and program output for one tool invocation. Its
single responsibility is to parse the argument list, expose the parsed flags as read-only
properties, own the two output channels (console and log file), and derive the exit code from
whether any errors were reported.

#### Data Model

**_logWriter**: `StreamWriter?` — Log file writer; `null` when logging is not active.

**_hasErrors**: `bool` — Set to `true` on the first `WriteError` call; once set, cannot return
to `false` within the same invocation.

**Version**: `bool` — `true` when `-v` or `--version` was present in the argument list.

**Help**: `bool` — `true` when `-?`, `-h`, or `--help` was present in the argument list.

**Silent**: `bool` — `true` when `--silent` was present in the argument list.

**Validate**: `bool` — `true` when `--validate` was present in the argument list.

**ResultsFile**: `string?` — Path supplied after `--results` or `--result`, or `null` if
neither flag was present.

**HeadingDepth**: `int` — Heading depth for markdown output; valid range 1–6, default 1;
supplied via `--depth`.

**Paths**: `IReadOnlyList<string>` — the arguments that are not options, in order, and every
argument after `--`; empty when the current directory is to be linted.

**ConfigFile**: `string?` — Path supplied after `-c` or `--config`, or `null`.

**ConfigData**: `string?` — Preset name or YAML text supplied after `-d` or `--config-data`, or
`null`. `--config` and `--config-data` exclude each other.

**Format**: `OutputFormat` — `Standard`, `Parsable`, `GitHub`, or `Json`, supplied via `-f` or `--format`
(case-insensitive). `auto`, which is also the default, resolves when the context is created: `GitHub` when the
environment variable `GITHUB_ACTIONS` is `true` (any case), otherwise `Standard`; there is no colored format. The
variable is read through a function that `Create` takes (`Environment.GetEnvironmentVariable` for the overload
without it), so tests inject the environment instead of changing the process.

**Strict**: `bool` — `true` when `-s` or `--strict` was present.

**NoWarnings**: `bool` — `true` when `--no-warnings` was present.

**ListFiles**: `bool` — `true` when `--list-files` was present.

**Fix**: `bool` — `true` when `--fix` was present: the problems that have a safe fix are fixed instead of only
reported.

**DryRun**: `bool` — `true` when `--dry-run` was present; only valid together with `--fix`, and then the fix
shows what it would change and writes no file.

**UnsafeFixes**: `bool` — `true` when `--unsafe-fixes` was present; only valid together with `--fix` (also with
`--dry-run`), and then the fixes that change how a value is written or the order of keys are applied too. It is
`false` otherwise, so a plain `--fix` never changes a value.

**_requestedExitCode**: `int` — the highest code passed to `RequestExitCode`; 0 by default.

**ExitCode**: `int` (derived) — the larger of 1 when `_hasErrors` is true (0 otherwise) and
`_requestedExitCode`: 0, 1, or 2.

#### Key Methods

**Create**: Factory method that parses arguments and returns a fully initialized `Context`.

- *Parameters*: `string[] args` — raw command-line argument array.
- *Returns*: `Context` — a new instance with all flags set.
- *Preconditions*: `args` is not null.
- *Postconditions*: All flag properties reflect the parsed argument state; the log file is open
  if `--log` was supplied.

Delegates to the private `ArgumentParser` helper to parse flags, then opens the log file by calling `OpenLogFile` if
`--log` was present. An argument that starts with `-` is an option; any other argument, and every argument after `--`,
is a path. A lone `-` is not supported. The value of an option that takes a value (`--log`, `--results`, `--result`,
`--depth`, `-c`, `--config`, `-d`, `--config-data`, `-f`, `--format`) is the next argument, unless that argument is
itself a recognized option (including `--`, `--fix`, `--dry-run`, and `--unsafe-fixes`): `--results --validate` is an
error, not a results
file named `--validate`. Any other argument, including text that merely starts with a dash such as the YAML
`--- {extends: default}`, is accepted as the value. Throws `ArgumentException` for unknown or malformed arguments, for a
format name other than the five values, when `--config` and `--config-data` are both present, when `--dry-run` or
`--unsafe-fixes` is
present without `--fix`, and when `--fix` and `--list-files` are both present; throws `InvalidOperationException` if the
log file cannot be opened.

**UseLogStream**: Internal; writes the log to a stream, flushing every entry. `OpenLogFile` passes
the log file stream; tests pass a failing stream to verify the handling of log write failures.

**WriteLine**: Writes a message to standard output and to the log file.

- *Parameters*: `string message` — the message to write.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: Message is on stdout (unless `Silent`) and in the log file (if open).

**WriteError**: Writes an error message, sets the error state, and records to the log file.

- *Parameters*: `string message` — the error message.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: `_hasErrors` is true; message is on stderr in red (unless `Silent`) and in
  the log file (if open).

**WriteNote**: Writes an informational note that is not a failure.

- *Parameters*: `string message` — the note.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: The note is on stderr (unless `Silent`) and in the log file (if open);
  `ExitCode` is unchanged. Stdout stays free for the report.

**RequestExitCode**: Requests an exit code without reporting an error.

- *Parameters*: `int exitCode` — the code to request.
- *Returns*: `void`.
- *Preconditions*: `exitCode` is 0, 1, or 2, the exit codes the tool documents; any other value
  throws `ArgumentOutOfRangeException` and leaves the state unchanged.
- *Postconditions*: `ExitCode` is at least `exitCode`. Used for the exit code 2 of warnings with
  `--strict`.

**Dispose**: Disposes the log file writer.

- *Parameters*: None.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: `_logWriter` is disposed and set to null; any buffered log content is
  flushed.

#### Error Handling

`Create` throws `ArgumentException` ("Unsupported argument '{arg}'") for any unrecognized flag
or missing required value, a message that names the option that was found in place of a value
(`{arg} requires {description}, but the next argument is the option '{value}'`), a message that
names the five values for an unknown format, a
message that the two configuration options cannot be used together, and the messages
`--dry-run can only be used together with --fix`, `--unsafe-fixes can only be used together with --fix`, and
`--fix and --list-files cannot be used together`.
`InvalidOperationException`
("Failed to open log file '{path}': {detail}") when the folder of the `--log` file cannot be created (it is
created with `PathHelpers.CreateParentDirectory` when missing) or the file cannot be opened. Both
exceptions propagate to `Program.Main`.

`RequestExitCode` throws `ArgumentOutOfRangeException` for a code other than 0, 1, or 2, so that
`ExitCode` can never leave the documented range.

`WriteLine`, `WriteError`, and `WriteNote` do not throw; they write to
whichever output channels are available. A log write that fails with an I/O, access, disposed-object,
or encoding error does not escape: the log writer is dropped and disposed, `_hasErrors` is set so that
`ExitCode` is 1, and the loss is reported once on stderr (`Error: writing the log file failed, so the
log is incomplete: {detail}`) unless `Silent` is set. The console output of the same call is not
affected, and later calls no longer write to the log.

`Dispose` does not throw; a failure of the final flush or close of the log is silently ignored,
because the exit code has been read by then.

#### Dependencies

- **.NET BCL** — `Console`, `StreamWriter`, and `Path`.
- **PathHelpers** — `CreateParentDirectory` creates the folder of the log file. No other tool units are used;
  `OutputFormat` is the enumeration of the formats.

#### Callers

- **Program** — creates `Context` via `Context.Create` and calls `WriteLine` and `WriteError`.
- **LintCommand** — reads the lint options, including `Fix`, and calls `WriteError`, `WriteNote`, and
  `RequestExitCode`.
- **FixCommand** — reads `Paths`, `DryRun`, `UnsafeFixes`, `Strict`, `NoWarnings`, and `Format` and calls
  `WriteLine`, `WriteError`, `WriteNote`, and `RequestExitCode`.
- **ProblemFormatter** — reads `Format`, `NoWarnings`, and `Strict` and calls `WriteLine`.
- **Validation** — receives `Context` from `Program` and calls `WriteLine` and `WriteError`.

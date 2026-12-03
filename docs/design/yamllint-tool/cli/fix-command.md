### FixCommand

![Cli Structure](CliView.svg)

#### Purpose

`FixCommand` runs the fix command, which `--fix` selects instead of the default lint report. It is glue
between the command-line options of a `Context` and the `DemaConsulting.YamlLint` library: it passes the
settings and the paths to the library, writes one line for each file that changed (and, for `--dry-run`, the
unified diff of the change), writes the notes about fixes that the library refused, hands the problems that
remain to `ProblemFormatter`, and maps the outcome to an exit code. It contains **no fixing logic**: which
problems have a fix, how a fix edits the text, whether a fix may be written because it keeps the data that the
file loads to, the encoding of the file, and the atomic write are all done by the library (`YamlFixer`).

#### Data Model

The unit has no state; everything is passed through the `Context`. The library returns a `FixResult`, which
holds, for each checked file, a `FixedFile` (display path, whether the text changed and whether it was written,
the applied fixes with rule, position, and message, the refused fixes with the reason, the number of passes, and
whether the pass limit was reached), the problems that remain after the fixes, the failures, and the counts of
files checked, files changed, fixes applied, errors, and warnings.

#### Key Methods

**RunAsync**: Fixes the files that the context names and reports the outcome.

- *Parameters*: `Context context` — options, output, and exit code; `YamlLintSettings settings` — the
  settings that apply; `string workingDirectory` — the directory that the paths are relative to; `string
  settingsRoot` — the directory that the ignore patterns are relative to; `CancellationToken
  cancellationToken` — cancels the run.
- *Returns*: `Task` that completes when the output is written.
- *Preconditions*: `context` and `settings` are not null.
- *Postconditions*: The changed files are written (not for `--dry-run`), the report is written, notes and
  failures are on stderr, and `context.ExitCode` is 0, 1, or 2.

Algorithm:

1. Call `YamlFixer.FixFilesAsync` with the settings, the paths of the context (the working directory when
   none), the working directory, the settings root, `WriteChanges` set to the opposite of `--dry-run`, and
   `FixOptions.UnsafeFixes` set from `--unsafe-fixes` (off by default, so that a plain run changes formatting only).
   The library
   selects the files exactly as a lint run does (so `yaml-files` and `ignore` apply), fixes each file
   until no fix is left, and writes the files that changed. A repeated key is never fixed, so the file keeps it and the
   remaining problems report it with exit code 1 when its level is error.
2. Compute the exit code with `LintCommand.DetermineExitCode` from the failures, the remaining errors, and the
   remaining warnings (0 warnings with `--no-warnings`). With `--dry-run`, when any file would change, the exit
   code is at least 1, so that a dry run can gate a build.
3. Write each failure to stderr (`path: message`); a file that cannot be read or written is a failure.
4. For the standard, parsable, and GitHub formats, write for each changed file
   `{path}: fixed {n} problem(s) ({rule} {count}, ...)` with the rules in ordinal order (`would fix` for a
   dry run, followed by the unified diff of the file), then `Fixed {n} problem(s) in {m} file(s).` (`Would fix`
   for a dry run). The JSON format carries the same facts in its `fix` object instead.
5. Write each refused fix as a note on stderr, `{path}:{line}:{column}: not fixed ({rule}): {reason}`, and a
   note for a file whose run stopped at the pass limit. Notes do not change the exit code.
6. Call `ProblemFormatter.Write` with the remaining problems, the failures, the exit code, and the `FixResult`,
   so that the formats are those of a lint run and the JSON report has the `fix` object. The standard format also
   says how many of the remaining problems `--unsafe-fixes` could fix.
7. Write the note "No YAML files were found" when nothing was checked and nothing failed, and request the exit
   code.

The count words use the singular for 1 (`1 problem`, `1 file`) and the plural otherwise.

#### Error Handling

A path that does not exist, a file that is not UTF-8 or cannot be read, and a file that cannot be written are
failures of the `FixResult`; they are reported on stderr and in the JSON report, make the exit code 1, and do not
stop the other files. The library leaves a file that it could not write as it was. A file with a syntax error is
never changed; its syntax problem remains in the report. A fix that the library refused because it would change
the data of the file is a note, not a failure.

`OperationCanceledException` is not handled here: it propagates to `LintCommand.RunWithCancellation`, which
reports it as a failed fix run. A null `context` or `settings` throws `ArgumentNullException`.

#### Dependencies

- **DemaConsulting.YamlLint** (library) — `YamlFixer`, `FixFilesRequest`, `FixResult`, `FixedFile`,
  `AppliedFix`, `RefusedFix`, `LintResult`, and `YamlLintSettings`.
- **Context** — the options (`Paths`, `DryRun`, `UnsafeFixes`, `Strict`, `NoWarnings`, `Format`), `WriteLine`,
  `WriteError`,
  `WriteNote`, and `RequestExitCode`.
- **ProblemFormatter** — writes the remaining problems and the JSON `fix` object.
- **LintCommand** — `DetermineExitCode`, so that the exit code is computed as for a lint run.
- **HelpCommand** — `ToolName`, for the help pointer in the note about missing files.

#### Callers

- **LintCommand** — `RunWithCancellation` calls `FixCommand.RunAsync` when `--fix` is set, after it resolved the
  configuration without errors.

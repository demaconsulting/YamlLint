### ProblemFormatter

![Cli Structure](CliView.svg)

#### Purpose

`ProblemFormatter` writes the result of a lint run, or of the problems that remain after a fix run, to a `Context` in
one of four formats, and the
list of selected files for `--list-files`. It formats only; what is a problem, its level, and its
order are decided by the library. Every output points at the rule help (`yamllint help <rule>`), so
that a person or an AI agent that sees a problem can learn the rule from the tool itself.

#### Data Model

The unit is stateless. It reads `Format`, `NoWarnings`, `Strict`, `Fix`, and `DryRun` from the `Context`, the problems
from the `LintResult` (`LintProblem`: file path, line, column, level, rule id,
message, whether `--fix` has a fix for the problem, and whether only `--fix --unsafe-fixes` has), and for a fix run
the `FixResult`.
**ReportedFailure** is the record that the JSON report lists under `failures`: `Kind`
(`configuration` or `file`), optional `File`, optional `Line` and `Column`, and `Message`.

#### Key Methods

**Write**: Writes the report of a lint run, or the problems that remain after a fix run.

- *Parameters*: `Context context`; `LintResult result`; `IReadOnlyList<ReportedFailure> failures` —
  listed in the JSON report only (the caller prints them to stderr); `int exitCode` — stated in the
  JSON report; optional `FixResult? fix` — the result of a fix run, which the JSON report describes in
  its `fix` object, and `null` for a lint run.
- *Returns*: `void`.
- *Preconditions*: `context`, `result`, and `failures` are not null.
- *Postconditions*: The problems are on stdout in the selected format; warnings are left out with
  `--no-warnings`.

Formats (levels are `error` and `warning`; with `--no-warnings` warnings are removed before
anything is counted or written):

- **standard**: per file, in the order the files were checked, the display path on a line and then
  one line per problem, `  {line}:{col}  {level}  {message}  ({rule})`, with the positions padded to
  the widest position of the file and the level padded to 7 characters, and a blank line after
  each file. After the files, a summary such as `3 problems: 2 errors, 1 warning in 2 files`, when some problems only an
  unsafe fix could repair a line such as `2 problems can be fixed with --fix --unsafe-fixes (changes how a value is
  written or the order of keys; review the result)` (`can also be fixed with --unsafe-fixes` in a fix run), a line
  `Rule help: yamllint help line-length, yamllint help trailing-spaces` with one command per
  distinct reported rule in ordinal order, and `All help topics: yamllint help`. A run without
  problems prints nothing. Line breaks in messages become spaces.
- **parsable**: one line per problem, `{file}:{line}:{col}: [{level}] {message} ({rule})`, nothing
  else.
- **github**: one GitHub Actions workflow command per problem,
  `::{level} file={file},line={line},col={col},title={rule}::{message} ({rule})`. Data (the
  message) escapes `%` as `%25`, a carriage return as `%0D`, and a line feed as `%0A`; property
  values (file and title) escape those and also `:` as `%3A` and `,` as `%2C`. The percent sign is
  escaped first, so an escape is never escaped twice.
- **json**: one object written with `Utf8JsonWriter` (indented, line feeds, relaxed escaping so that
  `>` stays readable):
  `tool`, `version`, `summary` (`filesChecked`, `errors`, `warnings`, `unsafeFixable` (the number of
  problems that only `--unsafe-fixes` can fix), `failures`, `exitCode`,
  `strict`), `problems` (`file`, `line`, `column`, `level`, `rule`, `message`, `fixable`, `unsafeFixable`, and
  `helpCommand`
  such as `yamllint help line-length`), `failures` (`kind`, `file`, `line`, `column`, `message`;
  `file`, `line`, and `column` only when known), and `help` (`index` and `rules` commands). `fixable` is a
  boolean for every problem: whether a plain `--fix` has a fix for it; `unsafeFixable` is a boolean for every problem:
  whether only `--fix --unsafe-fixes` has one (never both true). For a fix run, the `fix` object follows the
  `summary`: `dryRun`, `filesChanged`, `applied`, and `files`, which lists only the files that changed or had
  a refused fix, each with `file`, `changed`, `written`, `applied`, `passes`, `reachedPassLimit`, `refused`
  (the refused fixes with `rule`, `line`, `column`, `message`, and `reason`), and, for a dry run and a changed
  file only, `diff`, the unified diff. A lint run has no `fix` object. The
  object is written for every run, also a clean one and one that failed before linting, so a
  program reading stdout always gets valid JSON.

**WriteFileList**: Writes the selected files.

- *Parameters*: `Context context`; `IReadOnlyList<SelectedFile> files`.
- *Returns*: `void`.
- *Preconditions*: No argument is null.
- *Postconditions*: One display path per line, or a JSON array of the display paths with
  `--format json`.

**RuleHelpCommand**: Returns `yamllint help {ruleId}`; the single place that builds this command.

**EscapeData** and **EscapeProperty**: The workflow command escapes described under *github*.

#### Error Handling

The unit does not throw for any result or failure list. It throws `ArgumentNullException` for null
arguments, including the null `ruleId` of `RuleHelpCommand` and the null text of `EscapeData` and
`EscapeProperty`, and `InvalidOperationException` for an `OutputFormat` value that does not exist, which
cannot happen through the command line.

#### Dependencies

- **Context** — `Format`, `NoWarnings`, `Strict`, `DryRun`, and `WriteLine`.
- **DemaConsulting.YamlLint** (library) — `LintResult`, `LintProblem`, `RuleLevel`, `FixResult`,
  `FixedFile`, `RefusedFix`, and `SelectedFile`.
- **Program** and **HelpCommand** — `Program.Version` and `HelpCommand.ToolName` for the JSON header
  and the help commands.
- **System.Text.Json** (.NET BCL) — `Utf8JsonWriter`; no reflection-based serializer, so the output
  is trim- and AOT-safe.

#### Callers

- **LintCommand** — calls `Write` for every lint run and `WriteFileList` for `--list-files`.
- **FixCommand** — calls `Write` with the remaining problems and the `FixResult` for every fix run.

### YamlFixer

![Fixing Structure](FixingView.svg)

#### Purpose

`YamlFixer` is the public entry point of fixing. It fixes a text that the caller holds and it selects, reads, fixes,
and writes the files of a request. It is where a file keeps its encoding, its byte order mark, and its line endings,
where a file is replaced atomically and only when it changed, and where failures of files become data. The unit also
holds the public types of the result, the request, and the options.

#### Data Model

- `YamlFixer` (public static class): no state.
- `FixFilesRequest` (public sealed record): the required `Settings`, the `Paths` (a read-only copy; empty means the
  working directory), the `WorkingDirectory` and `SettingsRoot` (null means the current directory and the working
  directory), the `Options` (default `FixOptions.Default`), and `WriteChanges` (default true; false is a dry run).
- `FixOptions` (public sealed record): `MaxPasses`, from 1 to 1000, default 10 (`DefaultMaxPasses` and
  `LargestMaxPasses` are public constants); the setter throws `ArgumentOutOfRangeException` outside the range.
  `UnsafeFixes` (default `false`) enables the fixes of the rules `truthy`, `octal-values`, `float-values`, and
  `key-ordering`, which rewrite how a value is written or the order of keys; a plain run changes formatting only.
- `FixedFile` (public sealed class): `DisplayPath`, `OriginalText`, `FixedText`, `IsChanged` (computed from the texts),
  `WasWritten`, `PassCount`, `ReachedPassLimit`, and the read-only copies `AppliedFixes`, `RefusedFixes`, and
  `RemainingProblems`. Its constructor rejects null values, null list elements, and a negative pass count.
- `FixResult` (public sealed class): `Files`, `Failures` (`FileFailure` of the file selection), and the counts
  `FilesChecked`, `FilesChanged`, `AppliedCount`, `ErrorCount`, and `WarningCount` and the flattened
  `RemainingProblems`, all computed when the result is created from read-only copies of the lists.
- `AppliedFix` (public sealed record): rule identifier, line, column, message, and the 1-based pass.
- `RefusedFix` (public sealed record): rule identifier, line, column, message, and the reason.

The invariants are those of the constructors; the types have no mutable state.

#### Key Methods

**FixText(text, displayPath, settings, options)**: Fixes a text.

- *Returns*: a `FixedFile` that is never written (`WasWritten` is false).
- *Preconditions*: `text`, `displayPath`, and `settings` are not `null`; `options` null means the defaults.
- *Postconditions*: the data that the text loads to is unchanged under YAML 1.1 and YAML 1.2 (with the unsafe fixes
  enabled, except for the difference that the rule of an unsafe fix declares); a text that does not parse, and a text
  whose first
  line is `# yamllint disable-file`, comes back unchanged.

Algorithm: configure the rules from the settings (`DocumentLinter.Configure`, which rejects invalid options with one
exception that lists them all), drop a leading byte order mark character, derive the path that the ignore patterns are
matched against from the display path, run `DocumentFixer.Fix`, and convert the outcome to a `FixedFile`.

**FixFilesAsync(request, cancellationToken)**: Fixes the files of a request.

- *Returns*: a task of a `FixResult` with one `FixedFile` per file that was read and the failures.
- *Preconditions*: `request` and its settings are not `null`.
- *Postconditions*: the files that changed are written when `WriteChanges` is true, each in one step; nothing else is
  changed.

Algorithm: configure the rules (an `ArgumentException` for invalid options is thrown by the call, before any task
starts). Resolve the working directory and the settings root, and select the files with `FileSelector` exactly as the
linter does. For each selected file in order: check the cancellation token; read and decode the bytes
(`YamlLinter.TryReadBytesAsync`, which records a failure and skips the file when it cannot); run `DocumentFixer.Fix`
with the path relative to the settings root for the ignore patterns; when the text changed and writing is requested,
encode the fixed text with `SourceReader.TryEncode` using the original bytes and write it (a text that cannot be encoded
is a failure of that file and is not written). The write goes to a hidden temporary file in the same folder and replaces
the original so that its attributes and access control list are kept: on Windows with `File.Replace`, elsewhere by
giving the temporary file the permission mode of the original and moving it over the original (the owner is not
preserved). A failure leaves the original in place and deletes the temporary file; the failure becomes a `FileFailure`
and the `FixedFile` still carries the fixed text with `WasWritten` false.

**FixedFile.ToUnifiedDiff()**: Returns `UnifiedDiff.Create` of the display path and the two texts, or the empty string
when the file did not change.

#### Error Handling

Invalid rule options throw `ArgumentException` from the call, null arguments throw `ArgumentNullException`, and an
option outside its range throws `ArgumentOutOfRangeException`. A missing path, a file that cannot be read, decoded, or
written, and a file that does not parse are data: failures or remaining problems of the result. Cancellation throws
`OperationCanceledException` from the returned task; files written before it stay fixed. An exception of the file
system other than an `IOException` or an `UnauthorizedAccessException` is not handled and is propagated.

#### Dependencies

- **DocumentFixer** — the loop for one document.
- **UnifiedDiff** — the diff of a fixed file.
- **DocumentLinter**, **SourceReader**, and **YamlLinter** (linting subsystem) — the configured rules, the decoding and
  encoding of the bytes, and the reading of a file and the ignore path.
- **FileSelector**, **FileFailure**, **IgnorePatternSet** (file selection subsystem) — the files to fix and the
  failures.
- **YamlLintSettings** (configuration subsystem) — what to run.

#### Callers

- The yamllint tool (`FixCommand`) and any application that embeds the library.

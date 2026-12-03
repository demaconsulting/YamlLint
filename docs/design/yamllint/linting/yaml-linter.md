### YamlLinter

![Linting Structure](LintingView.svg)

#### Purpose

`YamlLinter` is the public entry point of the library's linting. It lints a text that the caller holds and lints
the files that a request selects, and it defines the result of both: the problems, the failures, and the counts.
It is the glue between file selection, settings, decoding, and the checking of one document.

#### Data Model

- `LintProblem` (public sealed record): `FilePath`, `Line`, `Column`, `Level` (`RuleLevel`), `RuleId`, `Message`,
  `Fixable` (default false), which tells whether a plain fix run has a fix for the problem, and `UnsafeFixable`
  (default false), which tells that only a fix run with the unsafe fixes has one; the two are never both true.
- `LintResult` (public sealed class): `Problems` and `Failures` (read-only copies of the lists passed to the public
  constructor, so neither the caller nor a consumer that casts the property can change them), `FilesChecked` (the
  number of files that were read, decoded, and checked, whether or not they have problems; a selection failure, a
  read failure, and a decoding failure are not counted, and a linted text counts as one), `ErrorCount`, and
  `WarningCount` (computed from the levels).
- `LintFilesRequest` (public sealed record): `Settings` (required), `Paths` (copied when assigned and read-only
  afterwards; a null list or element is rejected at the assignment), `WorkingDirectory`, and `SettingsRoot`.

The unit has no state of its own.

#### Key Methods

**LintText(text, displayPath, settings)**: Lints one text.

- *Parameters*: the text, the path to report and to match the ignore patterns of the rules against, and the
  settings.
- *Returns*: a `LintResult` with one file checked.
- *Preconditions*: no argument is `null`; the options of the enabled rules are valid.
- *Postconditions*: the problems are ordered by line, column, and rule identifier.

Algorithm: (1) create the rules with `DocumentLinter.Configure` (which throws for invalid options); (2) drop a
leading byte order mark character; (3) create the line view; (4) derive the ignore path from the display path:
backslashes become `/`, a leading `./` is dropped, and an absolute path or one that starts with `..` has no ignore
path, so no rule ignores it; (5) lint the document with `DocumentLinter.Lint`.

The problems of a rule that can fix its findings carry `Fixable`, which `DocumentLinter` sets from the fix of the
finding: true when the fix has edits and the rule applies its fixes by default, false for a finding that the rule cannot
fix, for a rule without a fix (`key-duplicates`), and for every problem of a document that has a syntax error (the
fixing engine does not change such a document). The problems of the rules with unsafe fixes (`truthy`, `octal-values`,
`float-values`, and `key-ordering`) carry `UnsafeFixable` instead when the finding has a fix: plain `LintText` and
`LintFilesAsync` do not fix, so they report them as not fixable but unsafe fixable.

**Reading helpers (internal)**: The fixing unit `YamlFixer` selects and reads the files exactly as `LintFilesAsync`
does, so the reading of a file with its bytes (`TryReadBytesAsync`, which returns the bytes together with the decoded
text and records a failure when the file cannot be read or decoded), the text-only reading (`TryReadAsync`), and the
derivation of the ignore path of a file and of a display path are internal members that both units share. They keep the
paths and the failures of a fix run the same as those of a lint run.

**LintFilesAsync(request, cancellationToken)**: Selects and lints files.

- *Parameters*: the request and the cancellation token.
- *Returns*: a task that gives a `LintResult`.
- *Preconditions*: the request and its settings are not `null` (the paths cannot be, because the request rejects that
  when they are assigned); the options of the enabled rules are
  valid.
- *Postconditions*: problems are in selection order, each file's problems ordered as for `LintText`; a missing path
  or unreadable or undecodable file is a failure; the other files are linted.

Algorithm: the public method validates the arguments and creates the rules, so that these errors are thrown by the
call and not by the task, and then starts the asynchronous part. (1) Resolve the working directory and the settings
root to full paths. (2) Select the files with `FileSelector.Select`, with the YAML file patterns and ignore patterns
of the settings, the paths of the request, and the root. (3) For each selected file: check the cancellation token;
read the bytes asynchronously; on an I/O or access failure add a failure that names the display path; decode the
bytes with `SourceReader`, and on a decoding failure add a failure; otherwise lint the text with `DocumentLinter`
and count the file as checked. The ignore path of a file is its path relative to the settings root with `/` as
separator, or none when the file is outside the root. (4) Return the problems, the selection failures followed by
the read failures, and the count.

#### Error Handling

A `null` argument throws `ArgumentNullException` and invalid rule options throw `ArgumentException`, both from the
call. Cancellation throws `OperationCanceledException` from the task. Problems with files never throw: they are
failures in the result. An exception other than I/O, access, and cancellation (for example an out-of-memory
condition) is not caught.

#### Dependencies

- **DocumentLinter** — configures the rules and checks each document.
- **SourceReader** — decodes the bytes of each file.
- **FileSelector** (file selection subsystem) — selects the files; its failures are part of the result.
- **YamlLintSettings** (configuration subsystem) — the YAML file patterns, the ignore patterns, and the rules.
- **.NET BCL** — `File.ReadAllBytesAsync` and `Path`.

#### Callers

- **LintCommand** (tool) — lints the paths of the command line.
- **YamlFixer** (fixing subsystem) — the reading helpers, and the problems of a document with their fixability.
- Applications that embed the library.

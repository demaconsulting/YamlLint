## Linting

![Linting Structure](LintingView.svg)

### Overview

The `Linting` subsystem is the engine of the YamlLint library. It combines the other subsystems into the two entry
points of the library: linting a text that the caller holds, and linting the files that a set of paths selects. It
reads a file into text (detecting the encoding), checks that the text is well-formed YAML and reports the first
syntax error as a problem, runs the rules that the settings enable, honors the `# yamllint` directive comments, the
rule levels, and the per-rule ignore patterns, and returns the problems in a deterministic order together with the
files that could not be checked. The subsystem owns no rule logic and no configuration logic: rules come from the
`Rules` subsystem, settings from the `Configuration` subsystem, and file selection from the `FileSelection`
subsystem.

The subsystem contains five units: `YamlLinter` (the public entry points and the result and problem types, with the flag
that tells whether a problem can be fixed), `DocumentLinter` (the checking of one document with the configured rules,
also for the fixing engine), `SyntaxChecker` (the YAML syntax check), `DirectiveMap` (the directive comments), and
`SourceReader` (the decoding of file bytes and the encoding of fixed text). The fixing engine of the `Fixing` subsystem
uses `DocumentLinter` to find the problems that have a fix, `SourceReader` to read and write files in their encoding,
and the reading helpers of `YamlLinter`.

### Interfaces

**YamlLinter.LintText**: The public linting of a text.

- *Type*: In-process .NET public static class (`YamlLinter`) with the public types `LintProblem` and `LintResult`.
- *Role*: Provider.
- *Contract*: Takes the text, the path to report in the problems, and the settings. Returns a `LintResult` with
  the problems ordered by line, column, and rule identifier, no failures, and one file checked. Invalid rule options
  throw an `ArgumentException` that lists all of them.
- *Constraints*: Stateless and safe for concurrent use, also with shared settings. Synchronous, CPU bound, and not
  cancelable.

**YamlLinter.LintFilesAsync**: The public linting of files.

- *Type*: In-process .NET public static method taking a `LintFilesRequest` and returning a task of `LintResult`.
- *Role*: Provider.
- *Contract*: Takes the settings, the paths (default: the working directory), the working directory, and the
  settings root. Selects the files (the YAML file patterns and the ignore patterns of the settings), reads and
  decodes each, and lints it in selection order. Problems carry the display path of their file. A missing path, an
  unreadable file, and a file that is not valid text are failures in the result; the other files are still linted.
  Invalid rule options throw an `ArgumentException` from the call itself, before any file is read.
- *Constraints*: Stateless and safe for concurrent use. Observes the cancellation token between files and while a
  file is read, and throws `OperationCanceledException`. The file selection that runs first is synchronous and
  observes the token too.

**LintProblem, LintResult, LintFilesRequest**: The public data types.

- *Type*: Public immutable sealed types (a record for the problem and the request, a class for the result).
- *Role*: Provider.
- *Contract*: A problem has the file, the 1-based line and column, the level, the rule identifier (one of the
  implemented rule names, or `syntax`), the message, `Fixable`: whether a plain fixing run has a fix for the problem,
  which is false for a rule without a fix (`key-duplicates`), for a kind of finding that its rule cannot fix, for the
  problem `syntax`, and for a problem that only an unsafe fix can remove, and `UnsafeFixable`: whether only a fixing run
  with the unsafe fixes has a fix for the problem (never together with `Fixable`).
  A result holds the problems, the failures, the number of
  files checked, and the counts of errors and warnings; its constructor is public so that consumers can create
  results in tests.
- *Constraints*: Immutable; the result copies its lists and exposes them read-only, and the request copies its
  paths. Safe for concurrent use.

### Design

```mermaid
flowchart TD
    YamlLinter --> SourceReader
    YamlLinter --> DocumentLinter
    DocumentLinter --> SyntaxChecker
    DocumentLinter --> DirectiveMap
```

`YamlLinter` is the only unit with public behavior. For a text it configures the rules once with
`DocumentLinter.Configure` and lints one document. For files it configures the rules, selects the files with
`FileSelector`, and for each file reads the bytes, decodes them with `SourceReader`, and lints the text with
`DocumentLinter`; the problems of the files are concatenated in selection order. `DocumentLinter` is the only
consumer of the rule catalog: it turns the enabled rule settings into rules, runs them on the line view of the
document, and turns findings into problems.

The order of the checks for one document is fixed. A `disable-file` directive on the first line ends the work: as in
yamllint, the file is skipped, so it has no problem at all, a syntax problem included (this is how a template that is
not valid YAML is excluded). Otherwise the syntax problem is added, which no other directive and no ignore pattern
can suppress,
and then each configured rule runs on the lines of the document, whether or not the text parsed, so that one run
shows both the syntax error and the problems that the line-based rules can still find. A rule is skipped for a
file that its `ignore` patterns match, relative to the settings root; a file outside the root is never ignored.
Findings on a line where a directive disables the rule are dropped, and the problems are ordered by line, then
column, then rule identifier with ordinal comparison.

YamlDotNet is used by `SyntaxChecker` (the event parser, which finds the first syntax error with its position) and
by `DirectiveMap` (the scanner with comment reporting, which finds the directive comments in real comments only).
No YamlDotNet type appears in a public signature. Both units create their own parser or scanner for one document and
use it on one thread.

Concurrency and cancellation: the units are stateless; settings, rules, requests, and results are immutable, so
the same settings can be used from many threads. Files are linted one after another so that the order of the
problems is deterministic. Cancellation is checked before each file and while a file is read, never in the middle
of the checking of one document, which is CPU bound and short.

The subsystem uses the `Rules`, `Configuration`, and `FileSelection` subsystems, YamlDotNet, and .NET base class
library types. Its public types are `YamlLinter`, `LintProblem`, `LintResult`, and `LintFilesRequest`; everything
else is internal.

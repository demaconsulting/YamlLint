## Fixing

![Fixing Structure](FixingView.svg)

### Overview

The `Fixing` subsystem is the part of the YamlLint library that repairs YAML without changing what it says. It
combines the `Linting` and `Rules` subsystems into the two entry points of fixing: fixing a text that the caller holds,
and fixing the files that a set of paths selects. Fixing is a loop. The engine checks a document with the enabled
rules, applies the fixes of the problems that have one, verifies that the data that the text loads to is unchanged,
refuses the fixes that would change it, and repeats until nothing more can be fixed. The subsystem owns no rule
logic: every fix is built by a rule next to its finding, and the engine only collects, orders, applies, and checks
them. A document that does not parse is never changed.

The subsystem contains five units: `YamlFixer` (the public entry points and the result, request, and option types),
`DocumentFixer` (the loop for one document), `TextEditor` (the application and collection of text edits),
`DataSnapshot` (the parse-equivalence check), and `UnifiedDiff` (the diff that a dry run shows).

### Interfaces

**YamlFixer.FixText**: The public fixing of a text.

- *Type*: In-process .NET public static method of `YamlFixer`, returning a `FixedFile`.
- *Role*: Provider.
- *Contract*: Takes the text, the path to report and to match the ignore patterns against, the settings, and optional
  `FixOptions`. Returns the fixed text, whether it changed, the number of passes, the applied fixes, the refused fixes
  with their reasons, and the problems that remain in the fixed text. Invalid rule options throw an `ArgumentException`
  that lists all of them. A leading byte order mark character is ignored.
- *Constraints*: Stateless and safe for concurrent use, also with shared settings. Synchronous, CPU bound, and not
  cancelable.

**YamlFixer.FixFilesAsync**: The public fixing of files.

- *Type*: In-process .NET public static method taking a `FixFilesRequest` and returning a task of `FixResult`.
- *Role*: Provider.
- *Contract*: Takes the settings, the paths (default: the working directory), the working directory, the settings
  root, the options, and whether to write the changes (default: yes). Selects the files like `YamlLinter.LintFilesAsync`
  does, reads each, fixes it, and writes it when its text changed. A missing path, an unreadable file, a file that is
  not valid text, and a file that cannot be written are failures in the result; the other files are still fixed.
  Invalid rule options throw an `ArgumentException` from the call itself, before any file is read.
- *Constraints*: Stateless and safe for concurrent use for different files; two runs that fix the same file at the same
  time race like any two writers. Observes the cancellation token before each file, while a file is read, and between
  the passes on a file, and throws `OperationCanceledException`; files written before the cancellation stay fixed.

**FixedFile, FixResult, FixFilesRequest, FixOptions, AppliedFix, RefusedFix**: The public data types.

- *Type*: Public immutable sealed types (records for the request, the options, and the two fix records, classes for the
  fixed file and the result).
- *Role*: Provider.
- *Contract*: A fixed file has the display path, the original and fixed text, whether it changed and was written, the
  number of passes, whether the pass limit was reached, and the lists of applied fixes, refused fixes, and remaining
  problems; it creates its unified diff. A result holds the files, the failures, and the counts of files checked and
  changed, fixes applied, and remaining errors and warnings. The options hold the largest number of passes (default
  10, from 1 to 1000).
- *Constraints*: Immutable; lists are copied and exposed read-only. Safe for concurrent use.

### Design

```mermaid
flowchart TD
    YamlFixer --> DocumentFixer
    YamlFixer --> UnifiedDiff
    DocumentFixer --> TextEditor
    DocumentFixer --> DataSnapshot
```

`YamlFixer` is the only unit with public behavior. For a text it configures the rules once with
`DocumentLinter.Configure` and fixes one document. For files it configures the rules, selects the files with
`FileSelector`, and for each file reads the bytes, decodes them with `SourceReader`, fixes the text with
`DocumentFixer`, and, when the text changed and writing is requested, encodes it with `SourceReader.TryEncode` (the
encoding and byte order mark of the original) and replaces the file through a temporary file in the same folder that
keeps the metadata of the original (attributes and access control list on Windows, permission mode on Unix-like
systems; the owner is not preserved). The result of the loop is turned into a `FixedFile`; the diff of a dry run is
created by `UnifiedDiff`.

`DocumentFixer` runs the loop of one document, which is the heart of the subsystem. In each pass it asks
`DocumentLinter.Analyze` for the problems of the text and the fixes of the problems that have one. A document with a
syntax error ends the loop, because the data comparison needs the data. Fixes whose edits would not change the text are
dropped. The fixes of the lowest `FixPhase` that has a fix that survives are applied: first content, then layout, then
wrapping, so that a wrap decides on text that the other fixes have cleaned up. Within a phase the fixes are collected in
the order of the rules with `TextEditor.TryAdd`, which accepts all edits of a fix or none; a fix that overlaps an
accepted one waits for a later pass, and the fixes that waited get their turn when nothing could be applied. The
collected fixes are applied together and the result is parsed by `DataSnapshot` and compared with the data before.
When the data changed, the fixes of the pass are split in two halves recursively until the largest part that keeps the
data is found; a single fix that changes the data, or breaks the syntax, is refused and reported with its problem and a
reason, and stays among the remaining problems. After a pass the text is checked again. The loop ends when no fix is
left, when a pass applies nothing, when a pass would produce a text that an earlier pass produced (rules that undo each
other would never end), and when `FixOptions.MaxPasses` passes were made, which is reported. The remaining problems are
those of the last check, so they are exactly what a lint of the fixed text reports.

`DataSnapshot` reads the events of the YamlDotNet parser and keeps what a loader sees under the rules of YAML 1.1, which
is what yamllint loads with: the documents, the kind and tag of each node, the value of each scalar (a plain scalar as
it resolves, so that `yes` and `true`, or `010` and `8`, are the same, and any other scalar by its text), the entries of
a mapping in order, and the structure of anchors and aliases. It leaves out comments, styles, spacing, document markers,
and the names of anchors. A rule whose fix rewrites the data on purpose in a way that a loader does not notice declares
a `DataRelaxation`: the order of keys, or the removal of an earlier duplicate key (a loader keeps the last value; the
removal keeps the order of the remaining keys, so only the key order relaxation allows keys to move). The check ignores
exactly the declared difference, and only for the fixes of the rule that declared it: when the fixes of rules with
different declarations meet in one pass, each group of fixes is also checked on its own against its own declaration, so
that the permission of one rule never lets the fix of another rule change the data. Every other change is refused.

The engine uses the rules only through the contract `IFixableRule` and the descriptor fixability of the `Rules`
subsystem, and the problems only through the `Linting` subsystem. A file keeps its encoding and byte order mark, and its
line ending style: a fix that adds a line writes the terminator that the document already uses, and the `new-lines` rule
is the only rule that changes the endings. Files are fixed one after another so that the results are in selection order.
Cancellation is checked before each file, while it is read, and between the passes, never in the middle of a pass,
which is CPU bound and short. All units are stateless or immutable and safe for concurrent use; the subsystem performs
file input and output only in `YamlFixer`.

YamlDotNet is used by `DataSnapshot` (the event parser) only. No YamlDotNet type appears in a public signature. The
subsystem uses the `Linting`, `Rules`, `Configuration`, and `FileSelection` subsystems and .NET base class library
types. Its public types are `YamlFixer`, `FixedFile`, `FixResult`, `FixFilesRequest`, `FixOptions`, `AppliedFix`, and
`RefusedFix`; everything else is internal.

#### Fixable and Not Yet Fixable Rules

All 23 rules are fixable, some of them partly: `trailing-spaces`, `new-line-at-end-of-file`, `new-lines`,
`empty-lines`, `document-start`, `document-end`, `colons`, `commas`, `hyphens`, `indentation`, `braces`, `brackets`,
`comments`, `comments-indentation`, `line-length`, `truthy`, `octal-values`, `float-values`, `empty-values`,
`key-duplicates`, `key-ordering`, `quoted-strings`, and `anchors`. The problem `syntax` is not a rule and has no fix,
because a document that does not parse is never changed. A rule that is not fixable states `RuleFixability.None` in its
descriptor and its problems are not marked fixable; making a rule fixable is a local change that follows a checklist:

1. Implement `IFixableRule` in the rule class and give the rule one analysis that yields every finding together with its
   edits, so that `Check` returns the findings of `Analyze` and the report and the fix cannot disagree.
2. Build the edits next to the finding, against the text that was checked, with `TextEdit` offsets in UTF-16 units;
   leave a finding that cannot be fixed without edits.
3. State the fixability in the descriptor (`Partial` when some kinds of finding stay without a fix, `Full` otherwise)
   and the phase of the fix.
4. Declare a `DataRelaxation` when the fix deliberately rewrites the data in a way that a loader does not notice, as
   `key-ordering` (the order of keys) and `key-duplicates` (an earlier duplicate key) do; a semantic fix that keeps the
   loaded meaning, such as writing an implicit octal as its decimal value, needs none.
5. Add tests of the fix to the tests of the rule, a requirement of the rule that states what the fix produces and what
   it leaves alone, the design paragraph and the verification entries, and the line `Fixable:` of the help card of the
   rule.

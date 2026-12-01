### FileSelector

![FileSelection Structure](FileSelectionView.svg)

#### Purpose

`FileSelector` turns the paths a user gave into the list of files to lint. It walks directories, applies the
YAML file patterns and the ignore patterns, orders the result deterministically, removes duplicates, computes the
display path of each file, and reports the paths that do not exist or cannot be read. It performs the only file
system access of the subsystem.

#### Data Model

- `FileSelectionRequest` (public sealed immutable record): the `Paths`, the `WorkingDirectory`, the `Root` of the
  patterns, the `YamlFiles` patterns, and the `Ignore` set.
- `FileSelectionResult` (public sealed immutable record): the `Files` and the `Failures`.
- `SelectedFile` (public sealed immutable record): the `FullPath` and the `DisplayPath`.
- `FileFailure` (public sealed immutable record): the `Path` and a `Message`.
- `SelectionWalker` (internal sealed class): the state of one run, with the collected files, the failures, and the
  set of full paths already selected. It is created for one call and not shared.

#### Key Methods

**Select(request, cancellationToken)**: Selects the files.

- *Parameters*: the request and a token that cancels between directories and files.
- *Returns*: the selected files in order and the failures.
- *Preconditions*: the request and its lists are not `null`.
- *Postconditions*: no file appears twice; every failure names a path.

Algorithm: (1) resolve the working directory (default: the current directory) and the root (default: the working
directory) to full paths; (2) parse the YAML file patterns into an `IgnorePatternSet`; (3) for each requested path,
or the working directory when none was given, in argument order: resolve it against the working directory; a
path that is not valid, or is neither a file nor a directory, becomes a failure; (4) a file is selected when it is
not ignored (the ignore patterns apply to the path relative to the root, and not at all outside the root), whether
or not it matches the YAML file patterns; (5) a directory is walked recursively.

Walking: entries are enumerated per directory; a directory that cannot be read becomes a failure and the walk
continues; a subdirectory that is a symbolic link is not followed; a subdirectory that the ignore patterns ignore is
skipped without being walked, except when the ignore set has a negation, because a negation could re-include a file
inside it. A file is collected when its path matches the YAML file patterns and it is not ignored. Inside the root
both are tested against the path relative to the root; outside the root the YAML file patterns are tested against
the path relative to the named directory and nothing is ignored. The files collected for one named directory are
ordered by their path relative to that directory with ordinal comparison, then added in that order.

Order and duplicates: arguments keep their order; a file that is reached again (by name, by a directory, or by a
different spelling of the same path) is not added again, so it stays at its first position. File names are compared
ignoring case on Windows and macOS and exactly elsewhere.

Display path: the path relative to the working directory with `/` separators and no leading `./`; the absolute path
with `/` separators when the file is outside the working directory.

#### Error Handling

Paths that cannot be used are data (`FileFailure`), never exceptions: a missing path, a path with invalid
characters, and a directory that cannot be read (`IOException`, `UnauthorizedAccessException`). A `null` request or
list throws `ArgumentNullException`. Cancellation throws `OperationCanceledException`.

#### Dependencies

- **IgnorePatternSet** — the YAML file patterns and the ignore patterns.
- **.NET BCL** — `Path`, `File`, `Directory`, `DirectoryInfo`, and LINQ.

#### Callers

- **YamlLinter** (linting subsystem, added with the engine) — selects the files for `LintFilesAsync`.
- **LintCommand** (tool, added with the tool changes) — selects the files for `--list-files`.

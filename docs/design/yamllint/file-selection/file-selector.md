### FileSelector

![FileSelection Structure](FileSelectionView.svg)

#### Purpose

`FileSelector` turns the paths a user gave into the list of files to lint. It walks directories, applies the YAML file
patterns and the ignore patterns, orders the result deterministically, removes duplicates, computes the display path of
each file, and reports the paths that do not exist and the directories that cannot be read. It performs the only file
system access of the subsystem. It never opens a file: whether a selected file can be read is found, and reported as a
failure, by the caller that reads it (`YamlLinter`), so the selector reports no failure for an unreadable file.

#### Data Model

- `FileSelectionRequest` (public sealed immutable record): the `Paths`, the `WorkingDirectory`, the `Root` of the
  patterns, the `YamlFiles` patterns, and the `Ignore` set. The lists are copied when they are assigned and are
  read-only afterwards; a null list, a null element, or a null `Ignore` is rejected at the assignment.
- `FileSelectionResult` (public sealed immutable record): the `Files` and the `Failures`, copied when the result is
  created and read-only afterwards.
- `SelectedFile` (public sealed immutable record): the `FullPath` and the `DisplayPath`.
- `FileFailure` (public sealed immutable record): the `Path` and a `Message`.
- `SelectionWalker` (internal sealed class): the state of one run, with the collected files, the failures, and the
  set of full paths already selected. It is created for one call and not shared; the result copies its lists.

#### Key Methods

**Select(request, cancellationToken)**: Selects the files.

- *Parameters*: the request and a token that cancels between directories and files.
- *Returns*: the selected files in order and the failures.
- *Preconditions*: the request is not `null`; its lists and ignore set cannot be `null` because the request rejects
  that when they are assigned.
- *Postconditions*: no file appears twice; every failure names a path.

Algorithm: (1) resolve the working directory (default: the current directory) and the root (default: the working
directory) to full paths; (2) parse the YAML file patterns into an `IgnorePatternSet`; (3) for each requested path,
or the working directory when none was given, in argument order: resolve it against the working directory; a
path that is not valid, or is neither a file nor a directory, becomes a failure; (4) a file is selected when it is
not ignored (the ignore patterns apply to the path relative to the root, and not at all outside the root), whether
or not it matches the YAML file patterns; (5) a directory is walked recursively.

Walking: entries are enumerated per directory; a directory that cannot be read becomes a failure and the walk
continues; a subdirectory that is a symbolic link is not followed (this applies to links found during the walk only: a
directory that the user named explicitly is walked even when it is itself a symbolic link, because the user chose it,
as with `find -H`; a link below it is still not followed, so a walk cannot leave the tree or loop); a subdirectory that
the ignore patterns ignore is
skipped without being walked, except when the ignore set has a negation, because a negation could re-include a file
inside it. With a negation in the set no directory is skipped, and the decision for each file below an ignored
directory is the last pattern that matches that file: a negation that matches it re-includes it, a negation that
matches only other paths does not. A file is collected when its path matches the YAML file patterns and it is not
ignored. Inside the root
both are tested against the path relative to the root; outside the root the YAML file patterns are tested against
the path relative to the named directory and nothing is ignored. The files collected for one named directory are
ordered by their path relative to that directory with ordinal comparison, then added in that order; the cancellation
token is checked before each file is added, so a cancellation after the walk is not missed.

Order and duplicates: arguments keep their order; a file that is reached again (by name, by a directory, or by a
different spelling of the same path) is not added again, so it stays at its first position. File names are compared
ignoring case on Windows and macOS and exactly elsewhere.

Display path: the path relative to the working directory with `/` separators and no leading `./`; the absolute path
with `/` separators when the file is outside the working directory.

#### Error Handling

Paths that cannot be used are data (`FileFailure`), never exceptions: a missing path, a path that cannot be normalized
(invalid characters, `ArgumentException`; an unsupported syntax, `NotSupportedException`; a path that is too long,
`PathTooLongException`, the same set that the configuration locator and loader handle), and a directory that cannot be
read (`IOException`, `UnauthorizedAccessException`). A file that was
selected is never opened here, so a file that cannot be read is not a failure of the selector; the caller that reads
it reports that. A `null` request throws `ArgumentNullException`; a null list or element is rejected when it is
assigned to the request. Cancellation throws `OperationCanceledException`.

#### Dependencies

- **IgnorePatternSet** — the YAML file patterns and the ignore patterns.
- **.NET BCL** — `Path`, `File`, `Directory`, `DirectoryInfo`, and LINQ.

#### Callers

- **YamlLinter** (linting subsystem) — selects the files for `LintFilesAsync`.
- **LintCommand** (tool) — selects the files for `--list-files`.

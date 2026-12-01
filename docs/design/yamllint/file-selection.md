## FileSelection

![FileSelection Structure](FileSelectionView.svg)

### Overview

The `FileSelection` subsystem is the part of the YamlLint library that decides which files are linted. It
contains the gitignore-style pattern matcher that the configuration uses for its ignore lists and for the YAML
file patterns, and the selector that walks the files and directories that a user names and applies those
patterns. The subsystem knows nothing about YAML content, rules, or configuration files: it receives patterns as
text and paths as strings, and returns the files to lint and the paths that failed.

The subsystem contains two units: `IgnorePatternSet` (the pattern matcher, which performs no file system access)
and `FileSelector` (the walk, the ordering, and the failure reporting).

### Interfaces

**IgnorePatternSet.Parse, IsIgnored**: The public gitignore-style matcher.

- *Type*: In-process .NET public sealed class (`IgnorePatternSet`).
- *Role*: Provider.
- *Contract*: `Parse` builds an immutable set from a block of text with one pattern per line, or from a list of
  patterns. `IsIgnored(relativePath, isDirectory)` tells whether a path relative to the root of the patterns, with
  `/` as separator, is ignored: the last pattern that matches the path or one of its parent directories decides,
  and a pattern that starts with `!` re-includes.
- *Constraints*: Immutable and safe for concurrent use. Matching is case-sensitive on every operating system.

**FileSelector.Select**: The public file selection.

- *Type*: In-process .NET public static class (`FileSelector`) with the public records `FileSelectionRequest`,
  `FileSelectionResult`, `SelectedFile`, and `FileFailure`.
- *Role*: Provider.
- *Contract*: Takes the paths a user gave (or the working directory), the working directory, the root for the
  patterns, the YAML file patterns, and the ignore patterns. Returns the selected files in a deterministic order
  with a display path for each, and a failure for each path that does not exist or is not valid and for each
  directory whose entries cannot be listed.
- *Responsibility boundary*: The selector never opens a file. Whether a selected file can be read, or decoded as
  text, is found by the caller that reads it (`YamlLinter`), which reports that failure itself. The selector's
  failures therefore only concern paths and directories.
- *Constraints*: Stateless and safe for concurrent use. Synchronous; it reads the file system and checks the
  cancellation token between directories and files, and again before each file that it adds after a walk, throwing
  `OperationCanceledException`. The request and the result are immutable: they copy the lists that they are given,
  expose them read-only, and a null list, element, or ignore set is rejected when it is assigned.

### Design

```mermaid
flowchart TD
    FileSelector --> IgnorePatternSet
```

`FileSelector` uses `IgnorePatternSet` twice: once for the YAML file patterns, where "ignored" means "selected", and
once for the ignore patterns. `IgnorePatternSet` depends on no other unit of the subsystem.

All paths are matched as relative paths with `/` as the only separator, and matching is ordinal and case-sensitive on
every operating system, so the same configuration selects the same files everywhere. The decision to follow the matching
of the library that yamllint uses for negation, so that a later pattern can re-include a file below an ignored
directory, is documented in `IgnorePatternSet`. Consequently the selector skips an ignored directory without looking
inside it only when the ignore set has no negation; when it has one, every directory is walked and the last pattern
that matches each file decides.

The subsystem uses only .NET base class library types and has no dependency on other subsystems. Its public types
are `IgnorePatternSet`, `FileSelector`, `FileSelectionRequest`, `FileSelectionResult`, `SelectedFile`, and
`FileFailure`; the compiled pattern types are internal.

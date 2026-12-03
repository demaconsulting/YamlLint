### PathHelpers

![Utilities Structure](UtilitiesView.svg)

#### Purpose

`PathHelpers` is a static utility class that provides a safe path-combination method. Its
single responsibility is to combine two path segments while verifying that the result does not
escape the base directory, protecting callers from string-level path-traversal attacks.

#### Data Model

`PathHelpers` holds no instance state. The class is `internal static` with no fields or
properties.

#### Key Methods

**SafePathCombine**: Safely combines a base path and a relative path.

- *Parameters*: `string basePath` — the base directory path, non-null and trusted (see *Trust
  assumption*); `string relativePath` — the non-null, non-rooted relative path to append.
- *Returns*: `string` — the unmodified result of `Path.Combine(basePath, relativePath)`: separators and
  `..` segments are not normalized, and the result is absolute exactly when `basePath` is absolute (a
  rooted `relativePath` is rejected, so it cannot replace the base).
- *Preconditions*: Both `basePath` and `relativePath` are non-null.
- *Postconditions*: The returned path, when resolved to absolute form, is contained within
  `basePath`.

Validation steps: (1) reject null inputs via `ArgumentNullException.ThrowIfNull`; (2) reject a rooted
`relativePath` (`Path.IsPathRooted`), because `Path.Combine` would let it replace the base, whether or not
it happens to point inside the base; (3) call
`Path.Combine(basePath, relativePath)` to produce the candidate path; (4) resolve both
`basePath` and the candidate to absolute form with `Path.GetFullPath`; (5) compute
`Path.GetRelativePath(absoluteBase, absoluteCombined)` and reject if the result equals `".."`,
starts with `".."` followed by a directory separator character, or is itself rooted (absolute);
(6) return the unmodified `combinedPath` from step 3.

A `..` segment is therefore not rejected as such: `sub/../file.txt` resolves inside the base and is
accepted, while `../file.txt` and `sub/../../file.txt` resolve outside it and are rejected.

The containment check uses `Path.GetRelativePath` rather than string inspection to handle root
paths, platform case-sensitivity, and directory-separator normalization natively. The `".."`
check treats a double-dot segment as escaping only when it is the entire relative result or is
followed by a directory separator, avoiding false positives for valid names such as `"..data"`.

**CreateParentDirectory**: Creates the folder that will hold an output file, when that folder does not exist.

- *Parameters*: `string filePath` — the output file path, absolute or relative to the current directory; not null,
  empty, or blank.
- *Returns*: `void`.
- *Postconditions*: The folder of `filePath` exists. A bare file name refers to the current folder, which already
  exists; an existing folder is left as it is.

Resolves the path with `Path.GetFullPath`, takes its folder with `Path.GetDirectoryName`, and calls
`Directory.CreateDirectory`, which creates every missing folder on the path.

#### Trust Assumption

The check is lexical and performs no file-system I/O, so it does not resolve symbolic links or reparse
points. A link below `basePath` can lead outside it when the returned path is opened. The method is
therefore a guard against traversal in *names*, not an isolation boundary: callers must pass a base
directory that they trust and that untrusted parties cannot write to. The only caller, `Validation`, passes
the temporary directory that it created itself and fixed file names.

#### Error Handling

`SafePathCombine` throws `ArgumentNullException` for null inputs. It throws `ArgumentException`
(`"Invalid path component: {relativePath}"`) when `relativePath` is rooted or the combined path escapes the base
directory. `NotSupportedException` and `PathTooLongException` may propagate from underlying BCL path operations
(`Path.Combine`, `Path.GetFullPath`). `CreateParentDirectory` throws `ArgumentNullException` for a null path and
`ArgumentException` for an empty, blank, or malformed path; `IOException` (for example when a file has the folder's
name), `UnauthorizedAccessException`, and `NotSupportedException` propagate from `Directory.CreateDirectory`. Each
caller reports them as an expected error. No logging or error accumulation is performed; callers receive exceptions
directly.

#### Dependencies

- **.NET BCL** — `Path`, `ArgumentNullException`, and related types are the only dependencies.
  No other tool units or subsystems are used.

#### Callers

- **Validation** — calls `PathHelpers.SafePathCombine` to construct log file paths and
  temporary directory paths during self-validation test execution, and `CreateParentDirectory` before it writes
  the results file.
- **Context** — calls `CreateParentDirectory` before it opens the log file.

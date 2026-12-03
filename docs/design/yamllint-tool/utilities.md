## Utilities

![Utilities Structure](UtilitiesView.svg)

### Overview

The `Utilities` subsystem provides shared utility functions for the YamlLint Tool. It
supplies reusable, independently testable helpers consumed by other subsystems. Its primary
responsibility is safe file-path manipulation, protecting callers from path-traversal
vulnerabilities when constructing paths from caller-supplied inputs. The `Utilities` subsystem
contains one unit: `PathHelpers`.

### Interfaces

**PathHelpers.SafePathCombine**: Combines a base path and a relative path, rejecting any result
that escapes the base directory.

- *Type*: In-process .NET static method.
- *Role*: Provider.
- *Contract*: Accepts `string basePath` and `string relativePath`. Returns the combined path
  produced by `Path.Combine(basePath, relativePath)`, unmodified, after verifying that `relativePath` is
  not rooted and that the resolved result remains within `basePath`. A `..` segment that stays inside
  `basePath` is accepted. The result is absolute exactly when `basePath` is absolute.
- *Constraints*: Throws `ArgumentNullException` for null inputs; throws `ArgumentException`
  when `relativePath` is rooted or the combined path escapes the base directory; may propagate
  `NotSupportedException` or `PathTooLongException` from underlying BCL path operations. The check is
  lexical: symbolic links below the base are not resolved, so callers pass a trusted base directory.

**PathHelpers.CreateParentDirectory**: Creates the missing folders of an output file path.

- *Type*: In-process .NET static method.
- *Role*: Provider.
- *Contract*: Accepts the path of an output file and creates every missing folder on it; an existing folder is left
  as it is.
- *Constraints*: Throws `ArgumentNullException` or `ArgumentException` for a null, empty, blank, or malformed path,
  and `IOException`, `UnauthorizedAccessException`, or `NotSupportedException` when a folder cannot be created.

### Design

The `Utilities` subsystem contains only the `PathHelpers` unit. It has no dependencies on other
tool units or subsystems; it uses only .NET BCL types (`Path`, `ArgumentNullException`).

`PathHelpers.SafePathCombine` is a pure utility method: it performs no file-system I/O, holds
no state, and throws immediately on invalid input. All calls to `SafePathCombine` in the
codebase originate from the `SelfTest` subsystem (`Validation`), which uses it to construct
log and result file paths inside temporary directories created during self-validation test
execution. `CreateParentDirectory` is called by `Context` before it opens the log file and by `Validation`
before it writes the results file, so every output file of the tool can be written into a folder that does not exist
yet.

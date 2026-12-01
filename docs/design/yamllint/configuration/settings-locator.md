### SettingsLocator

![Configuration Structure](ConfigurationView.svg)

#### Purpose

`SettingsLocator` finds the configuration file that applies to a directory, so that a user can run the linter
from anywhere in a project and get the project's configuration.

#### Data Model

The unit has no state beyond the fixed list of file names, which is public as `FileNames`: `.yamllint`,
`.yamllint.yaml`, and `.yamllint.yml`, in the order in which they are tried within one directory. The list is a
read-only wrapper around a private array, so a caller cannot change the search order by casting it.

#### Key Methods

**Find(startDirectory)**: Finds the nearest configuration file.

- *Parameters*: the directory to start in; a relative path is resolved against the current directory.
- *Returns*: the full path of the file, or `null`.
- *Preconditions*: the argument is neither `null` nor empty.
- *Postconditions*: when a file is returned, it exists and is a file, not a directory.

Algorithm: (1) resolve the start directory to a full path; a path that cannot be resolved gives `null`; (2) a
directory that does not exist gives `null`; (3) for the directory and then each parent up to the file system root,
try the three names in order and return the first that exists as a file. The search does not stop at the user's
home directory, as yamllint's does, and does not consult an environment variable or a user-level configuration:
the behavior is the same on every machine, which keeps results reproducible.

#### Error Handling

The contract for the inputs is fixed, and each case has exactly one outcome:

| Input | Outcome |
| :--- | :--- |
| `null` | `ArgumentNullException` |
| the empty string | `ArgumentException` |
| a path that is not valid (for example one that holds a null character, or that is too long) | `null`, no exception |
| a valid path of a directory that does not exist | `null`; its parents are not searched |
| a valid relative path | resolved against the current directory; the result is a full path |
| a valid directory with no configuration in it or in any parent | `null` |

A caller error (`null` or empty) is an exception because a search that finds nothing would hide it; every other
input is a search that finds nothing, so callers need no `try` block. File existence checks do not throw.

#### Dependencies

- **.NET BCL** — `Path`, `File`, and `Directory`.

#### Callers

- **LintCommand** (tool) — discovers the configuration when none is named.
- Applications that embed the library.

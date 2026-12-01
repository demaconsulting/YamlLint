### SettingsLocator

![Configuration Structure](ConfigurationView.svg)

#### Purpose

`SettingsLocator` finds the configuration file that applies to a directory, so that a user can run the linter
from anywhere in a project and get the project's configuration.

#### Data Model

The unit has no state beyond the fixed list of file names, which is public as `FileNames`: `.yamllint`,
`.yamllint.yaml`, and `.yamllint.yml`, in the order in which they are tried within one directory.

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

A `null` or empty argument throws `ArgumentNullException` or `ArgumentException`. A path that is not valid, or a
directory that does not exist, is not an error: the result is `null`. File existence checks do not throw.

#### Dependencies

- **.NET BCL** — `Path`, `File`, and `Directory`.

#### Callers

- **LintCommand** (tool, added with the tool changes) — discovers the configuration when none is named.
- Applications that embed the library.

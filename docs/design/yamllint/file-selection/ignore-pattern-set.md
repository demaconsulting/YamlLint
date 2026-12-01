### IgnorePatternSet

![FileSelection Structure](FileSelectionView.svg)

#### Purpose

`IgnorePatternSet` is a matcher for gitignore-style patterns. Configuration uses it for the `ignore` setting, for
the per-rule `ignore` setting, and for the `yaml-files` patterns; the file selector uses it to decide which files
and directories are selected. It exists so that the same notation gives the same selection as in yamllint, and it
is written locally because the common globbing libraries do not implement the gitignore rules (anchoring, trailing
slashes, negation, and parent directories).

#### Data Model

- `IgnorePatternSet` (public sealed immutable class): the ordered list of compiled `IgnorePattern` values, the
  effective pattern lines (`Patterns`), `IsEmpty`, and an internal `HasNegation`.
- `IgnorePattern` (internal sealed immutable class): the compiled segments of one pattern, whether it negates, and
  whether it applies to directories only.
- `GlobSegment` (internal sealed immutable class): either the recursive wildcard `**` or a glob that matches one
  path segment, compiled to tokens (literal, any character, star, character class).

Invariants: a set never holds blank lines or comments; a pattern has at least one segment; no two recursive
wildcards are adjacent.

#### Key Methods

**Parse(block) and Parse(patterns)**: Build a set. The list form splits each element at line feeds, so both forms
give the same set for the same lines.

Algorithm for one line: (1) remove a trailing carriage return and the trailing spaces that are not escaped by an
odd number of backslashes; (2) skip the line when it is empty or starts with `#` (an escaped `\#` is a pattern);
(3) a leading `!` marks a negation; (4) an unescaped trailing `/` marks a directory-only pattern and is removed;
(5) the pattern is anchored to the root when a `/` remains at its start or in its middle, otherwise the recursive
wildcard is prepended so that it matches at any depth; (6) split at unescaped `/`, dropping empty segments, and
compile each segment; adjacent recursive wildcards collapse into one; (7) a line without segments (for example `/`
or `!`) has no effect.

**GlobSegment.Compile / Matches**: A segment compiles to tokens: `*` (any run of characters, consecutive stars
collapse), `?` (one character), `[...]` (a class with ranges, negation by `!` or `^`, a leading `]` as a member,
backslash escapes, and the POSIX names such as `[:digit:]`), and a literal for every other character; a backslash
makes the next character a literal and an unterminated `[` is a literal. Matching works on Unicode code points, so a
character outside the Basic Multilingual Plane is one character, and uses an iterative loop with one backtrack
point for the most recent star. The text `**` as a whole segment compiles to the recursive wildcard.

**IgnorePattern.Matches(segments, isDirectory)**: A pattern matches a path when it matches the first `k` segments
for some `k` from 1 to the number of segments; a `k` smaller than the number of segments stands for a parent
directory (always a directory), and for `k` equal to the number of segments a directory-only pattern needs
`isDirectory`. Matching segments is a recursive comparison in which a recursive wildcard matches any number of
segments, but at least one at the end of a pattern, so that `abc/**` matches what is inside `abc` and not `abc`
itself.

**IsIgnored(relativePath, isDirectory)**: Splits the path at `/` (dropping empty and `.` segments; a trailing `/` marks
a directory), then finds the last pattern that matches. The path is ignored when that pattern is not a negation. Because
every parent directory is tried, a pattern for a directory covers everything below it, and a later negation can
re-include a file below it, as the yamllint documentation shows with `/bin/` followed by `!/bin/*.lint-me-anyway.yaml`;
git itself does not allow that, so the behavior follows the matching of the library that yamllint uses, on purpose.

#### Error Handling

There are no pattern errors: every text is a valid pattern file (an unterminated bracket is an ordinary character,
a trailing backslash is an ordinary character, and a line without effect is skipped). `null` arguments throw
`ArgumentNullException`.

#### Dependencies

- **.NET BCL** — strings, `Rune`, and LINQ. The unit depends on no other unit.

#### Callers

- **FileSelector** — matches the YAML file patterns and the ignore patterns.
- **SettingsLoader** (configuration subsystem, added with the loader) — parses the `ignore` and `yaml-files`
  settings.
- **DocumentLinter** (linting subsystem, added with the engine) — applies the per-rule `ignore` setting.

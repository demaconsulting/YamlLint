### IgnorePatternSet

#### Verification Approach

`IgnorePatternSet` is verified with unit tests in `IgnorePatternSetTests.cs`. The unit depends only on the .NET base
class library and performs no file system access, so no mocking is required. The grammar is verified with
table-driven theories: each row is one pattern block, one path, and the expected decision, and the theories are
grouped by the part of the grammar that they exercise (syntax, negation, anchoring, directories, wildcards,
character classes, and escapes). The rows follow the examples of the gitignore documentation and the yamllint
documentation, including the re-inclusion example that yamllint documents. Each theory parses its block in a
slightly different but equivalent form (plain, as a list, with a trailing comment, with Windows line endings, with
a leading comment or blank line), so the equivalence of those forms is verified at the same time.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Blank lines and comments are skipped; escaped leading `#` and `!` are ordinary; trailing spaces are removed unless
  escaped; both line-ending styles work; a block and a list give the same set.
- The last matching pattern decides, and a negation re-includes a path, also below an ignored directory.
- A slash at the start or middle anchors a pattern to the root; a pattern without one matches at any depth.
- A trailing slash restricts a pattern to directories; a pattern for a directory covers everything below it.
- `*` and `?` do not cross a slash; `**` matches any number of directories and, at the end of a pattern, everything
  inside; classes, ranges, negation, POSIX names, escapes, and unterminated brackets behave as in gitignore;
  matching is case-sensitive and counts a character outside the Basic Multilingual Plane once.
- Many threads get the same decisions from one set.

#### Test Scenarios

**IgnorePatternSet_IsIgnored_Syntax_MatchesExpected**: Blank lines, comments, escaped leading characters, trailing
spaces, line endings, and lines without effect behave as the grammar says. This scenario is tested by
`IgnorePatternSet_IsIgnored_Syntax_MatchesExpected`.

**IgnorePatternSet_IsIgnored_Negation_LastMatchingPatternDecides**: Negation, the order of patterns, and
re-inclusion below an ignored directory give the expected decisions. This scenario is tested by
`IgnorePatternSet_IsIgnored_Negation_LastMatchingPatternDecides`.

**IgnorePatternSet_IsIgnored_Anchoring_MatchesExpected**: Patterns with and without a leading or middle slash match
at the expected depths. This scenario is tested by `IgnorePatternSet_IsIgnored_Anchoring_MatchesExpected`.

**IgnorePatternSet_IsIgnored_Directories_TrailingSlashAndParents**: Directory-only patterns need a directory, and a
matching parent directory ignores everything below it. This scenario is tested by
`IgnorePatternSet_IsIgnored_Directories_TrailingSlashAndParents`.

**IgnorePatternSet_IsIgnored_TrailingSlashPath_IsTreatedAsDirectory**: A tested path with a trailing slash is a
directory. This scenario is tested by `IgnorePatternSet_IsIgnored_TrailingSlashPath_IsTreatedAsDirectory`.

**IgnorePatternSet_IsIgnored_Wildcards_MatchExpected**: `*`, `?`, and `**` in all positions, case sensitivity, and
characters outside the Basic Multilingual Plane. This scenario is tested by
`IgnorePatternSet_IsIgnored_Wildcards_MatchExpected`.

**IgnorePatternSet_IsIgnored_CharacterClasses_MatchExpected**: Lists, ranges, negation with `!` and `^`, a leading
`]`, a trailing `-`, POSIX names, escapes inside a class, reversed ranges, and unterminated brackets. This scenario
is tested by `IgnorePatternSet_IsIgnored_CharacterClasses_MatchExpected`.

**IgnorePatternSet_IsIgnored_Escapes_MakeNextCharacterOrdinary**: A backslash makes the following wildcard or
bracket ordinary, and a trailing backslash is ordinary. This scenario is tested by
`IgnorePatternSet_IsIgnored_Escapes_MakeNextCharacterOrdinary`.

**IgnorePatternSet_Empty_IgnoresNothing**: The empty set ignores nothing and reports that it is empty. This
scenario is tested by `IgnorePatternSet_Empty_IgnoresNothing`.

**IgnorePatternSet_Parse_OnlyBlankAndComments_IsEmpty**: A block without patterns is empty. This scenario is tested
by `IgnorePatternSet_Parse_OnlyBlankAndComments_IsEmpty`.

**IgnorePatternSet_Patterns_ListsEffectiveLinesInOrder**: The pattern list holds the effective lines in order. This
scenario is tested by `IgnorePatternSet_Patterns_ListsEffectiveLinesInOrder`.

**IgnorePatternSet_Parse_ListAndBlock_BehaveTheSame**: A list and a block with the same lines give the same
patterns and decisions. This scenario is tested by `IgnorePatternSet_Parse_ListAndBlock_BehaveTheSame`.

**IgnorePatternSet_HasNegation_ReflectsNegationPatterns**: Only a set with a negation pattern reports a negation.
This scenario is tested by `IgnorePatternSet_HasNegation_ReflectsNegationPatterns`.

**IgnorePatternSet_IsIgnored_ConcurrentUse_GivesSameDecisions**: Parallel use gives the sequential decisions. This
scenario is tested by `IgnorePatternSet_IsIgnored_ConcurrentUse_GivesSameDecisions`.

**IgnorePatternSet_NullArguments_ThrowArgumentNullException**: `null` arguments are rejected. This scenario is
tested by `IgnorePatternSet_NullArguments_ThrowArgumentNullException`.

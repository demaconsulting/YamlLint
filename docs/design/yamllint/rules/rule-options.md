### RuleOptions

![Rules Structure](RulesView.svg)

#### Purpose

`RuleOptions` holds the typed value of a rule option and the helper that a rule uses to read and validate its
options. The value type lets configuration loading stay independent of the individual rules; the reader lets
every rule validate its options in the same way and report all problems at once.

#### Data Model

- `OptionKind` (public enumeration): `Boolean`, `Integer`, `Text`, `List`.
- `OptionValue` (public sealed immutable class): the kind, the content (a flag, an `int`, a `string`, or a copied
  array of strings), and the optional 1-based `Line` and `Column` where the value was written. Equality compares
  kind and content only; the position is not part of equality. Invariants: text is never `null`, list items are
  never `null`, and a position is either absent or both parts are at least 1. The list content is held as a
  read-only collection over a private copy, so `TryGetList` cannot be used to change the value by casting.
- `ForbidMode` (internal enumeration): `No`, `All`, and `NonEmpty`, the value of the option `forbid` of the rules for
  braces and brackets.
- `RuleOptionProblem` (internal record): the option name (empty for a problem with the rule as a whole) and the
  message.
- `OptionReader` (internal sealed class): the explicitly set options, and the list of problems found so far.
- `PatternSet` (internal sealed class): the compiled regular expressions of a list option and whether any of them
  matches anywhere in a text. `Empty` is the set without a pattern, `Count` the number of patterns, and `MatchTimeout`
  (two seconds) the time limit of one search.

#### Key Methods

**OptionValue factories** (`Boolean`, `Integer`, `Text`, `List`): Create a value of one kind; `Text` and `List`
reject `null`, and `List` copies its items so that later changes of the source do not change the value.

**OptionValue.WithPosition(line, column)**: Returns a copy of the value with a source position; the original is
unchanged. Throws `ArgumentOutOfRangeException` for a line or column below 1.

**OptionValue.TryGet\***: Return `true` and the content when the kind matches; otherwise `false` and a neutral
value (`false`, `0`, the empty text, or an empty list).

**OptionReader constructor**: Takes the explicitly set options and the option names that the rule supports.
It reports every option whose name is not supported, in ordinal order, with a message that lists the supported
names or says that the rule has no options. Names are case-sensitive.

**OptionReader.ReadFlowForbid(name)**: Reads the option that says which flow collections a rule forbids. A boolean gives
`All` for `true` and `No` for `false`; the text `non-empty`, compared case-sensitively, gives `NonEmpty`; the default
when the option is not set is `No`. Any other value (a number, other text, a quoted `true`, or a list) adds a problem
that says `option "name" must be true, false, or non-empty` and gives `No`.

**OptionReader.ReadIntegerOrWord(name, default, word, minimum)**: Reads an option that is a whole number of at least
`minimum` or one word. A whole number gives the number, the word (compared case-sensitively) gives `null`, and the
default (a number or `null`) is returned when the option is not set. Any other value (a boolean, other text, the word in
another case, a quoted number, a number below the minimum, or a list) adds a problem that says
`option "name" must be a whole number of at least N or word` and gives the default.

**OptionReader.ReadBooleanOrWord(name, default, words)**: Reads an option that is a boolean or one of some words. A
boolean gives `true` or `false` as text, a word (compared case-sensitively) gives the word, and the default is returned
when the option is not set. Any other value (a number, other text, a word in another case, a quoted `true`, or a list)
adds a problem that says `option "name" must be true, false, or one of: words` and gives the default.

**OptionReader.ReadBoolean / ReadInteger / ReadChoice / ReadList**: Return the explicitly set value, or the
default when the option is not set. When the value has the wrong kind, or an integer is outside the inclusive
range, or a text is not one of the choices, they add a problem that names the option and what is accepted and
return the default. Reading never throws for bad values. The problems are exposed through `Problems`.

**OptionReader.ReadChoiceList(name, default, choices)**: Reads a list option whose items must all be among a fixed set
of choices, compared case-sensitively. It returns the list that is set (the empty list included), or the default when
the option is not set. A value that is not a list, or a list with an item that is not a choice, adds a problem that says
`option "name" must be a list of values from:` and the choices, and gives the default.

**OptionReader.ReadFlagOrKeyword(name, defaultFlag, keyword)**: Reads an option that is a boolean or one keyword, such
as `true`, `false`, or `only-when-needed`. It returns the flag and `false` for a boolean, `false` and `true` for the
keyword (compared case-sensitively), and the default flag and `false` when the option is not set. Any other value (a
number, other text, a quoted `true`, the keyword in another case, or a list) adds a problem that says
`option "name" must be true, false, or keyword` and gives the default flag.

**OptionReader.ReadPatterns(name)**: Reads a list of text values with `ReadList` and compiles each entry as a regular
expression (.NET syntax, culture invariant, with the time limit of `PatternSet`). It returns the `PatternSet` of the
valid entries in the order written, which is empty when the option is not set or is empty. An entry that cannot be
compiled adds a problem that says `option "name" contains an invalid regular expression: "entry"`; a value that is not a
list adds the problem of `ReadList`.

**OptionReader.AddProblem(name, message)**: Adds a problem for an option that the individual readers cannot see, after
the problems found so far. A `null` name or message throws `ArgumentNullException`.

**PatternSet.IsMatch(text)**: `true` when any pattern matches anywhere in the text. A pattern that runs over its time
limit is treated as not matching and the next pattern is tried, so that a pattern that backtracks without end cannot
stop the linter. The empty set never matches. A `null` text throws `ArgumentNullException`.

#### Error Handling

Bad option values are reported as `RuleOptionProblem` entries, never thrown, so that a configuration with several
mistakes is reported completely. Programming errors throw: `ArgumentNullException` for `null` arguments of the
factories, the constructor, `AddProblem`, and `PatternSet`, and `ArgumentOutOfRangeException` for a position below 1.

#### Dependencies

- **.NET BCL** — `HashCode`, `StringComparer`, `CultureInfo`, `Regex`, and LINQ. The unit depends on no other unit.

#### Callers

- **RuleCatalog** — `RuleCreation.FromReader` completes the creation of a rule from a reader.
- Each rule unit — creates an `OptionReader` in its descriptor's factory to read its options.
- **SettingsLoader** (configuration subsystem) — creates `OptionValue` instances from
  YAML nodes and records their positions.

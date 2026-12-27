## Rules

![Rules Structure](RulesView.svg)

### Overview

The `Rules` subsystem is the part of the YamlLint library that knows what a lint rule is. It defines the
contract that every rule follows, the catalog of rule names that yamllint defines, the typed values and the
reader that rules use for their options, and the line and token views of a document that the rules check. Rules know
nothing about severity levels, files, configuration, or ignore patterns: they receive a
document and report findings with a line, a column, and a message. The linting engine adds the level, the file,
and the rule identifier.

The subsystem contains the units `RuleCatalog` (the catalog, the rule contract, and the creation of rules from options),
`RuleOptions` (the option values and the option reader), `SourceDocument` (the line view of a text, and the conversion
of an offset into a position), `TokenStream` (the token view of a text), `PyYamlStrictness` (the text that PyYAML
rejects and the YAML reader accepts, with the position and the reason of PyYAML), `TokenSpacing` (the measurement of the
space between two tokens that several rules share, with the edit that fixes it), `FlowCollectionRule` (the algorithm and
the options that the rules for braces and brackets share), `FixableRule` (the contract that lets a rule fix its
findings: the fix, the edit, the context, the phase, the safety, the data relaxation, and the fixability), `FixEdits`
(the edits that several fixes share and the lines of block scalar content), `ScalarResolver` (the YAML 1.1 and YAML 1.2
value of a plain scalar), `LineWrapper` (the wrapping policy of the fix of long lines), `PlainScalarScanner` (the plain
scalars of a document, with the context that the rules for truthy, octal, and float values share), `MappingKeyReader`
(the mappings of a document and the keys of their entries, which the rules for repeated and unordered keys share),
`MappingEntryLayout` (the text that each entry of a mapping occupies, and the edits that reorder entries),
`ScalarQuoting` (the decision whether a string needs quotes to keep its value), and one unit for each implemented rule:
`TrailingSpacesRule`, `NewLineAtEndOfFileRule`, `NewLinesRule`, `LineLengthRule`, `EmptyLinesRule`, `DocumentStartRule`,
`DocumentEndRule`, `ColonsRule`, `CommasRule`, `HyphensRule`, `IndentationRule`, `BracesRule`, `BracketsRule`,
`CommentsRule`, `CommentsIndentationRule`, `TruthyRule`, `OctalValuesRule`, `FloatValuesRule`, `EmptyValuesRule`,
`AnchorsRule`, `KeyDuplicatesRule`, `KeyOrderingRule`, and `QuotedStringsRule`. Each rule is a class that implements the
rule contract plus one entry in the catalog, so adding a rule is a local change. The first five rules read lines, and
the last eighteen read the tokens and comments of the document.

### Interfaces

**RuleCatalog.RuleIds, ImplementedRuleIds, IsKnown, IsImplemented**: The public description of which rules
exist.

- *Type*: In-process .NET public static class (`RuleCatalog`).
- *Role*: Provider.
- *Contract*: `RuleIds` lists the 23 rule names that yamllint defines in ordinal order; `ImplementedRuleIds`
  lists the subset that this version checks; `IsKnown` and `IsImplemented` test a name case-sensitively and
  return `false` for `null`.
- *Constraints*: Stateless and safe for concurrent use. The lists are fixed for a release and are read-only views
  that cannot be changed by casting them to an array or list.

**OptionValue**: The public, immutable, typed value of a rule option.

- *Type*: In-process .NET public sealed class with the public enumeration `OptionKind`.
- *Role*: Provider.
- *Contract*: Created through the factories `Boolean`, `Integer`, `Text`, and `List`; read through `Kind` and the
  `TryGet*` accessors; carries the optional `Line` and `Column` where the value was written (set with
  `WithPosition`, which returns a copy). Values are equal when kind and content are equal.
- *Constraints*: Immutable and safe for concurrent use. A list value is copied on creation and returned as a
  read-only view that cannot be changed by casting.

**RuleCatalog.Create, ILintRule, RuleCreation, RuleDescriptor**: The internal creation contract used by the
configuration loader and the linting engine.

- *Type*: In-process .NET internal members.
- *Role*: Provider.
- *Contract*: `Create(id, options)` returns a `RuleCreation` that holds the created `ILintRule`, or every
  `RuleOptionProblem` found in the options, or neither when the rule is known but not implemented (its options
  are then accepted without validation). `ILintRule.Check` returns the findings of one document.
- *Constraints*: `Create` throws `ArgumentException` for a name that is not a rule name that yamllint defines;
  callers validate names first.

**RuleCatalog.GetFixability, GetFixSafety, RuleFixability, FixSafety**: The public statement of how much of what a rule
reports can be fixed, and whether a plain fix run applies the fixes.

- *Type*: In-process .NET public static methods of `RuleCatalog` and the public enumerations `RuleFixability` and
  `FixSafety`.
- *Role*: Provider.
- *Contract*: `GetFixability(id)` returns `None`, `Partial`, or `Full` for an implemented rule, as its descriptor states
  it, and `None` for any other name, for `null`, and for a rule that is not implemented. `GetFixSafety(id)` returns
  `Unsafe` for the rules whose fixes change how a value is written or the order of keys (`truthy`, `octal-values`,
  `float-values`, and `key-ordering`), which are applied only when the caller enables the unsafe fixes, and `Safe` for
  every other name, including a rule without a fix such as `key-duplicates`, for `null`, and for unknown names.
- *Constraints*: Stateless and safe for concurrent use.

**IFixableRule, RuleFix, TextEdit, FixContext, FixPhase, DataRelaxation**: The internal contract of a rule that can fix
its findings.

- *Type*: In-process .NET internal interface, records, and enumerations.
- *Role*: Provider (to the rules) and consumer (the linting and fixing engines).
- *Contract*: `Analyze(document, context)` yields one `RuleFix` for each finding that `Check` reports, with the edits
  that remove it against the text that was checked; a finding that cannot be fixed has no edits. `Phase` orders the
  fixes (content, layout, wrapping), `Safety` tells whether the fixes are applied by default, and `Relaxation` declares
  the differences of the loaded data that the fixes of an unsafe rule may cause on purpose; a safe rule declares none.
- *Constraints*: Implementations are immutable and safe for concurrent use and perform no I/O.

**SourceDocument.Create, Tokens, GetPosition**: The internal views of a text.

- *Type*: In-process .NET internal static factory and members.
- *Role*: Provider.
- *Contract*: `Create` returns the numbered lines of a text, each with its text, terminator, and length in code
  points. `Tokens` returns the `TokenStream` of the text: the tokens and comments that the YAML scanner reads, each with
  an exact extent (offset, line, and column), and the failure of the scanner, if any. `GetPosition` converts an
  offset into the text to a line and column.
- *Constraints*: `Create` throws `ArgumentNullException` for `null` text. The text must not start with a byte order
  mark. `Tokens` never throws for text that is not well-formed YAML, is created once per document, and is safe for
  concurrent use. `GetPosition` throws `ArgumentOutOfRangeException` for an offset outside the text.

### Design

```mermaid
flowchart TD
    RuleCatalog --> RuleOptions
    RuleCatalog --> SourceDocument
    RuleCatalog --> TrailingSpacesRule
    RuleCatalog --> NewLineAtEndOfFileRule
    RuleCatalog --> NewLinesRule
    RuleCatalog --> LineLengthRule
    RuleCatalog --> EmptyLinesRule
    RuleCatalog --> DocumentStartRule
    RuleCatalog --> DocumentEndRule
    RuleCatalog --> BracesRule
    RuleCatalog --> BracketsRule
    RuleCatalog --> CommentsRule
    RuleCatalog --> CommentsIndentationRule
    RuleCatalog --> ColonsRule
    RuleCatalog --> CommasRule
    RuleCatalog --> HyphensRule
    RuleCatalog --> IndentationRule
    RuleCatalog --> TruthyRule
    RuleCatalog --> OctalValuesRule
    RuleCatalog --> FloatValuesRule
    RuleCatalog --> EmptyValuesRule
    RuleCatalog --> AnchorsRule
    RuleCatalog --> KeyDuplicatesRule
    RuleCatalog --> KeyOrderingRule
    RuleCatalog --> QuotedStringsRule
    SourceDocument --> TokenStream
    TokenStream --> SourceDocument
    TokenStream --> SharpYaml
    TokenStream --> PyYamlStrictness
    PyYamlStrictness --> SourceDocument
    PyYamlStrictness --> TokenStream
    TrailingSpacesRule --> RuleOptions
    TrailingSpacesRule --> SourceDocument
    NewLineAtEndOfFileRule --> RuleOptions
    NewLineAtEndOfFileRule --> SourceDocument
    NewLinesRule --> RuleOptions
    NewLinesRule --> SourceDocument
    LineLengthRule --> RuleOptions
    LineLengthRule --> SourceDocument
    EmptyLinesRule --> RuleOptions
    EmptyLinesRule --> SourceDocument
    DocumentStartRule --> RuleOptions
    DocumentStartRule --> SourceDocument
    DocumentStartRule --> TokenStream
    DocumentEndRule --> RuleOptions
    DocumentEndRule --> SourceDocument
    DocumentEndRule --> TokenStream
    ColonsRule --> RuleOptions
    ColonsRule --> SourceDocument
    ColonsRule --> TokenStream
    ColonsRule --> TokenSpacing
    CommasRule --> RuleOptions
    CommasRule --> SourceDocument
    CommasRule --> TokenStream
    CommasRule --> TokenSpacing
    HyphensRule --> RuleOptions
    HyphensRule --> SourceDocument
    HyphensRule --> TokenStream
    HyphensRule --> TokenSpacing
    IndentationRule --> RuleOptions
    IndentationRule --> SourceDocument
    IndentationRule --> TokenStream
    TokenSpacing --> TokenStream
    BracesRule --> FlowCollectionRule
    BracesRule --> TokenStream
    BracketsRule --> FlowCollectionRule
    BracketsRule --> TokenStream
    FlowCollectionRule --> RuleOptions
    FlowCollectionRule --> SourceDocument
    FlowCollectionRule --> TokenStream
    FlowCollectionRule --> TokenSpacing
    CommentsRule --> RuleOptions
    CommentsRule --> SourceDocument
    CommentsRule --> TokenStream
    CommentsRule --> TokenSpacing
    CommentsIndentationRule --> RuleOptions
    CommentsIndentationRule --> SourceDocument
    CommentsIndentationRule --> TokenStream
    RuleCatalog --> FixableRule
    FixableRule --> SourceDocument
    TrailingSpacesRule --> FixEdits
    DocumentStartRule --> FixEdits
    DocumentEndRule --> FixEdits
    ColonsRule --> FixEdits
    HyphensRule --> FixEdits
    FixEdits --> FixableRule
    TokenSpacing --> FixableRule
    LineLengthRule --> LineWrapper
    LineWrapper --> FixableRule
    LineWrapper --> ScalarResolver
    LineWrapper --> TokenStream
    LineWrapper --> SharpYaml
    PlainScalarScanner --> SourceDocument
    PlainScalarScanner --> TokenStream
    TruthyRule --> RuleOptions
    TruthyRule --> SourceDocument
    TruthyRule --> PlainScalarScanner
    OctalValuesRule --> RuleOptions
    OctalValuesRule --> SourceDocument
    OctalValuesRule --> PlainScalarScanner
    FloatValuesRule --> RuleOptions
    FloatValuesRule --> SourceDocument
    FloatValuesRule --> PlainScalarScanner
    EmptyValuesRule --> RuleOptions
    EmptyValuesRule --> SourceDocument
    EmptyValuesRule --> TokenStream
    MappingKeyReader --> TokenStream
    MappingEntryLayout --> MappingKeyReader
    MappingEntryLayout --> SourceDocument
    AnchorsRule --> RuleOptions
    AnchorsRule --> SourceDocument
    AnchorsRule --> TokenStream
    KeyDuplicatesRule --> RuleOptions
    KeyDuplicatesRule --> SourceDocument
    KeyDuplicatesRule --> TokenStream
    KeyDuplicatesRule --> MappingKeyReader
    KeyOrderingRule --> RuleOptions
    KeyOrderingRule --> SourceDocument
    KeyOrderingRule --> TokenStream
    KeyOrderingRule --> MappingKeyReader
    KeyOrderingRule --> MappingEntryLayout
    QuotedStringsRule --> RuleOptions
    QuotedStringsRule --> SourceDocument
    QuotedStringsRule --> TokenStream
    QuotedStringsRule --> ScalarQuoting
    QuotedStringsRule --> LineWrapper
    ScalarQuoting --> SharpYaml
```

`RuleCatalog` is the only unit that other subsystems use to obtain rules. It depends on `RuleOptions` (the creation
result carries option problems, and rules are created from option values), on `SourceDocument` (the rule contract takes
a document), and on the descriptor of each implemented rule. `RuleOptions` does not depend on any other unit of the
subsystem. `SourceDocument` and `TokenStream` depend on each other: the document owns its token view and creates it on
first use, and the token view uses the text and the position conversion of the document. `TokenStream` asks
`PyYamlStrictness` for the place where the scanner of PyYAML would stop on text that the scanner of the library reads,
and `PyYamlStrictness` reads the tokens and the text through the types of `TokenStream` and `SourceDocument`. Each rule
unit implements the contract of `RuleCatalog`, reads its options through `RuleOptions`, and checks a `SourceDocument`;
the rules for colons, commas, and hyphens, and `FlowCollectionRule`, measure the space between tokens with
`TokenSpacing`, which depends on `TokenStream` for the tokens. `IndentationRule` reads the tokens and the text of the
document, and also gives the indentation that it expects for every line to the library, for a fix. `BracesRule` and
`BracketsRule` derive from `FlowCollectionRule`, which holds their algorithm and options. The comment rules read the
comment view of `TokenStream` and the tokens around each comment; `CommentsIndentationRule` also reads the lines of
`SourceDocument`. `TruthyRule`, `OctalValuesRule`, and `FloatValuesRule` read the plain scalars through
`PlainScalarScanner`, which reads the text and the tokens, and `EmptyValuesRule` reads the kinds of neighboring tokens
from `TokenStream`. The four value rules also give, through an internal `FindValues` method, the exact span of the text
of each finding and the canonical replacement text that a fix writes there (`ValueEdit`, `ValueFinding`), and their fix
is that replacement: `TruthyRule` writes `true` or `false` (or the first allowed word of the same meaning, or the tagged
boolean), `OctalValuesRule` writes the value that YAML 1.1 loads and has no fix for a number in a `%YAML 1.2` document,
`FloatValuesRule` writes the decimal with a zero or without an exponent only when `ScalarResolver` says that YAML 1.1
loads the same value, and `EmptyValuesRule` inserts ` null` except for the key of `{key:}`, which the scanner reads with
its colon. The fixes of the first three are unsafe: they keep the value that YAML 1.1 loads, but a YAML 1.2 loader may
read the new spelling differently (`yes` is text there), so they are applied only with the unsafe fixes and declare the
`Yaml12Values` relaxation; `null` is the value of an empty value under both schemas, so the fix of `EmptyValuesRule` is
safe. `KeyDuplicatesRule` and `KeyOrderingRule` read the mappings and keys of the token view through `MappingKeyReader`.
`KeyDuplicatesRule` only reports a repeated key: it is not an `IFixableRule`, because no way to resolve a repeated key
keeps the data. `KeyOrderingRule` sorts the entries of a mapping with their comments, builds its edits with
`MappingEntryLayout`, and, because the order of keys is a choice of the author, has an unsafe fix that declares the
`KeyOrder` relaxation, in the layout phase. `AnchorsRule` reads the anchors and aliases itself and renames a duplicated
anchor with its aliases or removes an unused one, and `QuotedStringsRule` decides with `ScalarQuoting` whether a string
needs quotes and writes the new spelling with the one-line writers of `LineWrapper`; both keep the data under YAML 1.1
and YAML 1.2, so `QuotedStringsRule` keeps the quotes of a string whose plain spelling is another type under either
schema (`'1e3'`). `ScalarQuoting` scans a candidate
text with the YAML scanner, so it uses SharpYaml too. `IndentationRule` re-indents lines with `IndentationLineMover`
and `IndentationShifts`, leaving the lines of block scalars to `BlockScalarLines`. Every rule states `Full` when every
finding has a fix and `Partial` when some kinds of finding stay without one.

A rule becomes fixable by implementing `IFixableRule`, which extends `ILintRule`: its one analysis yields every finding
together with the edits that remove it, and its `Check` returns the findings of that analysis, so the report and the fix
cannot disagree. The edits refer to the text that was checked, so the fixes of many rules can be collected and applied
together by the `Fixing` subsystem, which also decides by the data that the text loads to whether a fix may stay. The
helpers that fixes share are in `TokenSpacing` (the edit of a gap), `FixEdits` (the removal of a marker, the move of a
block, and the lines of block scalar content), and `LineWrapper` (the shortening of long lines, with `ScalarResolver` to
keep the type of a plain scalar under both schemas). A rule states in its descriptor how much of what it reports it can
fix and whether its fixes are safe or unsafe; a rule that has no fix states none, and the design of the `Fixing`
subsystem lists what making such a rule fixable takes.

A rule is created once for a set of options and then checks many documents, so rule instances are immutable. All
units of the subsystem are stateless or immutable and safe for concurrent use. The rules are synchronous, CPU
bound, and perform no I/O; they cannot be canceled, and the linting engine observes cancellation between files.

The subsystem uses .NET base class library types, and SharpYaml inside `TokenStream` and `ScalarQuoting` only (the
events of the parser are read through `ParsedEvents`, which `TokenStream` owns); no type
of SharpYaml appears in another unit or in a public signature. Its public types are `RuleCatalog`, `OptionValue`,
`OptionKind`, `RuleFixability`, and `FixSafety`; everything else is internal to the library.

#### Known Differences from yamllint

The rules reproduce the messages and positions of yamllint 1.38, which was compared with this library on the YAML files
of the repository and on thousands of generated files, with the default options and with many other values. The
differences that are known, and accepted, are these, each with its cause.

- **A file that does not parse.** A few findings near the error differ: yamllint can report a finding that this library
  does not, or the reverse. The library stops at the first failure of the YAML scanner and checks only the tokens that
  are followed by two more tokens, because the scanner can still hold back tokens that depend on later text. yamllint
  holds back tokens in a similar way, but not at the same place, and the YAML scanner of SharpYaml is stricter in a few
  places (for example a comment that follows a plain scalar and is followed by more text, or a comment glued to a
  double-quoted scalar or a closing bracket that `LenientYaml` does not relax), so
  it stops earlier.
- **Text that SharpYaml accepts.** SharpYaml follows YAML 1.2 where PyYAML follows YAML 1.1, so it accepts a bare
  document after the marker `...`, a tab after a value (`a:<tab>1`, `a: 1<tab># c`), and a line that starts with
  `: value`, where yamllint reports a syntax error. `PyYamlStrictness` reports these (and the other places that it
  matches, listed in its design) as the `syntax` problem with the position and the reason of PyYAML, and `TokenStream`
  stops the tokens at a failure of the PyYAML scanner (a tab, for example), as yamllint does, so the rules check the
  text up to the failure. A parser failure (a bare document, a colon without a key) does not stop the tokens, because
  the rules of yamllint read the scanner tokens only. The few texts that PyYAML rejects and that stay accepted are
  listed in the design of `PyYamlStrictness`.
- **A single line without a final line break.** `document-end` reports line 1, where yamllint reports line 0, which is
  not a position.
- **A comment on the last line of a text without a final line break.** `comments` checks it, where yamllint can miss
  it (for example a comment that follows content on that line, or follows a block scalar). The library reads comments
  from the text, so the missing line break makes no difference.
- **A carriage return at the end of a file that is not followed by a line feed.** It is not a line break for the line
  rules, while the YAML scanner reads it as one, so the lines and the tokens can disagree at the end of such a file.
- **A value below -1 for an option that counts spaces**, and a `spaces` of `indentation` below 1, is a configuration
  error; yamllint accepts it and then reports every line.
- **A blank line with a carriage return inside a scalar**, which `indentation` does not check as a continuation line
  with `check-multi-line-strings`; yamllint reports it in a file with carriage return line feed endings.
- **A colon without a key** (`: value`), for which yamllint reports `cannot infer indentation: unexpected token`; the
  scanner of SharpYaml reads an empty key, so `indentation` has nothing to report.
- **Several findings at the position of the syntax problem.** The library drops the first in the sorted order, and
  yamllint the first it generated; the number of findings is the same.
- **The words in `truthy: allowed-values`.** An unquoted `[true, false]` or `[on, off]` is a configuration error, as in
  yamllint, because the YAML 1.1 loader of yamllint reads the words as booleans and only the 18 words as text are
  valid. The message of this library names the item and asks for quotes. A word that is not one of the 18 is an error
  in both, with different wording of the message.
- **`{key:}` and `[key:]`.** The YAML scanner of SharpYaml reads the colon directly before the closing brace or bracket
  as the last character of a plain key, where PyYAML reads the value indicator. `PlainScalarScanner` gives such a key
  without the colon, so the rules for truthy, octal, and float values check the key itself, and `EmptyValuesRule` treats
  `{key:}` as a key with an empty value, as yamllint does; the other rules still see the plain scalar `key:`. The same
  text before a comma (`{key:, other: 1}`) is read correctly by the scanner.
- **The edits of the value rules.** yamllint only reports. The four value rules also expose the exact span and the
  canonical replacement text of each finding for a fix. The replacements keep the data that the file has under YAML 1.1,
  with these exceptions that a fix must guard: a number with an exponent that YAML 1.1 reads as text (`1e3`, or `1.5e3`
  without a sign in the exponent) is written out as a decimal, and `0o10`, which YAML 1.1 reads as text, is quoted so
  that it stays text.
- **Order of keys.** `key-ordering` compares keys by Unicode code point, as yamllint documents. Python on Windows
  compares characters outside the Basic Multilingual Plane by UTF-16 unit, so it can order such keys differently. The
  option `locale` of yamllint is not supported.
- **Quotes that a flow collection needs.** With `required: only-when-needed`, `quoted-strings` does not report as
  redundant the quotes of a string in a flow collection that has a question mark, starts or ends with a colon, or, for
  a key, has a colon, where yamllint does: PyYAML ends a plain scalar of a flow collection at a question mark and reads
  a trailing colon as a key, so removing the quotes would change what it loads, and a report that no fix can settle
  would stay forever.
- **Regular expressions.** The patterns of `ignored-keys`, `extra-required`, and `extra-allowed` are .NET regular
  expressions, searched anywhere in the text, with a time limit of two seconds. A pattern with syntax that only Python
  knows, such as `(?P<name>...)`, is a configuration error, where yamllint accepts it; yamllint stops with an exception
  for an invalid pattern, where this library reports the option.
- **Scanner differences that the anchor, key, and quoting rules see.** The YAML scanner of SharpYaml accepts more
  characters in the name of an anchor or alias than PyYAML (for example `:` and `.`), accepts a tab after the colon
  of a flow mapping, rejects a lone `!` tag and a stray `]` that PyYAML scans, and treats a raw U+0085 inside a quoted
  scalar as a character where PyYAML folds it as a line break. The rules for anchors, keys, and quoted strings read
  the tokens of the scanner, so in such text their findings can differ from those of yamllint.
- **Unused anchors after a scanner failure.** An anchor is reported as unused when its document ends in the text that
  the scanner read, as in yamllint; after a failure of the scanner the last document is not complete, so its anchors are
  not reported. yamllint reads past a parser error that is not a scanner error, where this library stops at the first
  failure of its scanner.

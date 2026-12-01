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
of an offset into a position), `TokenStream` (the token view of a text), `TokenSpacing` (the measurement of the space
between two tokens that several rules share), `FlowCollectionRule` (the algorithm and the options that the rules for
braces and brackets share), and one unit for each implemented rule: `TrailingSpacesRule`, `NewLineAtEndOfFileRule`,
`NewLinesRule`, `LineLengthRule`, `EmptyLinesRule`, `DocumentStartRule`, `DocumentEndRule`, `ColonsRule`, `CommasRule`,
`HyphensRule`, `BracesRule`, `BracketsRule`, `CommentsRule`, and `CommentsIndentationRule`. Each rule is a class
that implements the rule contract plus one entry in the catalog, so adding a rule is a local change. The first five
rules read lines, and the last nine read the tokens and comments of the document.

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
    SourceDocument --> TokenStream
    TokenStream --> SourceDocument
    TokenStream --> YamlDotNet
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
```

`RuleCatalog` is the only unit that other subsystems use to obtain rules. It depends on `RuleOptions` (the
creation result carries option problems, and rules are created from option values), on `SourceDocument` (the
rule contract takes a document), and on the descriptor of each implemented rule. `RuleOptions` does not depend on any
other unit of the subsystem. `SourceDocument` and `TokenStream` depend on each other: the document owns its token
view and creates it on first use, and the token view uses the text and the position conversion of the document. Each
rule unit implements the contract of `RuleCatalog`, reads its options through `RuleOptions`, and checks a
`SourceDocument`; the rules for colons, commas, and hyphens, and `FlowCollectionRule`, measure the space between tokens
with `TokenSpacing`, which depends on `TokenStream` for the tokens. `BracesRule` and `BracketsRule` derive from
`FlowCollectionRule`, which holds their algorithm and options. The comment rules read the comment view of
`TokenStream` and the tokens around each comment; `CommentsIndentationRule` also reads the lines of `SourceDocument`.

A rule is created once for a set of options and then checks many documents, so rule instances are immutable. All
units of the subsystem are stateless or immutable and safe for concurrent use. The rules are synchronous, CPU
bound, and perform no I/O; they cannot be canceled, and the linting engine observes cancellation between files.

The subsystem uses .NET base class library types, and YamlDotNet inside `TokenStream` only; no type of YamlDotNet
appears in another unit or in a public signature. Its public types are `RuleCatalog`, `OptionValue`, and
`OptionKind`; everything else is internal to the library.

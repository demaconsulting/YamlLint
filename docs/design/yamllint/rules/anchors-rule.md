### AnchorsRule

![Rules Structure](RulesView.svg)

#### Purpose

`AnchorsRule` implements the yamllint rule `anchors`: it reports aliases of anchors that are not declared, anchors that
are declared more than once, and anchors that no alias uses. An alias of an undeclared anchor makes a document invalid,
and repeated or unused anchors make it hard to read. The unit also holds the anchor map, which lists the declarations
and the aliases of a text with the token indexes that a fix rewrites.

#### Data Model

`AnchorsRule` is an internal sealed class that implements `IFixableRule`. Its state is the three options
`forbid-undeclared-aliases` (default `true`), `forbid-duplicated-anchors` (default `false`), and `forbid-unused-anchors`
(default `false`), so the instance is immutable. It exposes a static `RuleDescriptor` with the identifier `anchors`.

`AnchorMap` (internal sealed class) holds two read-only lists in document order:

- `AnchorDeclaration` (internal sealed record): `Name`, `TokenIndex`, `Scope` (the number of document start markers
  before it), `RepeatsEarlier` (an anchor of the same name was declared earlier in the scope), `UseCount` (the aliases
  that refer to this declaration), and `IsLastOfScope` (the scope ended, in the text that the scanner read, after this
  declaration and no later declaration of the scope has the same name).
- `AliasReference` (internal sealed record): `Name`, `TokenIndex`, and `DeclarationIndex`, the index in the list of
  declarations of the latest declaration of the name before the alias in the same scope, or -1.

#### Key Methods

**Descriptor.Create(options)**: Reads the options through an `OptionReader` that knows the three options, reads each as
a boolean, and returns a new instance when there is no problem. A value that is not a boolean and any other option name
are reported together as problems.

**AnchorMap.Read(stream)**: Walks the tokens that may be checked (`TokenStream.CheckedCount`). A document start marker
or the end of the stream ends a scope: the latest declaration of each name becomes the last of its scope, and the known
anchors are forgotten (a document that follows `...` without `---` shares the scope, as in yamllint). An anchor token is
a declaration; it repeats an earlier one when its name is known, and becomes the latest declaration of its name. An
alias token refers to the latest declaration of its name, whose use count it increases, or to none. A `null` token view
throws `ArgumentNullException`.

**Check(document)**: Validates the argument when it is called, reads the anchor map, and returns the findings in
document order, sorted by token:

- `found undeclared alias "NAME"` at the asterisk of an alias without declaration, with `forbid-undeclared-aliases`;
- `found duplicated anchor "NAME"` at the ampersand of a declaration that repeats an earlier one, with
  `forbid-duplicated-anchors`;
- `found unused anchor "NAME"` at the ampersand of a declaration that is the last of its scope and has no use, with
  `forbid-unused-anchors`. After a failure of the scanner the last scope has no end, so its anchors are not reported.

**Analyze(document, context)**: The fix. `AnchorsRule` implements `IFixableRule` in the content phase with safe fixes
and without a
relaxation, and its descriptor states `RuleFixability.Partial`; `Check` returns the findings of this analysis. A
duplicated anchor is renamed, with the aliases whose `DeclarationIndex` is that declaration, to the name with an
underscore and the smallest number from 2 up that no anchor or alias of the text uses, so every alias keeps the node
that it refers to. An unused anchor is removed: the ampersand and the name with the blanks after them, or with the
blanks before them when the line ends there, and the whole line when nothing else is on it. An undeclared alias has no
fix, and neither has an anchor whose name has a character other than a letter, a digit, a hyphen, or an underscore
(loaders disagree where such a name ends), nor an unused anchor on a key without text (`&a : value`). A `null` document
or context throws `ArgumentNullException` when the method is called.

#### Error Handling

An invalid option is data returned by `Create`. A `null` document throws `ArgumentNullException` when `Check` is called,
not when its result is read. Text with a syntax error never throws: the rule checks the tokens that the scanner
delivered before it stopped.

#### Dependencies

- **RuleOptions** — `OptionReader` to read the options and reject unknown ones, and `RuleCreation` for the result.
- **SourceDocument** — the document and its token view.
- **TokenStream** — the kinds, names, and positions of the anchor, alias, and document tokens.
- **RuleCatalog** — the `ILintRule`, `RuleFinding`, and `RuleDescriptor` contract.

#### Callers

- **RuleCatalog** — lists the descriptor and creates the rule.
- **DocumentLinter** (linting subsystem) — runs the rule through the catalog.
- The fixing engine — calls `Analyze` for the fixes of the findings.

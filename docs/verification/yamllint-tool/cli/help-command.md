### HelpCommand

#### Verification Approach

`HelpCommand` is verified with unit tests defined in `HelpCommandTests.cs`. Each test creates a
help command with `HelpCommand.Create`, which writes to in-memory writers instead of the console.
No mocking is applied: the tests use the real help cards embedded in the tool assembly and the
real HelpCards library, a documented dependency of the unit.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The help verb prints the topic index.
- The shipped catalog passes validation with warnings treated as errors, and every card has a purpose tag from the
  closed vocabulary.
- Every card prints in lines of at most 120 characters.
- The root cards are the thirty-two topics, and a rule card exists for every rule the library checks and for `syntax`.
- The `rules` card lists all 23 rules with the right status and fixability, and every rule card states its fixability
  as the library reports it.
- The `fixing` card and its three child cards are served, and the examples of the fixing card can be printed.
- The help index names the tool package, the local and the global install, and the library and Python warnings, and
  the getting-started card gives the local and the global install command for the tool package.
- Likely topic names print their card, no alias is a rule name or a card id, and every "Did you mean" suggestion
  prints a card.

#### Test Scenarios

**HelpCommand_TryRun_HelpVerb_PrintsTopicIndexAndReturnsZero**: `TryRun` is called with
`["help"]`; it answers with exit code 0 and the output lists every root topic as a row with the topic id
followed by its description, under a "Help topics" header.
This scenario is tested by `HelpCommand_TryRun_HelpVerb_PrintsTopicIndexAndReturnsZero`.

**HelpCommand_CreateOptions_ShippedCatalog_PassesValidation**: The catalog configuration from
`CreateOptions` is validated with warnings treated as errors; no defect is reported, which proves
that the root cards are exactly `RootCardIds`, that every card carries one purpose tag, and that
every command example parses as a command line of the tool. This scenario is tested by
`HelpCommand_CreateOptions_ShippedCatalog_PassesValidation`.

**HelpCommand_TryRun_EveryCard_FitsMaximumLineWidth**: Every card of the shipped catalog is
printed with its links and tokens expanded and a fixed, long prerelease version in place of the
build's version; each exits with code 0 and has no line longer than 120 characters. This scenario
is tested by `HelpCommand_TryRun_EveryCard_FitsMaximumLineWidth`.

**HelpCommand_TryRun_EveryCardAtTerminalWidth_ProseFitsTerminalWidth**: Every card of the shipped catalog is printed
in text format with `--width 80`, its links and tokens expanded, and the same fixed version; each exits with code 0
and has no line outside a fenced code block longer than 80 characters. This scenario is tested by
`HelpCommand_TryRun_EveryCardAtTerminalWidth_ProseFitsTerminalWidth`.

**HelpCommand_RootCardIds_ShippedCatalog_AreTheExpectedTopics**: The root cards of the shipped
catalog and `RootCardIds` are compared with the expected thirty-three topics, the usage topics, the `fixing`
and `migration` topics, and the twenty-three rule cards. This scenario is tested by
`HelpCommand_RootCardIds_ShippedCatalog_AreTheExpectedTopics`.

**HelpCommand_CreateOptions_EveryImplementedRule_HasRuleCard**: For each id of
`RuleCatalog.ImplementedRuleIds` and for `syntax`, the catalog has a root card with exactly that
id and the tag `rule`. The library is the source of truth, so a rule added without a card fails
this scenario. This scenario is tested by
`HelpCommand_CreateOptions_EveryImplementedRule_HasRuleCard`.

**HelpCommand_TryRun_RuleCardId_PrintsTheCard**: `TryRun` is called with `["help", id]` for each
reportable id; it answers with exit code 0 and prints a card that has a *How to fix* section. This
scenario is tested by `HelpCommand_TryRun_RuleCardId_PrintsTheCard`.

**HelpCommand_TryRun_RuleTag_ListsRuleCards**: `TryRun` is called with `["help", "--tag", "rule"]`;
the output lists the command of every rule card and of `syntax`. This scenario is tested by
`HelpCommand_TryRun_RuleTag_ListsRuleCards`.

**HelpCommand_CreateOptions_RulesCard_ListsEveryRuleWithItsStatus**: The list of the `rules` card
has one item for each of the 23 ids of `RuleCatalog.RuleIds`, in the form `- id: default LEVEL, relaxed LEVEL,
fixable WORD.`, the card says that all 23 rules report problems exactly when every rule is implemented, and the
word of each item is the
fixability that `RuleCatalog.GetFixability` and `GetFixSafety` report (`unsafe` for the four rules with unsafe
fixes). This
scenario is tested by
`HelpCommand_CreateOptions_RulesCard_ListsEveryRuleWithItsStatus`.

**HelpCommand_CreateOptions_EveryImplementedRule_CardStatesFixabilityOfTheLibrary**: The card of each implemented
rule has one `Fixable:` line, which opens the *How to fix* section that follows the *Reported as* section, with
`yes`, `partial`, `unsafe`, or `no` as the library reports for the rule, and mentions `yamllint --fix` in that
paragraph. This scenario is
tested by `HelpCommand_CreateOptions_EveryImplementedRule_CardStatesFixabilityOfTheLibrary`.

**HelpCommand_CreateOptions_UnsafeFixes_AreExplainedByTheCards**: The `command-line` card lists `--unsafe-fixes`, the
`fixing` card says that a fix never changes a value and that the unsafe fixes need the option, the cards of `truthy`,
`octal-values`, `float-values`, and `key-ordering` point to `yamllint --fix --unsafe-fixes`, and the `key-duplicates`
card says that a repeated key is never changed. This scenario is tested by
`HelpCommand_CreateOptions_UnsafeFixes_AreExplainedByTheCards`.

**HelpCommand_CreateOptions_LongLineCards_ExplainWhatTheFixLeaves**: The `line-length` card says that the fix never
rewrites a literal block, a key, or a long word, never moves a comment behind a value, and leaves a `not fixed` note;
the `fixing/long-lines` card says that a comment is never moved off its line, shows the form of the note, and that the
unsafe fixes fold quoted text with line breaks; the `fixing` card says the same of the unsafe fixes. This scenario is
tested by `HelpCommand_CreateOptions_LongLineCards_ExplainWhatTheFixLeaves`.

**HelpCommand_CreateOptions_SyntaxCard_StatesThatSyntaxErrorsAreNeverFixed**: The `syntax` card says `no` and that
syntax errors are never fixed. This scenario is tested by
`HelpCommand_CreateOptions_SyntaxCard_StatesThatSyntaxErrorsAreNeverFixed`.

**HelpCommand_TryRun_FixingCard_IsRootCardFoundByAliasesAndSearch**: The `fixing` card is a root card with the tags
`tutorial` and `reference` and the aliases `fix` and `autofix`; `help fix` and `help autofix` print it, and
`help --search fix` lists it as a row with its id and description. This scenario is tested by
`HelpCommand_TryRun_FixingCard_IsRootCardFoundByAliasesAndSearch`.

**HelpCommand_TryRun_FixingChildCard_IsPrintedAndBelongsToFixing**: `fixing/rules`, `fixing/long-lines`, and
`fixing/json` each print with exit code 0 and have the `fixing` card as parent. This scenario is tested by
`HelpCommand_TryRun_FixingChildCard_IsPrintedAndBelongsToFixing`.

**HelpCommand_TryRun_FixingCardExamples_ArePrintedByExampleOption**: Every example of the fixing card, among them
`messy` and `apply`, is printed by `help fixing --example <name>`. This scenario is tested by
`HelpCommand_TryRun_FixingCardExamples_ArePrintedByExampleOption`.

**HelpCommand_TryRun_HelpVerb_NamesToolPackageAndInstallCommands**: `TryRun` is called with `["help"]`; the index
contains `DemaConsulting.YamlLint.Tool`, `dotnet new tool-manifest`, the local and the global install commands, the
word `library`, and `pip install yamllint`. This scenario is tested by
`HelpCommand_TryRun_HelpVerb_NamesToolPackageAndInstallCommands`.

**HelpCommand_CreateOptions_GettingStartedCard_InstallsTheToolPackage**: The install and global install examples of
the getting-started card have at least two `dotnet tool install` lines, and each names
`DemaConsulting.YamlLint.Tool`. The local example has the command without the `--global` switch, and the global
example has the command with it. The CI example uses the local tool manifest: it runs `dotnet tool restore` and
`dotnet yamllint --strict .`, with no global install. This scenario is tested by
`HelpCommand_CreateOptions_GettingStartedCard_InstallsTheToolPackage`.

**HelpCommand_CreateOptions_EveryCard_HasPurposeTagFromTheVocabulary**: Every card of the shipped catalog has at least
one of the tags `tutorial`, `reference`, and `troubleshooting`, and no tag other than those and `rule`. This scenario
is tested by `HelpCommand_CreateOptions_EveryCard_HasPurposeTagFromTheVocabulary`.

**HelpCommand_TryRun_SyntaxCard_PrintsTheCardWithTheRuleTag**: `TryRun` is called with `["help", "syntax"]`; it
answers with exit code 0 and prints a card that has a *How to fix* section, and the catalog has `syntax` as a root
card with the tag `rule`. This scenario is tested by `HelpCommand_TryRun_SyntaxCard_PrintsTheCardWithTheRuleTag`.

**HelpCommand_TryRun_GettingStartedCard_WarnsAboutLibraryPackageAndPythonTool**: `TryRun` is called with
`["help", "getting-started"]`; the printed card says not to install `DemaConsulting.YamlLint` (the library for
programs) and not to run `pip install yamllint` (Python's yamllint, a different program). This scenario is
tested by `HelpCommand_TryRun_GettingStartedCard_WarnsAboutLibraryPackageAndPythonTool`.

**HelpCommand_TryRun_LikelyTopicName_PrintsTheCard**: Twenty likely names, such as `format`, `output`, `install`, `pip`,
`config`, `disable`, `migrate`, `yamlfix`, `gitignore`, and `windows`, are passed to `TryRun`; each answers with exit
code 0 and prints the card of the expected topic. This scenario is tested by
`HelpCommand_TryRun_LikelyTopicName_PrintsTheCard`.

**HelpCommand_TryRun_SearchForMigrationWords_FindsTheCard**: Searches for `gitignore`, `windows`, `migration`,
`yamlfix`, and `python` list the `configuration`, `new-lines`, and `migration` cards. This scenario is tested by
`HelpCommand_TryRun_SearchForMigrationWords_FindsTheCard`.

**HelpCommand_TryRun_FixingAndNewLinesCards_AgreeAboutLineEndings**: The `fixing` card says that line endings are kept
except that the fix of `new-lines` converts them, and the `new-lines` card says the same from its side. This scenario is
tested by `HelpCommand_TryRun_FixingAndNewLinesCards_AgreeAboutLineEndings`.

**HelpCommand_CreateOptions_Aliases_DoNotShadowRuleNamesOrCardIds**: No alias of any card equals one of the 23
rule names or the id of a card, so that a rule name can only mean the rule. This scenario is tested by
`HelpCommand_CreateOptions_Aliases_DoNotShadowRuleNamesOrCardIds`.

**HelpCommand_TryRun_WrongTopicName_SuggestsOnlyTopicsThatResolve**: Eleven topic ids and aliases, each with an extra
letter, are passed to `TryRun`; each fails with a non-zero exit code and gives a "Did you mean" suggestion, and every
suggested name, passed to `TryRun`, prints a card with exit code 0. This scenario is tested by
`HelpCommand_TryRun_WrongTopicName_SuggestsOnlyTopicsThatResolve`.

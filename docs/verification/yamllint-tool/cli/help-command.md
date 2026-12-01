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
- The shipped catalog passes validation with warnings treated as errors.
- Every card prints in lines of at most 120 characters.
- The root cards are the thirteen topics, and a rule card exists for every rule the library checks.
- The `rules` card lists all 23 rules with the right status.

#### Test Scenarios

**HelpCommand_TryRun_HelpVerb_PrintsTopicIndexAndReturnsZero**: `TryRun` is called with
`["help"]`; it answers with exit code 0 and the output lists the command of every root topic.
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

**HelpCommand_RootCardIds_ShippedCatalog_AreTheThirteenTopics**: The root cards of the shipped
catalog and `RootCardIds` are compared with the expected thirteen topics, the usage topics and the
five rule cards. This scenario is tested by
`HelpCommand_RootCardIds_ShippedCatalog_AreTheThirteenTopics`.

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

**HelpCommand_CreateOptions_RulesCard_ListsEveryRuleWithItsStatus**: The table of the `rules` card
has one row for each of the 23 ids of `RuleCatalog.RuleIds`, and its status column says `yes` only
for the implemented rules and `not yet` for all others. This scenario is tested by
`HelpCommand_CreateOptions_RulesCard_ListsEveryRuleWithItsStatus`.

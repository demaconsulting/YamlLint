### QuotedStringsRule

#### Verification Approach

`QuotedStringsRule` is verified with unit tests in `QuotedStringsRuleTests.cs`. The rule depends on `SourceDocument`
(with its token view), `ScalarQuoting`, `OptionReader`, and `PatternSet`, which are real in the tests, so no mocking is
used. The tests build documents with the `Yaml` helper where line endings matter, create the rule through its
descriptor, and assert on the findings. The expected findings are the output of yamllint 1.38 for the same texts and
options, which was compared with the tool on those texts and on thousands of generated documents with every combination
of `quote-type`, `required`, `allow-quoted-quotes`, and `check-keys`, and with the patterns. Directive comments are
applied by the linting engine and are verified in its tests.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- The fix adds, changes, or removes quotes so that the value stays the same under YAML 1.1 and YAML 1.2, and leaves a
  value that the allowed quotes cannot hold, plain spellings that loaders read differently in a flow collection, and
  plain spellings that are another type under one schema (`'1e3'`, `'0o10'`, `'yes'`), as problems that are not
  fixable.
- A plain string that follows a block or flow entry, a value indicator, a key, or a tag is reported at its first
  character with `string value is not quoted with QUOTE-TYPE quotes` by default; quoted strings, values that are not
  strings, values after an anchor or a `!!` tag, block scalars, empty values, and lone scalars are not reported.
- `quote-type` requires single quotes, double quotes, or either, and `consistent` requires the quotes of the first
  quoted string, also in later documents; `allow-quoted-quotes` accepts the other quotes for a string that holds the
  allowed quote.
- `required: false` makes quotes optional and reports quotes of another kind, and `extra-required` reports plain strings
  that match with `string value is not quoted`.
- `required: only-when-needed` reports quotes of a string that loads the same without them with `string value is
  redundantly quoted with QUOTE-TYPE quotes`, keeps the quotes that are needed, reports needed quotes of another kind,
  and follows `extra-required` and `extra-allowed`.
- `check-keys` applies the rule to keys with the word `key`, and a key that has a tag is checked as a value.
- The finder gives each string to correct with its token, kind, style, issue, and allowed style.
- Invalid values, unusable combinations of options, invalid patterns, and unknown options are reported by name,
  together, and the defaults apply when no option is set.
- Line feed and carriage return line feed endings, astral characters, and a syntax error give the expected findings, and
  `null` arguments are rejected.

#### Test Scenarios

**QuotedStringsRule_Check_PlainString_ReportsAtTheString**: Validates that, by default, a plain string is reported at
its first character and a quoted one is not. This scenario is tested by
`QuotedStringsRule_Check_PlainString_ReportsAtTheString`.

**QuotedStringsRule_Check_QuotedOrUncheckedValue_ReportsNothing**: Strings that are quoted, and values that are not
strings or are not checked, are not reported by default. This scenario is tested by
`QuotedStringsRule_Check_QuotedOrUncheckedValue_ReportsNothing`.

**QuotedStringsRule_Check_SeveralStrings_ReportsEachInOrder**: Every plain string of a text is reported, in flow and
block collections and in documents. This scenario is tested by
`QuotedStringsRule_Check_SeveralStrings_ReportsEachInOrder`.

**QuotedStringsRule_Check_QuoteType_RequiresThatKindOfQuotes**: The quote type `single` or `double` requires that kind
of quotes. This scenario is tested by `QuotedStringsRule_Check_QuoteType_RequiresThatKindOfQuotes`.

**QuotedStringsRule_Check_QuoteTypeConsistent_ReportsAfterTheFirstQuotedString**: The quote type `consistent` accepts
the kind of quotes of the first quoted string only. This scenario is tested by
`QuotedStringsRule_Check_QuoteTypeConsistent_ReportsAfterTheFirstQuotedString`.

**QuotedStringsRule_Check_QuoteTypeConsistent_SameQuotes_ReportsNothing**: Strings with the same kind of quotes are
consistent. This scenario is tested by `QuotedStringsRule_Check_QuoteTypeConsistent_SameQuotes_ReportsNothing`.

**QuotedStringsRule_Check_AllowQuotedQuotes_AcceptsTheOtherQuotesForAStringThatHoldsTheAllowedQuote**: A string with the
other kind of quote inside is accepted with the option `allow-quoted-quotes`. This scenario is tested by
`QuotedStringsRule_Check_AllowQuotedQuotes_AcceptsTheOtherQuotesForAStringThatHoldsTheAllowedQuote`.

**QuotedStringsRule_Check_AllowQuotedQuotesOff_ReportsTheOtherQuotes**: The other kind of quotes is reported when the
option `allow-quoted-quotes` is off. This scenario is tested by
`QuotedStringsRule_Check_AllowQuotedQuotesOff_ReportsTheOtherQuotes`.

**QuotedStringsRule_Check_ConsistentWithQuotedQuotes_TheFirstQuotedStringSetsTheType**: The option `allow-quoted-quotes`
keeps the first quoted string as the one that the others must match for `consistent`. This scenario is tested by
`QuotedStringsRule_Check_ConsistentWithQuotedQuotes_TheFirstQuotedStringSetsTheType`.

**QuotedStringsRule_Check_RequiredFalse_QuotesAreOptional**: With `required: false` quotes are optional but must be of
the allowed kind. This scenario is tested by `QuotedStringsRule_Check_RequiredFalse_QuotesAreOptional`.

**QuotedStringsRule_Check_RequiredFalseWithQuoteType_ReportsOtherQuotes**: With `required: false` a quoted string must
have the allowed kind of quotes. This scenario is tested by
`QuotedStringsRule_Check_RequiredFalseWithQuoteType_ReportsOtherQuotes`.

**QuotedStringsRule_Check_ExtraRequired_ReportsPlainStringsThatMatch**: A plain string that a pattern of
`extra-required` matches is reported. This scenario is tested by
`QuotedStringsRule_Check_ExtraRequired_ReportsPlainStringsThatMatch`.

**QuotedStringsRule_Check_OnlyWhenNeeded_ReportsRedundantQuotes**: `required: only-when-needed` reports quotes around a
string that does not need them. This scenario is tested by
`QuotedStringsRule_Check_OnlyWhenNeeded_ReportsRedundantQuotes`.

**QuotedStringsRule_Check_OnlyWhenNeeded_NeededQuotesOrPlain_ReportNothing**: `required: only-when-needed` accepts plain
strings and quotes that are needed. This scenario is tested by
`QuotedStringsRule_Check_OnlyWhenNeeded_NeededQuotesOrPlain_ReportNothing`.

**QuotedStringsRule_Check_OnlyWhenNeeded_QuotesThatLoadersNeedInFlow_ReportNothing**: `required: only-when-needed` does
not report the quotes of a string in a flow collection that has a question mark, starts or ends with a colon, or, for a
key, has a colon. This scenario is tested by
`QuotedStringsRule_Check_OnlyWhenNeeded_QuotesThatLoadersNeedInFlow_ReportNothing`.

**QuotedStringsRule_Check_OnlyWhenNeededWithQuoteType_ReportsRedundantAndWrongQuotes**: Validates that, with
`only-when-needed`, a string that needs quotes must still have the allowed kind of quotes, and redundant quotes are
reported with the quote type. This scenario is tested by
`QuotedStringsRule_Check_OnlyWhenNeededWithQuoteType_ReportsRedundantAndWrongQuotes`.

**QuotedStringsRule_Check_OnlyWhenNeededWithExtraPatterns_FollowThePatterns**: Validates that, with `only-when-needed`,
patterns of `extra-required` and `extra-allowed` keep the quotes of the strings that they match, and `extra-required`
requires quotes. This scenario is tested by `QuotedStringsRule_Check_OnlyWhenNeededWithExtraPatterns_FollowThePatterns`.

**QuotedStringsRule_Check_OnlyWhenNeededWithExtraAllowed_ReportsOnlyTheOthers**: A string that the allowed pattern
matches keeps its quotes and another one is reported. This scenario is tested by
`QuotedStringsRule_Check_OnlyWhenNeededWithExtraAllowed_ReportsOnlyTheOthers`.

**QuotedStringsRule_Check_OnlyWhenNeededConsistent_RedundantQuotesDoNotSetTheType**: Validates that, with
`only-when-needed`, the quote type `consistent` does not take the quotes of a redundantly quoted string as the first
quotes. This scenario is tested by `QuotedStringsRule_Check_OnlyWhenNeededConsistent_RedundantQuotesDoNotSetTheType`.

**QuotedStringsRule_Check_CheckKeys_ReportsKeysThatAreStrings**: Keys are not checked by default, and are checked with
`check-keys`. This scenario is tested by `QuotedStringsRule_Check_CheckKeys_ReportsKeysThatAreStrings`.

**QuotedStringsRule_Check_CheckKeys_QuotedOrAnchoredKey_ReportsNothing**: Keys with quotes or an anchor, and a tag that
gives the type, are not reported with `check-keys`. This scenario is tested by
`QuotedStringsRule_Check_CheckKeys_QuotedOrAnchoredKey_ReportsNothing`.

**QuotedStringsRule_Check_CheckKeysOnlyWhenNeeded_ReportsRedundantlyQuotedKeys**: Keys are reported as redundantly
quoted when quotes are only allowed where needed. This scenario is tested by
`QuotedStringsRule_Check_CheckKeysOnlyWhenNeeded_ReportsRedundantlyQuotedKeys`.

**QuotedStringsRule_Check_CheckKeysOnlyWhenNeeded_NeededQuotesOnKey_ReportNothing**: Keys that need quotes are not
reported as redundantly quoted. This scenario is tested by
`QuotedStringsRule_Check_CheckKeysOnlyWhenNeeded_NeededQuotesOnKey_ReportNothing`.

**QuotedStringsRule_Check_CheckKeysWithExtraRequired_ReportsKeysThatMatch**: The key patterns apply to keys. This
scenario is tested by `QuotedStringsRule_Check_CheckKeysWithExtraRequired_ReportsKeysThatMatch`.

**QuotedStringsRule_Check_CrlfAndLf_GiveSameFindings**: Carriage return line feed endings give the same findings as line
feed endings. This scenario is tested by `QuotedStringsRule_Check_CrlfAndLf_GiveSameFindings`.

**QuotedStringsRule_Check_AstralCharacterBeforeString_ReportsCodePointColumn**: The column counts code points, so that
an astral character does not shift a finding. This scenario is tested by
`QuotedStringsRule_Check_AstralCharacterBeforeString_ReportsCodePointColumn`.

**QuotedStringsRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError**: A text with a syntax error is checked up to
the error. This scenario is tested by `QuotedStringsRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError`.

**QuotedStringsRule_Check_FailureBeforeContent_ReportsNothing**: A failure before any token was settled leaves nothing
to check and does not throw. This scenario is tested by `QuotedStringsRule_Check_FailureBeforeContent_ReportsNothing`.

**QuotedStringsRule_FindIssues_PlainAndQuotedStrings_ReturnsDecisions**: Validates the data that a fixer needs: the
token, the kind of string, the style, and the allowed style. This scenario is tested by
`QuotedStringsRule_FindIssues_PlainAndQuotedStrings_ReturnsDecisions`.

**QuotedStringsRule_FindIssues_RedundantQuotesOfKeyInFlow_ReturnsKeyAndFlowFlags**: A redundantly quoted string has no
allowed style, and that keys and flow are marked. This scenario is tested by
`QuotedStringsRule_FindIssues_RedundantQuotesOfKeyInFlow_ReturnsKeyAndFlowFlags`.

**QuotedStringsRule_FindIssues_QuoteType_GivesTheAllowedStyle**: Validates the allowed style that a fixer uses for the
kinds of quotes that the option allows. This scenario is tested by
`QuotedStringsRule_FindIssues_QuoteType_GivesTheAllowedStyle`.

**QuotedStringsRule_FindIssues_Consistent_GivesTheStyleOfTheFirstQuotedString**: Validates that, for the quote type
`consistent`, the allowed style is the one of the first quoted string. This scenario is tested by
`QuotedStringsRule_FindIssues_Consistent_GivesTheStyleOfTheFirstQuotedString`.

**QuotedStringsRule_FindIssues_NullStream_ThrowsArgumentNullException**: The finder rejects a null token view. This
scenario is tested by `QuotedStringsRule_FindIssues_NullStream_ThrowsArgumentNullException`.

**QuotedStringsRule_Create_NoOptions_CreatesRuleWithId**: The rule has its identifier and is created from no options,
with the defaults. This scenario is tested by `QuotedStringsRule_Create_NoOptions_CreatesRuleWithId`.

**QuotedStringsRule_Check_NoOptions_UsesDefaults**: Validates the defaults: quotes of any kind are required for strings,
and keys are not checked. This scenario is tested by `QuotedStringsRule_Check_NoOptions_UsesDefaults`.

**QuotedStringsRule_Create_OptionOfWrongKindOrChoice_ReportsOptionProblem**: Values that are not accepted are reported
with the option name. This scenario is tested by
`QuotedStringsRule_Create_OptionOfWrongKindOrChoice_ReportsOptionProblem`.

**QuotedStringsRule_Create_IntegerOption_ReportsOptionProblem**: A number is not accepted for the options that take a
choice or a boolean. This scenario is tested by `QuotedStringsRule_Create_IntegerOption_ReportsOptionProblem`.

**QuotedStringsRule_Create_EveryChoice_IsAccepted**: Every value of the option `quote-type` and of `required` is
accepted. This scenario is tested by `QuotedStringsRule_Create_EveryChoice_IsAccepted`.

**QuotedStringsRule_Create_PatternsThatTheModeCannotUse_ReportsOptionProblem**: Patterns that the mode cannot use are
rejected, naming the option. This scenario is tested by
`QuotedStringsRule_Create_PatternsThatTheModeCannotUse_ReportsOptionProblem`.

**QuotedStringsRule_Create_PatternsThatTheModeCanUse_AreAccepted**: Patterns that the mode can use are accepted, and
that empty lists are accepted always. This scenario is tested by
`QuotedStringsRule_Create_PatternsThatTheModeCanUse_AreAccepted`.

**QuotedStringsRule_Create_InvalidPattern_ReportsOptionProblem**: A pattern that is not a valid regular expression is
reported with the option name and the pattern. This scenario is tested by
`QuotedStringsRule_Create_InvalidPattern_ReportsOptionProblem`.

**QuotedStringsRule_Create_UnknownAndInvalidOptions_AreReportedTogether**: Every problem is reported together, with an
unknown option. This scenario is tested by `QuotedStringsRule_Create_UnknownAndInvalidOptions_AreReportedTogether`.

**QuotedStringsRule_Check_NullDocument_ThrowsArgumentNullException**: A null document is rejected when the rule is
called, not when the findings are read. This scenario is tested by
`QuotedStringsRule_Check_NullDocument_ThrowsArgumentNullException`.

**QuotedStringsRule_Fix_RequiredQuotes_AreAdded**: Plain strings are quoted with the allowed kind, with single quotes
when any kind is allowed, with quotes inside doubled or escaped, and with comments, line endings, and several documents
kept. This scenario is tested by `QuotedStringsRule_Fix_RequiredQuotes_AreAdded`.

**QuotedStringsRule_Fix_WrongKindOfQuotes_IsReplaced**: A quoted string of another kind is written in the allowed kind
with the value unchanged. This scenario is tested by `QuotedStringsRule_Fix_WrongKindOfQuotes_IsReplaced`.

**QuotedStringsRule_Fix_RedundantQuotes_AreRemoved**: Redundant quotes are removed, and quotes that the value needs
stay. This scenario is tested by `QuotedStringsRule_Fix_RedundantQuotes_AreRemoved`.

**QuotedStringsRule_Fix_RedundantQuotesOnTextThatLoadsAsAnotherTypeUnderOneSchema_KeepsTheQuotes**: Quotes stay on a
string whose plain spelling is a number, a boolean, a null, or a timestamp under YAML 1.1 or under YAML 1.2 (`'1e3'`,
`'0o10'`, `'yes'`, `'010'`, `'.5'`), the fixer checks the data under both schemas, and only a string that is text under
both loses its quotes. This scenario is tested by
`QuotedStringsRule_Fix_RedundantQuotesOnTextThatLoadsAsAnotherTypeUnderOneSchema_KeepsTheQuotes`.

**QuotedStringsRule_Fix_CheckKeys_AppliesTheFixToKeys** and
**QuotedStringsRule_Fix_RedundantlyQuotedKey_IsUnquotedWhenSafe**: Keys are fixed only with `check-keys`, and a quoted
key keeps its quotes where the colon would join it. This scenario is tested by
`QuotedStringsRule_Fix_CheckKeys_AppliesTheFixToKeys` and
`QuotedStringsRule_Fix_RedundantlyQuotedKey_IsUnquotedWhenSafe`.

**QuotedStringsRule_Fix_ExtraRequired_QuotesTheMatchingStrings**: Only the strings that match `extra-required` are
quoted. This scenario is tested by `QuotedStringsRule_Fix_ExtraRequired_QuotesTheMatchingStrings`.

**QuotedStringsRule_Fix_NoSafeSpelling_StaysAsAProblem**: A value that the allowed quotes cannot hold, and a plain
spelling that loaders read differently in a flow collection, stay as problems that are not fixable. This scenario is
tested by `QuotedStringsRule_Fix_NoSafeSpelling_StaysAsAProblem`.

**QuotedStringsRule_Analyze_Finding_ReplacesTheScalar**: A finding has one edit that replaces the scalar with the new
spelling. This scenario is tested by `QuotedStringsRule_Analyze_Finding_ReplacesTheScalar`.

**QuotedStringsRule_Analyze_Contract_PartialFixabilityContentPhaseAndNoRelaxation**: The rule is partially fixable, in
the content phase, without a relaxation, and null arguments are rejected. This scenario is tested by
`QuotedStringsRule_Analyze_Contract_PartialFixabilityContentPhaseAndNoRelaxation`.

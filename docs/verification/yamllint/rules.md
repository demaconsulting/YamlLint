## Rules

### Verification Approach

The `Rules` subsystem is verified by integration tests in `RulesSubsystemTests.cs`. The tests create rules
through the real `RuleCatalog`, read options through the real `OptionReader`, and check documents built by the
real `SourceDocument`. The tests of the individual rules are unit tests; the subsystem tests prove that the
units fit together. The tests of the catalog contract define a small rule of their own and register it through the
catalog's descriptor-list overload, so the proof of that collaboration does not depend on which rules are
implemented; the tests of the implemented rules go through the real catalog and are written over the list of
implemented rules, so a rule that is added later is covered by them without a change. No mocking is used.

### Test Environment

N/A - standard test environment.

### Acceptance Criteria

- All subsystem tests pass with zero failures.
- Every one of the 23 yamllint rule names, written out independently of the catalog, is known to the catalog, a name
  that yamllint does not define is rejected, and every one can be created through the catalog without options and
  without problems, whether or not the rule is implemented.
- Invalid options are reported through the catalog, together, before any document is checked.
- A rule created through the catalog from validated options reports findings with the line and column of the
  violation in a document made by `SourceDocument`.
- Rules created from one catalog with different options do not influence each other.
- Every implemented rule is created through the catalog with its defaults and rejects an option that it does not
  have.
- Every option of every implemented rule accepts values of its documented kind and range through the catalog,
  including -1 for the limits that it switches off.
- A value of the wrong kind or out of range for an option of an implemented rule is reported with the option name.
- The lists of the catalog cannot be changed by callers.
- On a document that violates several implemented rules, each rule reports its own findings at the right
  positions, and a document that violates one rule produces findings of that rule only.
- The token view of a document agrees with its line view: every token starts at the position that the document gives
  for its offset, and the text between two tokens is what the offsets address.
- Text that PyYAML rejects and the YAML reader accepts is handled as yamllint does: a tab after a value stops the token
  view at the tab like a failure of the scanner, and a bare document after `...` is a failure of the parser at its first
  token that leaves the token view whole.
- The comments of a document come with their text, position, and surrounding tokens, without a number sign that is
  inside a scalar or in a block scalar header.
- A document with a syntax error keeps its tokens before the error, with the failure and the limit of the tokens that
  may be checked.
- The rules for braces and brackets forbid flow collections, by option, and limit the spaces inside them, with the
  message and position of yamllint; for an empty collection a limit of -1 means the limit for the others.
- The comment rules require a space after the number signs of a comment and spaces before a comment that follows
  content, and require a comment on a line of its own to be indented like the content around it, with the message and
  position of yamllint.
- A fixable rule gives for each finding the edits that remove it, against the text that was checked, so that applying
  all edits of a document leaves nothing for the rule to report and does not change the data that the text loads to; a
  finding that a rule leaves to the user, such as a forbidden flow collection, has no edits.
- Every implemented rule states a fixability other than none exactly when it can fix, and the catalog reports it; the
  rules `truthy`, `octal-values`, `float-values`, and `key-ordering` have unsafe fixes that a plain fixing run does not
  apply, and `key-duplicates` has no fix.
- The spacing rules report spaces around colons, commas, and hyphens with the message and position of yamllint, and a
  limit of -1 switches that check off.
- The indentation rule reports lines that are not indented like their level with the message and position of yamllint,
  its options `indent-sequences` and `check-multi-line-strings` change what it reports when set through the catalog, and
  the indentation that it expects for every line is available to the library.
- The rules for truthy, octal, float, and empty values report each finding with the message and position of yamllint
  on one document, check only the tokens before a syntax error, count columns in code points, accept each of their
  options through the catalog with the effect that the option has, and expose for each finding the span and canonical
  replacement text that a fix writes, so that the edited document has no finding.
- The rules for anchors, keys, and quoted strings report an alias of an undeclared anchor, a repeated key, a key out of
  order, and a string that is not quoted, each with the message and position of yamllint, and with their options
  (repeated and unused anchors, repeated merge keys, ignored keys by pattern, quotes only where they are needed)
  report what the options ask for.
- The options that cannot be used together are reported by name through the catalog, a list of patterns is accepted
  as an option, and a string that loads the same without quotes is reported as redundantly quoted while a string that
  needs its quotes is not.
- Every rule that reports problems states `Full`, `Partial`, or, for `key-duplicates`, none, and implements the fix
  contract unless it states none, with the fix of each
  problem or without one where no spelling keeps the data.

### Test Scenarios

**RulesSubsystem_Catalog_KnownNames_AreExactlyTheYamllintRules**: The 23 rule names of yamllint 1.38 are written out in
the test, independent of the catalog. The catalog lists exactly those names in ordinal order, `IsKnown` accepts each
and rejects names that yamllint does not define (an unknown name, a name in another case, the empty name, and a name
with a trailing space), `Create` throws an `ArgumentException` for an unknown name, and every implemented rule is one of
the 23. An omitted or extra name fails this scenario. This scenario is tested by
`RulesSubsystem_Catalog_KnownNames_AreExactlyTheYamllintRules`.

**RulesSubsystem_CatalogToRules_AllRuleIdsKnown_CreateWithoutProblems**: Every rule name of the catalog is
created without options. No creation reports a problem; an implemented rule is created with its own identifier
and any other rule is accepted without a rule. This scenario is tested by
`RulesSubsystem_CatalogToRules_AllRuleIdsKnown_CreateWithoutProblems`.

**RulesSubsystem_CatalogToRules_OptionsAndDocument_ProduceFindings**: A rule is created through the catalog with a
validated option that tightens its limit and then checks a two-line document; only the long second line is
reported, at the column after the limit. This scenario is tested by
`RulesSubsystem_CatalogToRules_OptionsAndDocument_ProduceFindings`.

**RulesSubsystem_CatalogToRules_InvalidOptions_ReportedBeforeChecking**: A rule is created with an option of the
wrong kind and an unknown option; no rule is created and both problems are reported by option name. This scenario
is tested by `RulesSubsystem_CatalogToRules_InvalidOptions_ReportedBeforeChecking`.

**RulesSubsystem_CatalogToRules_TwoRulesFromOneCatalog_AreIndependent**: The same rule type is created twice with
different limits and both check the same document; each applies its own limit. This scenario is tested by
`RulesSubsystem_CatalogToRules_TwoRulesFromOneCatalog_AreIndependent`.

**RulesSubsystem_ImplementedRules_CreateFromCatalog_AcceptDefaultsAndRejectUnknownOption**: Every implemented rule is
created through the real catalog without options, with its own identifier and without problems, and is rejected with
a problem that names an option that no rule has. This scenario is tested by
`RulesSubsystem_ImplementedRules_CreateFromCatalog_AcceptDefaultsAndRejectUnknownOption`.

**RulesSubsystem_ImplementedRules_ValidOptionValue_IsAcceptedThroughCatalog**: For each option of each implemented rule
that has options, values of the documented kind and range are given through the real catalog: whole numbers and -1 for
the limits, both boolean values, the three types of `new-lines`, and `false`, `true`, and `non-empty` for `forbid`. Each
creation gives the rule with its own identifier and no problem. This scenario is tested by
`RulesSubsystem_ImplementedRules_ValidOptionValue_IsAcceptedThroughCatalog`.

**RulesSubsystem_ImplementedRules_OneDocument_EachRuleReportsItsFindings**: A document without a start marker, with a
trailing space and a carriage return and line feed on its first line, three blank lines, and a last line that is one
character too long and has no final terminator is checked with every implemented rule; each rule reports its own
finding at its own line and column, the missing start marker at line 1 and the missing end marker at line 4. This
scenario is tested by `RulesSubsystem_ImplementedRules_OneDocument_EachRuleReportsItsFindings`.

**RulesSubsystem_ImplementedRules_SingleViolation_OnlyThatRuleReports**: One document for each implemented rule that
reports with its default options, each with exactly one kind of violation, is checked with every implemented rule; only
the rule that the document violates reports. This scenario is tested by
`RulesSubsystem_ImplementedRules_SingleViolation_OnlyThatRuleReports`.

**RulesSubsystem_SpacingRules_OneDocument_EachRuleReportsItsFindings**: A document with spaces before and after colons,
after a question mark, a flow sequence with a comma that has a space before it and none after it, and a list entry with
too many spaces after its hyphen is checked with every implemented rule; `colons`, `commas`, and `hyphens` each report
their own findings at their own positions. This scenario is tested by
`RulesSubsystem_SpacingRules_OneDocument_EachRuleReportsItsFindings`.

**RulesSubsystem_SpacingRules_MinusOne_SwitchesOffThatCheck**: For each limit of `colons`, `commas`, and `hyphens`,
created through the catalog with the limit set to -1, a text that violates every limit once reports only the findings
of the other limits. This scenario is tested by `RulesSubsystem_SpacingRules_MinusOne_SwitchesOffThatCheck`.

**RulesSubsystem_FlowCollectionRules_OneDocument_EachRuleReportsItsFindings**: A document with a flow mapping and a
flow sequence with spaces inside, and an empty one of each with a space, is checked with every implemented rule;
`braces` and `brackets` each report their own collections with their own words. This scenario is tested by
`RulesSubsystem_FlowCollectionRules_OneDocument_EachRuleReportsItsFindings`.

**RulesSubsystem_FlowCollectionRules_MinusOne_SwitchOffOrInheritTheCheck**: For each limit inside and each limit for
an empty collection of `braces` and `brackets`, created through the catalog with the limit set to -1, a limit inside
is switched off, and an empty collection is held to the limit inside instead. This scenario is tested by
`RulesSubsystem_FlowCollectionRules_MinusOne_SwitchOffOrInheritTheCheck`.

**RulesSubsystem_CommentRules_OneDocument_EachRuleReportsItsFindings**: A document with a shebang, a close comment, a
comment without a starting space, and a block scalar that contains number signs is checked with every implemented rule;
`comments` reports the close comment and the comment without a space, and `comments-indentation` reports nothing. This
scenario is tested by `RulesSubsystem_CommentRules_OneDocument_EachRuleReportsItsFindings`.

**RulesSubsystem_CommentRules_MinusOne_SwitchesOffTheSpacesBeforeComments**: With `min-spaces-from-content` set to -1
through the catalog, a close comment without a starting space is reported only for the missing space. This scenario is
tested by `RulesSubsystem_CommentRules_MinusOne_SwitchesOffTheSpacesBeforeComments`.

**RulesSubsystem_CommentRules_CommentNotIndentedLikeContent_IsReported**: A comment that is indented more than the
entries around it is reported by `comments-indentation` at its number sign, and `comments` reports nothing. This
scenario is tested by `RulesSubsystem_CommentRules_CommentNotIndentedLikeContent_IsReported`.

**RulesSubsystem_IndentationRule_OneDocument_ReportsItsFindings**: A document in which a nested key is indented one
space too far, a list is indented as required, and a list under a key is not indented is checked with every implemented
rule; `indentation` reports the two lines at their first character and no other rule reports. This scenario is tested by
`RulesSubsystem_IndentationRule_OneDocument_ReportsItsFindings`.

**RulesSubsystem_IndentationRule_IndentSequencesOption_ChangesWhatIsReported**: With `indent-sequences` set to `true`,
`false`, `whatever`, and `consistent` through the catalog, a document with an indented list and then one that is not
indented gives the findings of that value. This scenario is tested by
`RulesSubsystem_IndentationRule_IndentSequencesOption_ChangesWhatIsReported`.

**RulesSubsystem_IndentationRule_CheckMultiLineStringsOption_ChecksContinuationLines**: With `check-multi-line-strings`
set through the catalog, the continuation lines of a literal and a quoted scalar are reported only when the option is
true. This scenario is tested by `RulesSubsystem_IndentationRule_CheckMultiLineStringsOption_ChecksContinuationLines`.

**RulesSubsystem_IndentationRule_ExpectedIndentation_ListsEveryLine**: The rule that the catalog creates gives the
indentation that every line of a document has and should have. This scenario is tested by
`RulesSubsystem_IndentationRule_ExpectedIndentation_ListsEveryLine`.

**RulesSubsystem_TokenRules_OnTextWithSyntaxError_DoNotThrowAndStopAtFailure**: A document without a start marker,
with spaces before a colon and a close comment without a starting space on its first line and an unclosed quote on its
last line, is checked with every implemented rule: the start marker, the spaces before the colon, and the comment are
reported and, because the scanner never reached the end of
the stream, no end marker. This scenario is tested by
`RulesSubsystem_TokenRules_OnTextWithSyntaxError_DoNotThrowAndStopAtFailure`.

**RulesSubsystem_TokenRules_CrlfAndLf_GiveSameFindings**: Seven documents, with and without markers, with spacing
violations, with comments, with truthy, octal, and empty values, and with anchors, repeated keys, and plain strings,
give the same findings of the token rules with both line endings. This scenario is tested by
`RulesSubsystem_TokenRules_CrlfAndLf_GiveSameFindings`.

**RulesSubsystem_Catalog_Lists_CannotBeChangedByCallers**: The lists of known and implemented rules are read-only when
cast to `IList<string>`, and a rule is still created from an implemented name. This scenario is tested by
`RulesSubsystem_Catalog_Lists_CannotBeChangedByCallers`.

**RulesSubsystem_ValueRules_OneDocument_EachRuleReportsItsFindings**: A document with a truthy word, an implicit and an
explicit octal number, a decimal without a digit before the point, and an empty value is checked with the four rules
through the catalog, the float rule with its option for the digit before the point; each rule reports its own findings
at its own line and column. This scenario is tested by
`RulesSubsystem_ValueRules_OneDocument_EachRuleReportsItsFindings`.

**RulesSubsystem_ValueRules_Option_ChangesWhatIsReported**: For each option of the four rules, a text is checked through
the catalog with the option on and with the option off (or with a list of allowed words); the option decides how many
findings there are. This scenario is tested by `RulesSubsystem_ValueRules_Option_ChangesWhatIsReported`.

**RulesSubsystem_FloatValuesRule_NoOptions_ReportsNothing**: Created through the catalog without options, the rule for
floating-point numbers reports nothing on a document that has every form that an option can report. This scenario is
tested by `RulesSubsystem_FloatValuesRule_NoOptions_ReportsNothing`.

**RulesSubsystem_ValueRules_TextWithSyntaxError_ReportOnlyBeforeFailure**: A document with one violation of each value
rule before a quoted scalar that is never closed gets the violations before the error and no exception. This scenario is
tested by `RulesSubsystem_ValueRules_TextWithSyntaxError_ReportOnlyBeforeFailure`.

**RulesSubsystem_ValueRules_AstralCharacters_ReportCodePointColumns**: An emoji before a truthy word, an octal number, a
decimal, and an empty flow mapping value counts as one column. This scenario is tested by
`RulesSubsystem_ValueRules_AstralCharacters_ReportCodePointColumns`.

**RulesSubsystem_ValueRules_Edits_FixTheDocumentThroughCatalog**: The edits that each of the four rules gives for a
document are applied to it, and the edited text is the expected canonical text (`true`, the decimal `8` and the quoted
`'0o7'`, `5.0`, and `null`) and has no finding of the rule. This scenario is tested by
`RulesSubsystem_ValueRules_Edits_FixTheDocumentThroughCatalog`.

**RulesSubsystem_KeyAndStringRules_OneDocument_EachRuleReportsItsFindings**: A document with a plain string, an alias
that no anchor declares, and a key that repeats after a key that sorts later is checked with every implemented rule
created from the catalog; `quoted-strings`, `anchors`, `key-duplicates`, and `key-ordering` each report their own
findings with their own words at their own positions. This scenario is tested by
`RulesSubsystem_KeyAndStringRules_OneDocument_EachRuleReportsItsFindings`.

**RulesSubsystem_KeyAndStringRules_WithOptions_ReportWhatTheOptionsAskFor**: A document with repeated and unused
anchors, a repeated merge key, keys that match patterns, and a plain key is checked with the four rules created through
the catalog with options that are not the defaults: the repeated anchor is reported once and the used one is not
reported as unused, the repeated merge key is reported, the ignored keys do not count, and nothing is reported as
redundantly quoted. This scenario is tested by
`RulesSubsystem_KeyAndStringRules_WithOptions_ReportWhatTheOptionsAskFor`.

**RulesSubsystem_KeyAndStringRules_UnusableOptionCombination_IsReportedWithOptionName**: Patterns for an option that the
mode of `required` cannot use are rejected through the catalog with the name of the pattern option, and no rule is
created. This scenario is tested by
`RulesSubsystem_KeyAndStringRules_UnusableOptionCombination_IsReportedWithOptionName`.

**RulesSubsystem_QuotedStrings_OnlyWhenNeeded_ReportsOnlyRedundantQuotes**: With quotes only where they are needed, the
rule created through the catalog reports the quotes of strings that load the same without them, and keeps the quotes of
strings that look like a number or a boolean, of the empty string, of a string with a leading space, and of a string
with a comma in a flow sequence. This scenario is tested by
`RulesSubsystem_QuotedStrings_OnlyWhenNeeded_ReportsOnlyRedundantQuotes`.

**RulesSubsystem_ImplementedRules_InvalidOptionValue_IsReportedWithOptionName**: For each option of every implemented
rule that has options, a value of the wrong kind or out of range (for the spacing options, below -1; for
`allowed-values`, a list with a word that is not one of the 18) gives no rule and one problem that names the option.
This scenario is tested by
`RulesSubsystem_ImplementedRules_InvalidOptionValue_IsReportedWithOptionName`.

**RulesSubsystem_ImplementedRulesWithoutOptions_AnyOption_IsReported**: `trailing-spaces`, `new-line-at-end-of-file`,
and `comments-indentation` report any option as unknown and create no rule. This scenario is tested by
`RulesSubsystem_ImplementedRulesWithoutOptions_AnyOption_IsReported`.

**RulesSubsystem_TokenView_Document_ReportsTokensWithPositionsOfTheLineView**: A document with a flow collection, an
astral character, and carriage return and line feed endings is read through `SourceDocument.Tokens`; every token
position equals the position that the document gives for its offset, and the three spaces between a value indicator
and the next token are found by the offsets. This scenario is tested by
`RulesSubsystem_TokenView_Document_ReportsTokensWithPositionsOfTheLineView`.

**RulesSubsystem_TokenView_Comments_ReportTextAndSurroundingTokens**: A document with an own-line comment, a trailing
comment, number signs in a quoted scalar and a block scalar, a block scalar header comment, and a comment after the
block scalar lists three comments with their text, inline flags, and block scalar flags, each between its tokens.
This scenario is tested by `RulesSubsystem_TokenView_Comments_ReportTextAndSurroundingTokens`.

**RulesSubsystem_PyYamlStrictness_TabAfterValue_StopsTokensAndBareDocumentKeepsThem**: A mapping with a tab after a
value has the failure of the scanner at the tab, tokens that all start before it, and only the comment before it; a bare
document after `...` is a failure of the parser at its first token, and the token view of that text has no failure. This
scenario is tested by `RulesSubsystem_PyYamlStrictness_TabAfterValue_StopsTokensAndBareDocumentKeepsThem`.

**RulesSubsystem_TokenView_TextWithSyntaxError_KeepsTokensBeforeFailure**: A document whose last line has an unclosed
quote has the failure at the quote, the tokens before it, a checked count that leaves out the last two tokens, and the
comment before them. This scenario is tested by
`RulesSubsystem_TokenView_TextWithSyntaxError_KeepsTokensBeforeFailure`.

**RulesSubsystem_FixableRules_FixRemovesTheFindingsAndKeepsTheData**: For each of the 20 fixable rules of the table,
created through the catalog with its defaults, a text that the rule reports is analyzed: every finding of `Check` has a
fix, the edits of all fixes are applied, the rule reports nothing for the result, and the data that the text loads to is
the same (for the four rules with unsafe fixes, with the difference that the rule declares). The
rows are the line rules, the document marker rules, the spacing rules, the flow collection rules, the comment rules, the
value rules, the key order rule, the string quoting rule, and the line-length rule, so this scenario proves the fixes of
each group; the repeated key rule has no row because it has no fix. This scenario is tested by
`RulesSubsystem_FixableRules_FixRemovesTheFindingsAndKeepsTheData`.

**RulesSubsystem_UnsafeRules_AreFixedOnlyWithUnsafeFixes**: For `truthy`, `octal-values`, `float-values`, and
`key-ordering`, a default fixing run leaves the text unchanged, applies nothing, and reports every remaining problem as
not fixable but fixable with the unsafe fixes, while a run with the unsafe fixes rewrites the text and leaves no
problem. This scenario is tested by `RulesSubsystem_UnsafeRules_AreFixedOnlyWithUnsafeFixes`.

**RulesSubsystem_LineLengthFix_KeepsHowValuesAreWrittenAndExplainsTheRest**: The `line-length` rule, created through the
catalog with a limit of 20, breaks a plain value and re-flows a folded paragraph with the data kept, and leaves the
literal line, the key, and the line with a comment behind it without edits and with their reasons. This scenario is
tested by `RulesSubsystem_LineLengthFix_KeepsHowValuesAreWrittenAndExplainsTheRest`.

**RulesSubsystem_FixableRules_ForbiddenFlowCollection_IsReportedWithoutFix**: With the option `forbid`, `braces` and
`brackets` each report their collection and neither has an edit for it. This scenario is tested by
`RulesSubsystem_FixableRules_ForbiddenFlowCollection_IsReportedWithoutFix`.

**RulesSubsystem_ImplementedRules_FixabilityMatchesTheContract**: For every implemented rule created through the
catalog, the fixability that the catalog reports is other than none exactly when the rule implements the fixable
contract, so that `key-duplicates` is report-only, and the pseudo rule `syntax` has none. This scenario is tested by
`RulesSubsystem_ImplementedRules_FixabilityMatchesTheContract`.

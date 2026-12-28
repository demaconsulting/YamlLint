### DirectiveMap

#### Verification Approach

`DirectiveMap` is verified with unit tests in `DirectiveMapTests.cs`. Each test builds a small document with the
`Yaml` test helper, creates the map with the real SharpYaml scanner, and asks which lines a rule is disabled on.
Nothing is mocked. The behavior that the unit depends on in SharpYaml (comments in the text between tokens, tokens
read before a failure kept, the extent of the scalar tokens) is pinned separately by the OTS tests.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- `disable` and `enable` take effect on their own line and keep their effect on later lines, with and without rule
  lists, and several directives add up.
- `disable-line` applies to its own line when it trails content and to the next line when it is alone on a line
  (indented or not).
- `disable-file` counts only as the whole first line.
- Names that are not rules have no effect; comments that merely resemble a directive are ignored; text in quoted,
  plain, and block scalars is never a directive.
- Directives before a scanner failure, and before error tokens that the scanner reports forever, still apply, and
  creating the map ends.
- The supported line endings are the line feed and the carriage return followed by a line feed, which give the same
  disabled lines; a lone carriage return is not a line ending; a last line without a terminator, the empty text, and
  a `null` document are handled.

#### Test Scenarios

**DirectiveMap_Create_NoDirectives_DisablesNothing**: An ordinary comment disables nothing. This scenario is tested
by `DirectiveMap_Create_NoDirectives_DisablesNothing`.

**DirectiveMap_IsDisabled_DisableWithoutRules_DisablesAllRulesFromItsLine**: A `disable` on line 2 disables every
rule from line 2 on and not the syntax pseudo-rule. This scenario is tested by
`DirectiveMap_IsDisabled_DisableWithoutRules_DisablesAllRulesFromItsLine`.

**DirectiveMap_IsDisabled_DisableWithRules_DisablesOnlyListedRules**: A `disable` with two `rule:` items disables
those two rules only. This scenario is tested by `DirectiveMap_IsDisabled_DisableWithRules_DisablesOnlyListedRules`.

**DirectiveMap_IsDisabled_EnableAfterDisable_EndsRangeOnItsOwnLine**: An `enable` ends the range on its own line.
This scenario is tested by `DirectiveMap_IsDisabled_EnableAfterDisable_EndsRangeOnItsOwnLine`.

**DirectiveMap_IsDisabled_EnableWithRules_ReEnablesOnlyListedRules**: An `enable` with a rule list re-enables that
rule while the others stay disabled. This scenario is tested by
`DirectiveMap_IsDisabled_EnableWithRules_ReEnablesOnlyListedRules`.

**DirectiveMap_IsDisabled_SeveralDisables_AddUp**: Two `disable` comments with different rules add up from their own
lines. This scenario is tested by `DirectiveMap_IsDisabled_SeveralDisables_AddUp`.

**DirectiveMap_IsDisabled_TrailingDisable_AppliesFromItsLine**: A trailing `disable` applies from its own line on.
This scenario is tested by `DirectiveMap_IsDisabled_TrailingDisable_AppliesFromItsLine`.

**DirectiveMap_IsDisabled_TrailingDisableLine_AppliesToItsOwnLine**: A trailing `disable-line` disables its own line
only. This scenario is tested by `DirectiveMap_IsDisabled_TrailingDisableLine_AppliesToItsOwnLine`.

**DirectiveMap_IsDisabled_OwnLineDisableLine_AppliesToNextLine**: A `disable-line` alone on a line, indented or not,
disables the next line only. This scenario is tested by
`DirectiveMap_IsDisabled_OwnLineDisableLine_AppliesToNextLine`.

**DirectiveMap_IsDisabled_DisableLineWithRules_DisablesOnlyListedRules**: A `disable-line` with a rule list disables
that rule only. This scenario is tested by `DirectiveMap_IsDisabled_DisableLineWithRules_DisablesOnlyListedRules`.

**DirectiveMap_FileDisabled_DisableFileOnFirstLine_IsTrue**: A first line `# yamllint disable-file`, also with no
space after the number sign or with extra spaces around it, disables the file. This scenario is tested by
`DirectiveMap_FileDisabled_DisableFileOnFirstLine_IsTrue`.

**DirectiveMap_FileDisabled_DisableFileNotOnFirstLine_IsFalse**: The same comment on line 2, trailing content,
indented, with two spaces before the word, or with a rule list does nothing. This scenario is tested by
`DirectiveMap_FileDisabled_DisableFileNotOnFirstLine_IsFalse`.

**DirectiveMap_IsDisabled_UnknownRuleId_DoesNotDisableKnownRules**: A `rule:` item that is not a rule disables no
rule. This scenario is tested by `DirectiveMap_IsDisabled_UnknownRuleId_DoesNotDisableKnownRules`.

**DirectiveMap_IsDisabled_NearMissComment_IsNotADirective**: Sixteen comments that resemble a directive (a hyphen,
no space or more than one space after the number sign or between the words and items, an unknown word, a longer
word, an upper-case word, a trailing note, and others) are not directives, as in yamllint. This scenario is tested
by `DirectiveMap_IsDisabled_NearMissComment_IsNotADirective`.

**DirectiveMap_IsDisabled_HashInsideScalars_IsNotADirective**: Directive-like text in a double-quoted scalar, a block
scalar, and a plain scalar disables nothing. This scenario is tested by
`DirectiveMap_IsDisabled_HashInsideScalars_IsNotADirective`.

**DirectiveMap_IsDisabled_ScannerFailureAfterDirective_KeepsEarlierDirectives**: A directive before an unclosed flow
sequence still applies. This scenario is tested by
`DirectiveMap_IsDisabled_ScannerFailureAfterDirective_KeepsEarlierDirectives`.

**DirectiveMap_Create_ScannerErrorTokens_EndsAndKeepsEarlierDirectives**: A directive before a plain scalar that is
followed by a mapping key, on which the scanner reports error tokens without end, still applies, and the creation
returns. This scenario is tested by `DirectiveMap_Create_ScannerErrorTokens_EndsAndKeepsEarlierDirectives`.

**DirectiveMap_IsDisabled_CrlfDocument_FindsDirectives**: Directives are found with carriage return and line feed
line endings. This scenario is tested by `DirectiveMap_IsDisabled_CrlfDocument_FindsDirectives`.

**DirectiveMap_IsDisabled_SupportedLineEndings_GiveSameDisabledLines**: The same range, `enable`, and own-line
`disable-line` directives disable the same lines with line feed endings and with carriage return and line feed
endings. This scenario is tested by `DirectiveMap_IsDisabled_SupportedLineEndings_GiveSameDisabledLines`.

**DirectiveMap_IsDisabled_LoneCarriageReturn_IsNotALineEnding**: A `disable` comment that follows a lone carriage
return is not on a line of the document and disables nothing. This scenario is tested by
`DirectiveMap_IsDisabled_LoneCarriageReturn_IsNotALineEnding`.

**DirectiveMap_IsDisabled_DirectiveOnLastLineWithoutTerminator_IsFound**: A trailing `disable-line` on a last line
without a terminator is found. This scenario is tested by
`DirectiveMap_IsDisabled_DirectiveOnLastLineWithoutTerminator_IsFound`.

**DirectiveMap_Create_EmptyText_DisablesNothing**: The empty text has no directives. This scenario is tested by
`DirectiveMap_Create_EmptyText_DisablesNothing`.

**DirectiveMap_Create_NullDocument_ThrowsArgumentNullException**: A `null` document is rejected. This scenario is
tested by `DirectiveMap_Create_NullDocument_ThrowsArgumentNullException`.

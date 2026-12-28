### SettingsLoader

#### Verification Approach

`SettingsLoader` is verified with unit tests in `SettingsLoaderTests.cs` (text of configurations) and
`SettingsLoaderFileTests.cs` (`extends` and loading from files). The configurations are strings in the tests,
because several are deliberately invalid and bad YAML must not be stored in `.yaml` files of the repository, which
the repository's own YAML linter checks. Tests that need files build them in a unique temporary folder (the
`TempDirectory` test helper) and pass paths explicitly, so no test depends on the current directory. The unit
uses SharpYaml, the real rule catalog, and the real ignore pattern set without mocking, so the tests also prove the
integration with them; the behavior of SharpYaml that the loader relies on is verified by the OTS tests in
`test/OtsSoftwareTests`. Positions are asserted exactly, because a position is part of the contract: the first
line is line 1 and the first column is column 1.

#### Test Environment

N/A - standard test environment with a writable temporary folder.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Each of the three forms of a rule, the levels, the options, the ignored paths in all their forms, the file
  patterns, the locale, and `extends` with presets and files load as documented.
- A configuration that extends nothing enables no rule; an empty configuration is valid.
- All 23 rule names are accepted; an unknown rule name, an unknown top-level key, an invalid option of an
  implemented rule, and a value of the wrong shape are errors at the offending key or value.
- The options of a rule that is not implemented are accepted without checking.
- A cycle of files, a missing file, malformed YAML, a duplicate key, and several documents are errors with a
  position, and all errors of a configuration are returned together in position order, with the errors of extended
  files after them and their own file name.
- A failed load returns no settings; a missing file is a diagnostic without a position; cancellation throws.

#### Test Scenarios

**Rule forms and structure.** `SettingsLoader_Parse_RuleValueForms_EnableDisableAndMapping` loads `enable`,
`disable`, and a mapping on top of the default preset. `SettingsLoader_Parse_NoExtends_EnablesOnlyNamedRules`
checks that a configuration without `extends` enables only the rules it names.
`SettingsLoader_Parse_EmptyConfiguration_EnablesNothing` loads an empty text, a comment, a bare document marker,
and a null document. `SettingsLoader_Parse_LeadingByteOrderMark_IsIgnored` loads text that starts with U+FEFF.
`SettingsLoader_Parse_Level_ErrorWarningAndInvalid` reads both levels and reports an invalid level at its value.
`SettingsLoader_Parse_InvalidRuleValue_ReportsPosition` reports a number, a list, and a word as rule values at
their positions. `SettingsLoader_Parse_UnknownTopLevelKey_ReportsKeyPosition` reports a misspelled top-level key
at the key. `SettingsLoader_Parse_WrongShapes_AreErrors` reports a list as the configuration, a list as `rules`,
and a scalar as `rules`. `SettingsLoader_Parse_EmptyRules_IsAccepted` accepts an empty `rules:`.
`SettingsLoader_Parse_NullArguments_ThrowArgumentNullException` rejects null text and data.
`SettingsLoader_Parse_ConcurrentCalls_GiveEqualResults` loads one configuration from many threads at once.
These scenarios are tested by the tests named in them.

**Rule names and options.** `SettingsLoader_Parse_AllRuleNames_AreAccepted` enables each of the 23 names.
`SettingsLoader_Parse_UnknownRule_ReportsPositionAndSuggestion` reports a near miss with a suggestion, and a far
name without one. `SettingsLoader_Parse_ImplementedRuleOptions_AreReadWithKindsAndPositions` reads integer, boolean,
and text options and their positions. `SettingsLoader_Parse_InvalidOptionValue_ReportsPositionAtValue` reports a
wrong type, a wrong choice, and a negative number, each at its value with the rule name and the help pointer.
`SettingsLoader_Parse_UnknownOptionOfImplementedRule_IsError` reports a misspelled option and an option of a rule
that has none. `SettingsLoader_Parse_OptionScalarKinds_FollowQuotingAndSpelling` pins how quoting and spelling
decide boolean, integer, and text. `SettingsLoader_Parse_OptionValueNullOrMapping_IsError` reports null, mapping,
and nested values. These scenarios are tested by the tests named in them.

**Ignored paths, file patterns, and locale.** `SettingsLoader_Parse_IgnoreBlockString_IsReadAsPatterns` and
`SettingsLoader_Parse_IgnoreList_IsReadAsPatterns` read both forms and check the decisions of the patterns.
`SettingsLoader_Parse_IgnoreWrongForms_AreErrors` reports both keys together, a mapping, and a list with a mapping.
`SettingsLoader_Parse_RuleIgnore_BlockAndList` and `SettingsLoader_Parse_RuleIgnoreAndIgnoreFromFile_IsError` do the
same for one rule. `SettingsLoader_Parse_IgnoreFromFile_ReadsFilesRelativeToBaseDirectory`,
`SettingsLoader_Parse_RuleIgnoreFromFile_ReadsFile`, and
`SettingsLoader_Parse_IgnoreFromFileMissing_ReportsPositionedError` cover files of patterns, including CRLF line
endings, a list of files, and every unreadable file reported at its item.
`SettingsLoader_Parse_YamlFiles_ListIsReadAndWrongShapesAreErrors`, `SettingsLoader_Parse_EmptyYamlFiles_IsAccepted`,
and `SettingsLoader_Parse_Locale_IsAcceptedAndValidated` cover the file patterns and the locale. These scenarios are
tested by the tests named in them.

**Configuration data.** `SettingsLoader_ParseConfigData_PresetName_GivesPreset` returns the presets for their names,
`SettingsLoader_ParseConfigData_InlineFlowMapping_ExtendsAndOverrides` loads the inline example of the yamllint
documentation, and `SettingsLoader_ParseConfigData_Invalid_NamesTheDataAsSource` reports errors with the source
`<config-data>`. These scenarios are tested by the tests named in them.

**Extends.** `SettingsLoader_Parse_ExtendsDefault_GivesPresetWithChanges` and
`SettingsLoader_Parse_ExtendsRelaxed_MergesOptionsWithPresetOptions` extend the presets.
`SettingsLoader_Parse_ExtendsPresetName_WinsOverFileOfSameName` checks that the preset name wins over a file.
`SettingsLoader_LoadFileAsync_ExtendsRelativeFile_OverlaysChildOnBase` extends a file in a sibling folder.
`SettingsLoader_LoadFileAsync_ChildIgnoreAndYamlFiles_ReplaceBase` checks that stated top-level values replace the
base. `SettingsLoader_LoadFileAsync_ExtendsChain_ResolvesEachRelativeToItsFile` follows three files.
`SettingsLoader_LoadFileAsync_ExtendsCycle_ReportsErrorAtExtendsValue` and
`SettingsLoader_LoadFileAsync_ExtendsItself_IsCycle` report cycles once at the `extends` value where the cycle closes.
`SettingsLoader_Parse_ExtendsMissingFile_ReportsErrorAtValue` and `SettingsLoader_Parse_ExtendsInvalidValue_IsError`
report a missing file and invalid values. These scenarios are tested by the tests named in them.

**Errors.** `SettingsLoader_Parse_BadIndentation_ReportsSyntaxErrorPosition` reports bad indentation on its line.
`SettingsLoader_Parse_UnclosedFlowSequence_ReportsSomePosition` reports a failure that has no position from the parser
at some position inside the text. `SettingsLoader_Parse_DuplicateKey_ReportsSecondKey` reports a repeated key at the
second key. `SettingsLoader_Parse_AliasAsKey_HitsDuplicateKeyCheck` checks that an alias used as a key is a repeated key
too, reported at the key of its anchor as before. `SettingsLoader_Parse_RecursiveAlias_IsReportedWithoutOverflow` checks
that a mapping or a list that holds itself through an alias gives ordinary diagnostics.
`SettingsLoader_Parse_Aliases_UndefinedIsErrorAndDefinedIsShared` reports an alias to a missing anchor and reads a
defined alias as the node of its anchor, `SettingsLoader_Parse_AliasErrors_AreReportedAtTheStartOfTheText` checks that
the position of that error, and of an alias that is the whole document, is the start of the text as before,
`SettingsLoader_Parse_SecondDocument_IsReportedWhereTheReaderBeforePutIt`,
`SettingsLoader_Parse_DoubleQuotedContinuationNotIndented_UsesTheOldWords`, and
`SettingsLoader_Parse_LineSeparatorCharacter_CountsAsALine` check the position of an error of an empty or a second
document, the wording of an unindented double-quoted continuation, and the lines of line separator characters,
`SettingsLoader_Parse_NestingBeyondTheLimit_IsReportedWhereTheReaderBeforePutIt` checks the position of the nesting
error, and `SettingsLoader_Parse_NestingBeyondOneHundredLevels_IsError` reports a configuration nested more than 100
levels. `SettingsLoader_Parse_MultipleDocuments_IsError` reports a second document.
`SettingsLoader_Parse_SeveralErrors_AreCollectedAndSortedByPosition` collects five errors of different kinds and checks
their order. `SettingsLoadResult_Outcome_SettingsOrDiagnosticsNeverBoth` checks the result invariant.
`SettingsDiagnostic_ToString_FormatsKnownLocationParts` checks the text form with and without a file and a position.
`SettingsLoader_LoadFileAsync_ErrorInExtendedFile_IsReportedWithItsFile` checks that an error in an extended file
carries that file's name and position and follows the errors of the extending file. These scenarios are tested by the
tests named in them.

**Files.** `SettingsLoader_LoadFileAsync_ValidFile_LoadsSettings` loads a file and names it in a diagnostic.
`SettingsLoader_LoadFileAsync_MissingFile_ReturnsDiagnosticWithoutPosition` reports a missing file without a position.
`SettingsLoader_LoadFileAsync_ByteOrderMarkFiles_Load` loads UTF-8 and UTF-16 files that start with a byte order mark.
`SettingsLoader_LoadFileAsync_CanceledToken_ThrowsOperationCanceledException` checks cancellation, and
`SettingsLoader_LoadFileAsync_NullOrEmptyPath_Throws` rejects null and empty paths. These scenarios are tested by the
tests named in them.

**Quoted list items.** `SettingsLoader_Parse_UnquotedBooleanInListOption_IsErrorAtItem` gives `truthy: allowed-values`,
`key-ordering: ignored-keys`, and `quoted-strings: extra-allowed` an unquoted `on`, `true`, `No`, `OFF`, or number and
checks one error at the item whose message asks for the quoted spelling.
`SettingsLoader_Parse_QuotedBooleanWordsInListOption_AreAcceptedAsText` checks that the quoted words load.
`SettingsLoader_Parse_Yaml11BooleanSpellings_AreBooleansNotText` checks that `No` and `on` are booleans for a boolean
option and an error for `locale`. These scenarios are tested by the tests named in them.

**Text values and ignore forms.** `SettingsLoader_Parse_TypedScalarWhereTextRequired_IsErrorAtValue` gives an unquoted
boolean, integer, float, hexadecimal number, or `.inf` where `ignore`, `ignore-from-file`, `yaml-files`, a rule's
`ignore`, or `locale` need text, and checks one error at the value of each.
`SettingsLoader_Parse_QuotedOrTextLikeScalars_AreAcceptedAsText` checks that the same spellings are text when they are
quoted, that text that merely looks like a number (`1.2.3`, `0xZZ`) is text, and that a literal block of digits is a
pattern. `SettingsLoader_Parse_IgnoreFromFileBeforeIgnore_ReportsIgnoreKey` checks that giving both ignore forms is
reported at the key that comes second when it is `ignore`.
`SettingsLoader_Parse_UnknownRuleAndInvalidOptions_AreReportedTogether` checks that an unknown rule and an unknown,
mistyped, and out-of-range option are all reported at their lines. These scenarios are tested by the tests named in
them.

### RuleOptions

#### Verification Approach

`RuleOptions` is verified with unit tests in `RuleOptionsTests.cs`. The unit depends only on the .NET base
class library, so no mocking is required: the tests create values and readers directly and assert on the values,
the problems, and the thrown exceptions.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Each factory produces a value of the right kind that only its own accessor returns.
- Equality compares kind and content, and ignores the source position.
- The reader returns defaults for unset options, returns valid values, treats the range boundaries as inclusive,
  and reports unknown options, wrong kinds, and out-of-range values together with the option name.
- Option names are case-sensitive.
- The options that are a whole number or a word, and a boolean or some words, give the number, the word, or the value,
  give the default when they are not set, and report any other value with the option name and what is accepted.
- The option that says which flow collections are forbidden accepts `true`, `false`, and the word `non-empty` only,
  defaults to `false`, and reports any other value with the option name and what is accepted.
- A list option whose items must come from a fixed set of choices returns the list that is set (the empty list too) or
  the default, and reports a value that is not a list or an item that is not a choice, with the option name and the
  choices.

#### Test Scenarios

**OptionValue_Factories_EachKind_HoldContent**: One value of each kind holds its content through the matching
accessor. This scenario is tested by `OptionValue_Factories_EachKind_HoldContent`.

**OptionValue_TryGet_WrongKind_ReturnsFalse**: An accessor for another kind returns `false` with a neutral value.
This scenario is tested by `OptionValue_TryGet_WrongKind_ReturnsFalse`.

**OptionValue_Position_CreatedInCode_IsNull**: A value created in code has no line or column. This scenario is
tested by `OptionValue_Position_CreatedInCode_IsNull`.

**OptionValue_WithPosition_Positioned_StoresPositionOnCopy**: A position is stored on a copy, the original stays
without a position, and the two are equal. This scenario is tested by
`OptionValue_WithPosition_Positioned_StoresPositionOnCopy`.

**OptionValue_WithPosition_BelowOne_ThrowsArgumentOutOfRangeException**: A line or column of 0 is rejected. This
scenario is tested by `OptionValue_WithPosition_BelowOne_ThrowsArgumentOutOfRangeException`.

**OptionValue_Equals_SameAndDifferentValues_ComparesKindAndContent**: Equal content is equal with equal hash
codes; different content, list order, text case, or kind is not equal. This scenario is tested by
`OptionValue_Equals_SameAndDifferentValues_ComparesKindAndContent`.

**OptionValue_List_SourceChangedLater_ValueUnchanged**: Changing the source list after creation does not change
the value. This scenario is tested by `OptionValue_List_SourceChangedLater_ValueUnchanged`.

**OptionValue_TryGetList_CastToMutableCollection_CannotChangeValue**: The list that `TryGetList` returns is not an
array, is read-only when cast to `IList<string>`, rejects writes, and leaves the value unchanged. This scenario is
tested by `OptionValue_TryGetList_CastToMutableCollection_CannotChangeValue`.

**OptionValue_Factories_NullArguments_ThrowsArgumentNullException**: A `null` text, list, or list item is
rejected. This scenario is tested by `OptionValue_Factories_NullArguments_ThrowsArgumentNullException`.

**OptionValue_ToString_EachKind_IsReadable**: Each kind has a readable text form. This scenario is tested by
`OptionValue_ToString_EachKind_IsReadable`.

**OptionReader_Read_NoOptions_ReturnsDefaults**: A reader over no options returns the defaults and no problems.
This scenario is tested by `OptionReader_Read_NoOptions_ReturnsDefaults`.

**OptionReader_Read_ValidValues_ReturnsSetValues**: Valid values of every kind are returned and no problem is
reported. This scenario is tested by `OptionReader_Read_ValidValues_ReturnsSetValues`.

**OptionReader_ReadInteger_RangeBoundaries_AreInclusive**: With the range 0 to 10, the values -1 and 11 are
rejected with a message that names the range, and 0 and 10 are accepted. This scenario is tested by
`OptionReader_ReadInteger_RangeBoundaries_AreInclusive`.

**OptionReader_Read_WrongKinds_ReportsProblems**: Values of the wrong kind, a text that is not a choice, and a
negative number are reported in order with what is accepted, and the defaults are returned. This scenario is
tested by `OptionReader_Read_WrongKinds_ReportsProblems`.

**OptionReader_Constructor_UnknownOptions_ReportsEachInOrdinalOrder**: Unknown options are reported in ordinal
order with the list of allowed options. This scenario is tested by
`OptionReader_Constructor_UnknownOptions_ReportsEachInOrdinalOrder`.

**OptionReader_Constructor_RuleWithoutOptions_ReportsAnyOption**: For a rule without options, any option is
reported as unknown and the message says that the rule has no options. This scenario is tested by
`OptionReader_Constructor_RuleWithoutOptions_ReportsAnyOption`.

**OptionReader_Constructor_DifferentCase_IsUnknown**: An option whose name differs only in case is unknown and
does not set the known option. This scenario is tested by `OptionReader_Constructor_DifferentCase_IsUnknown`.

**OptionReader_Constructor_NullArguments_ThrowsArgumentNullException**: `null` options or known names are
rejected. This scenario is tested by `OptionReader_Constructor_NullArguments_ThrowsArgumentNullException`.

**OptionReader_ReadFlowForbid_AcceptedValues_ReturnTheMode**: `true`, `false`, and the word `non-empty` give the modes
`All`, `No`, and `NonEmpty`, and an option that is not set gives `No`, without a problem. This scenario is tested by
`OptionReader_ReadFlowForbid_AcceptedValues_ReturnTheMode`.

**OptionReader_ReadFlowForbid_OtherValues_ReportsProblem**: A number, other text, the word in another case, a quoted
`true`, and a list are each reported with the option name and what is accepted, and give `No`. This scenario is tested
by `OptionReader_ReadFlowForbid_OtherValues_ReportsProblem`.

**OptionReader_ReadIntegerOrWord_AcceptedValues_ReturnTheNumberOrNull**: A whole number from the minimum, including the
largest, gives the number, and the word gives `null`, without a problem. This scenario is tested by
`OptionReader_ReadIntegerOrWord_AcceptedValues_ReturnTheNumberOrNull`.

**OptionReader_ReadIntegerOrWord_NotSet_ReturnsTheDefault**: An option that is not set gives the default, whether it is
a number or `null`, without a problem. This scenario is tested by
`OptionReader_ReadIntegerOrWord_NotSet_ReturnsTheDefault`.

**OptionReader_ReadIntegerOrWord_OtherValues_ReportsProblem**: A boolean, other text, the word in another case, a quoted
number, a number below the minimum, and a list are each reported with the option name and what is accepted, and give the
default. This scenario is tested by `OptionReader_ReadIntegerOrWord_OtherValues_ReportsProblem`.

**OptionReader_ReadBooleanOrWord_AcceptedValues_ReturnTheValue**: `true`, `false`, and each word give `true`, `false`,
or the word, and an option that is not set gives the default, without a problem. This scenario is tested by
`OptionReader_ReadBooleanOrWord_AcceptedValues_ReturnTheValue`.

**OptionReader_ReadBooleanOrWord_OtherValues_ReportsProblem**: A number, other text, a word in another case, a quoted
`true`, and a list are each reported with the option name and what is accepted, and give the default. This scenario is
tested by `OptionReader_ReadBooleanOrWord_OtherValues_ReportsProblem`.

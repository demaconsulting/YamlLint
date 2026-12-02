### ScalarQuoting

#### Verification Approach

`ScalarQuoting` is verified with unit tests in `ScalarQuotingTests.cs`. The helper depends only on the YAML scanner and
the .NET base class library, which are real in the tests, so no mocking is used. The expected decisions are those of
yamllint 1.38 for the same strings under `required: only-when-needed`, which were compared with the helper on more than
1,400 strings in six positions (a block value, a sequence item, a flow sequence, a flow mapping, a key, and the only
item of a flow sequence), in single and double quotes.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Texts that resolve to another type under YAML 1.1 need quotes, and other text resolves to a string.
- A string that reads back as one plain scalar with the same value needs no quotes, in a block and in a flow collection.
- A string with white space at an end, a tab, a line break, a control character, a lone surrogate, or text that reads as
  an indicator, a comment, or a mapping needs quotes.
- A string with a comma or a bracket or brace needs quotes inside a flow collection only.
- A plain spelling in a flow collection that starts or ends with a colon, has a question mark, or, for a key, has a
  colon is reported as read differently by some loader.
- The empty text cannot be plain, a surrogate pair is accepted, and a `null` text is rejected, naming the value.

#### Test Scenarios

**ScalarQuoting_RequiresQuotes_PlainReadableString_ReturnsFalseInBlockAndFlow**: Texts that load as a string and read
back as one plain scalar need no quotes. This scenario is tested by
`ScalarQuoting_RequiresQuotes_PlainReadableString_ReturnsFalseInBlockAndFlow`.

**ScalarQuoting_RequiresQuotes_TextOfAnotherType_ReturnsTrueInBlockAndFlow**: Texts that resolve to another type need
quotes. This scenario is tested by `ScalarQuoting_RequiresQuotes_TextOfAnotherType_ReturnsTrueInBlockAndFlow`.

**ScalarQuoting_RequiresQuotes_TextThatIsNotPlainReadable_ReturnsTrueInBlockAndFlow**: Texts that a plain scalar cannot
hold need quotes. This scenario is tested by
`ScalarQuoting_RequiresQuotes_TextThatIsNotPlainReadable_ReturnsTrueInBlockAndFlow`.

**ScalarQuoting_RequiresQuotes_FlowIndicator_NeedsQuotesInFlowOnly**: The flow indicators need quotes inside a flow
collection only. This scenario is tested by `ScalarQuoting_RequiresQuotes_FlowIndicator_NeedsQuotesInFlowOnly`.

**ScalarQuoting_IsAmbiguousInFlow_Text_FollowsWhatLoadersRead**: A text that starts or ends with a colon, has a question
mark, or, for a key, has a colon is ambiguous in a flow collection. This scenario is tested by
`ScalarQuoting_IsAmbiguousInFlow_Text_FollowsWhatLoadersRead`.

**ScalarQuoting_RequiresQuotes_LoneSurrogate_ReturnsTrue**: A lone surrogate, which is not a character of the YAML
character set, needs quotes. This scenario is tested by `ScalarQuoting_RequiresQuotes_LoneSurrogate_ReturnsTrue`.

**ScalarQuoting_CanBePlain_SurrogatePair_ReturnsTrue**: A pair of surrogates, which is one character, is accepted. This
scenario is tested by `ScalarQuoting_CanBePlain_SurrogatePair_ReturnsTrue`.

**ScalarQuoting_ResolvesToString_Text_FollowsYaml11**: Validates the resolution of a plain scalar to a string under the
rules of YAML 1.1. This scenario is tested by `ScalarQuoting_ResolvesToString_Text_FollowsYaml11`.

**ScalarQuoting_CanBePlain_EmptyText_ReturnsFalse**: The empty text can not be written as a plain scalar. This scenario
is tested by `ScalarQuoting_CanBePlain_EmptyText_ReturnsFalse`.

**ScalarQuoting_CanBePlain_TextOfAnotherType_ReturnsTrue**: A text that resolves to another type can still be written as
a plain scalar. This scenario is tested by `ScalarQuoting_CanBePlain_TextOfAnotherType_ReturnsTrue`.

**ScalarQuoting_Methods_NullValue_ThrowArgumentNullException**: Null arguments are rejected. This scenario is tested by
`ScalarQuoting_Methods_NullValue_ThrowArgumentNullException`.

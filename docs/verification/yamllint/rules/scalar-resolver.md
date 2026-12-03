### ScalarResolver

#### Verification Approach

`ScalarResolver` is verified with unit tests in `ScalarResolverTests.cs`. The unit is a pure function of a string, so
nothing is mocked. The tests are written over tables of spellings and the canonical form that each has to give, which is
the YAML 1.1 behavior of PyYAML that yamllint loads with. The YAML 1.2 core schema reading (`CanonicalYaml12`) is
verified through its effect in the data comparison, in the tests of `DataSnapshot` that compare a value under both
schemas.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Every spelling of null, boolean, integer (decimal, binary, octal, hexadecimal, sexagesimal, with underscores), float,
  timestamp, and the merge key gives the canonical form of its type and value.
- Different spellings of one number share one form; text that no type matches gives a string form.
- Under the YAML 1.2 core schema only `true` and `false` are booleans, `010` is the number 10, `0o10` is octal, and
  there are no underscores, sexagesimal numbers, or timestamps, so `yes`, `1_000`, and `2001-01-01` are text.
- A null value is rejected.

#### Test Scenarios

**Typed spellings**: Each spelling of the implicit types gives its canonical form. Tested by
`ScalarResolver_Canonical_TypedSpelling_ReturnsCanonicalForm`.

**Same number**: Spellings of one number share one form. Tested by
`ScalarResolver_Canonical_SpellingsOfOneNumber_ShareOneForm`.

**Text**: Text that looks like a type but is not one gives the string form. Tested by
`ScalarResolver_Canonical_UntypedSpelling_ReturnsTextWithMarker`.

**YAML 1.2 reading**: A value that is the same under both schemas compares equal, and unquoting a value that is text
under one schema and another type under the other makes the data differ. Tested through
`DataSnapshot_IsEquivalentTo_SameValueUnderBothSchemas_ReturnsTrue` and
`DataSnapshot_IsEquivalentTo_UnquotingChangesAValueUnderOneSchema_ReturnsFalse`.

**Null value**: A null value is rejected. Tested by `ScalarResolver_Canonical_NullValue_ThrowsArgumentNullException`.

**YAML 1.2 spellings**: Under the core schema only `true` and `false` are booleans, an integer is decimal, `0o` octal,
or `0x` hexadecimal, and `yes`, a leading zero, underscores, sexagesimal numbers, binary, and timestamps are text or
other numbers; the two schemas agree on the shared spellings and differ on the others. The `0o` and `0x` spellings are
unsigned, so `-0x1` and `+0o10` are text, and no spelling (incomplete, signed, underscored, sexagesimal, or of any
length) makes either reading throw. Tested by
`ScalarResolver_CanonicalYaml12_Spelling_ReturnsTheCoreSchemaForm`,
`ScalarResolver_CanonicalYaml12_AgainstYamlOneOne_AgreesOnSharedSpellingsAndDiffersOnTheOthers`,
`ScalarResolver_Canonical_NumberLikeEdgeSpellings_NeverThrow`, and
`FixingSubsystem_IntegerSpellingsAsValues_NeverThrow`.

**YAML 1.2 null value**: A null value is rejected. Tested by
`ScalarResolver_CanonicalYaml12_NullValue_ThrowsArgumentNullException`.

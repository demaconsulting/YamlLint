### ScalarResolver

#### Verification Approach

`ScalarResolver` is verified with unit tests in `ScalarResolverTests.cs`. The unit is a pure function of a string, so
nothing is mocked. The tests are written over tables of spellings and the canonical form that each has to give, which is
the YAML 1.1 behavior of PyYAML that yamllint loads with.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- Every spelling of null, boolean, integer (decimal, binary, octal, hexadecimal, sexagesimal, with underscores), float,
  timestamp, and the merge key gives the canonical form of its type and value.
- Different spellings of one number share one form; text that no type matches gives a string form.
- A null value is rejected.

#### Test Scenarios

**Typed spellings**: Each spelling of the implicit types gives its canonical form. Tested by
`ScalarResolver_Canonical_TypedSpelling_ReturnsCanonicalForm`.

**Same number**: Spellings of one number share one form. Tested by
`ScalarResolver_Canonical_SpellingsOfOneNumber_ShareOneForm`.

**Text**: Text that looks like a type but is not one gives the string form. Tested by
`ScalarResolver_Canonical_UntypedSpelling_ReturnsTextWithMarker`.

**Null value**: A null value is rejected. Tested by `ScalarResolver_Canonical_NullValue_ThrowsArgumentNullException`.

## TestResults Verification

This document provides the verification evidence for the TestResults OTS software item. Requirements for this OTS
item are defined in the TestResults OTS Software Requirements document.

### Required Functionality

TestResults (`YamlLint-OTS-TestResults-Trx` and `YamlLint-OTS-TestResults-JUnit`) shall serialize the results of the
self-validation of the tool to TRX XML and to JUnit XML, with the name and the outcome of each test and the message of
a failed test, and read both formats back.

### Verification Approach

TestResults is a runtime library with no self-validation mode, so it is verified by integration tests in the dedicated
OTS test project `test/OtsSoftwareTests` (`TestResultsTests.cs`), which reference the TestResults package directly and
not the YamlLint projects. Each test builds a collection with one passed and one failed result, as the self-validation
builds them, serializes it, and parses the XML. No files are needed. The self-validation tests of the tool
(`ValidationTests.cs`) show the same packages working inside the tool, and are the evidence of the unit requirements
that depend on this item.

### Test Scenarios

#### TRX output holds names, outcomes, and the failure message

**Scenario**: A passed and a failed result are serialized with `TrxSerializer`.

**Expected**: The output is well-formed XML with the root `TestRun`, one `UnitTestResult` for each test in order with
the attributes `testName` and `outcome` (`Passed` and `Failed`), and a `Message` that holds the failure message. This
scenario is tested by `TestResults_TrxSerializer_PassedAndFailedResults_WritesNamesOutcomesAndMessage`.

#### TRX output is read back

**Scenario**: The TRX text of a passed and a failed result is read with `TrxSerializer.Deserialize` and identified
with `Serializer.Identify`.

**Expected**: The tests and outcomes are the same, and the format is TRX. This scenario is tested by
`TestResults_TrxSerializer_RoundTrip_ReadsBackNamesAndOutcomes`.

#### JUnit output holds cases, the failure, and the counts

**Scenario**: A passed and a failed result are serialized with `JUnitSerializer`.

**Expected**: The output is well-formed XML with the root `testsuites`, one `testcase` for each test in order with its
`name`, a `failure` element with the message in the failed case only, and a `testsuite` with 2 tests and 1 failure. This
scenario is tested by `TestResults_JUnitSerializer_PassedAndFailedResults_WritesCasesFailureAndCounts`.

#### JUnit output is read back

**Scenario**: The JUnit text of a passed and a failed result is read with `JUnitSerializer.Deserialize` and identified
with `Serializer.Identify`.

**Expected**: The tests and outcomes are the same, and the format is JUnit. This scenario is tested by
`TestResults_JUnitSerializer_RoundTrip_ReadsBackNamesAndOutcomes`.

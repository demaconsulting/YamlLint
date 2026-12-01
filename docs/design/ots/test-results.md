## TestResults

This document describes the integration and usage design for the `TestResults` OTS software item
(the `DemaConsulting.TestResults` NuGet package).

### Purpose

TestResults provides the model and the serializers for test results. The self-validation of the tool
(`--validate`) records the outcome of each of its self-tests in this model and writes it as a TRX file or a JUnit XML
file when `--results` is given. The requirements traceability tool and CI systems read those files as the
qualification evidence of the tool. Like the other DEMA Consulting packages that this repository uses, the package is
produced by another repository and is treated as an OTS item.

### Features Used

- **`TestResults`**, **`TestResult`**, and **`TestOutcome`** — the model that the self-validation fills: one result
  for each self-test, with a name, a class name, a code base, an outcome, a duration, and the message of a failure.
- **`TrxSerializer.Serialize`** — writes the model as TRX XML for results files that end in `.trx`.
- **`JUnitSerializer.Serialize`** — writes the model as JUnit XML for results files that end in `.xml`.

The package also reads both formats back (`Deserialize` and `Serializer.Identify`); the tool does not use that
feature, and the tests of this item use it only to check the round trip of the output.

### Integration Pattern

`Validation` is the only unit that uses the package. It creates the model when the self-validation starts, adds a
result as each self-test finishes, and, after the summary, serializes the model with the serializer that the extension
of the results file selects. The serializers perform no file access: `Validation` writes the returned text itself and
reports any failure through the `Context`. The package is a runtime dependency of the tool project only; the library
does not use it. The version of the package is pinned in the tool project and in `test/OtsSoftwareTests`, which must
match; upgrading it requires re-running the tests of this item.

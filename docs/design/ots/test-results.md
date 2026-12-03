## TestResults

This document describes the integration and usage design for the `TestResults` OTS software item
(the `DemaConsulting.TestResults` NuGet package).

### Purpose

TestResults provides the in-memory test-result model and the TRX and JUnit serializers that the
`textlint` tool uses to write its self-validation results (`--validate --results <file>`). It is
produced by another repository with its own requirements and release lifecycle, and is treated as
an OTS item. It is a runtime dependency of the tool only; the library does not use it.

### Features Used

- **`TestResults`, `TestResult`, `TestOutcome`** — collect the name and outcome of each
  self-validation test.
- **`TrxSerializer.Serialize`** — writes the results as a TRX file for a `.trx` results path.
- **`JUnitSerializer.Serialize`** — writes the results as JUnit XML for a `.xml` results path.

### Integration Pattern

`Validation` is the only unit that uses the package. It builds a `TestResults` collection while the
self-tests run, serializes it in the format selected by the extension of the results path, and
writes the text to that path. No TestResults type appears in a public signature of the tool. The
package version is pinned in the project file; upgrading it requires re-running the validation
tests and a review of this design.

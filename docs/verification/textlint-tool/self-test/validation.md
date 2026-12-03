### Validation

#### Verification Approach

`Validation` is verified with unit tests defined in `ValidationTests.cs`. Tests supply a real
`Context` object (not mocked) with controlled arguments and assert on exit codes, output
content, and result files. `Program` and `PathHelpers` also execute their real implementations;
no test doubles are introduced. Temporary directories are used for result file paths to keep
tests isolated.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests pass with zero failures.
- `Validation.Run` throws `ArgumentNullException` for a null context argument.
- The validation summary output contains "Total Tests:", "Passed:", and "Failed:".
- The header, the separator, and every row of the validation information table have the same width.
- `context.ExitCode` is 0 when all sub-tests pass.
- Every self-validation scenario is reported by name, and the spell-checking scenarios run in private temporary
  directories without changing the current directory.
- Each spell-checking scenario passes only when exactly the expected findings (none for a clean run), with file,
  line, and column, and the exact summary line are reported, so a run of the shipped tool that misses or adds a
  finding fails its self-validation.
- TRX and JUnit XML result files are created with the correct XML root elements.
- An unsupported result file extension produces no file and an error message on the context.
- A results file in a missing folder is written after the folder is created; a folder that cannot be created is
  reported as `Error: Failed to write results file:` with exit code 1.

#### Test Scenarios

**Validation_Run_NullContext_ThrowsArgumentNullException**: `Validation.Run` is called with a
null context argument; an `ArgumentNullException` is thrown, confirming the null guard at the
unit boundary. This scenario is tested by
`Validation_Run_NullContext_ThrowsArgumentNullException`.

**Validation_Run_WithSilentContext_PrintsSummary**: `Validation.Run` is called with a silent
context (output captured separately); the summary contains "Total Tests:", "Passed:", and
"Failed:", confirming the summary is always produced. This scenario is tested by
`Validation_Run_WithSilentContext_PrintsSummary`.

**Validation_Run_InformationTable_AllRowsHaveSameWidth**: `Validation.Run` is called with a silent context and a
log file; the information table in the log has seven lines (header, separator, and five values, including the
time stamp), and every line has the same width. This scenario is tested by
`Validation_Run_InformationTable_AllRowsHaveSameWidth`.

**Validation_Run_WithSilentContext_ExitCodeIsZero**: `Validation.Run` is called with a silent
context; `context.ExitCode` is 0 after the run, confirming all sub-tests pass in the standard
environment. This scenario is tested by `Validation_Run_WithSilentContext_ExitCodeIsZero`.

**Validation_Run_WithTrxResultsFile_WritesTrxFile**: `Validation.Run` is called with a context
whose `ResultsFile` points to a temporary `.trx` path; a file is created at the specified path
and it contains a `<TestRun` XML element. This scenario is tested by
`Validation_Run_WithTrxResultsFile_WritesTrxFile`.

**Validation_Run_WithResultsFileInMissingFolder_WritesFile**: `Validation.Run` is called with a context whose
`ResultsFile` is a `.trx` path below a folder that does not exist; the folder is created, the file contains a
`<TestRun` XML element, and `context.ExitCode` is 0. This scenario is tested by
`Validation_Run_WithResultsFileInMissingFolder_WritesFile`.

**Validation_Run_WithResultsFolderBlockedByFile_ReportsError**: `Validation.Run` is called with a silent context,
a log file, and a `.trx` results path whose folder name is taken by an existing file; `context.ExitCode` is 1
and the log contains `Error: Failed to write results file:`. This scenario is tested by
`Validation_Run_WithResultsFolderBlockedByFile_ReportsError`.

**Validation_Run_WithMalformedResultsPath_ReportsError**: `Validation.Run` is called with a silent context, a log
file, and a `.trx` results path that contains a null character; `context.ExitCode` is 1 and the log contains
`Error: Failed to write results file:`. This scenario is tested by
`Validation_Run_WithMalformedResultsPath_ReportsError`.

**Validation_Run_WithXmlResultsFile_WritesXmlFile**: `Validation.Run` is called with a context
whose `ResultsFile` points to a temporary `.xml` path; a file is created at the specified path
and it contains a `<testsuites` XML element. This scenario is tested by
`Validation_Run_WithXmlResultsFile_WritesXmlFile`.

**Validation_Run_WithUnsupportedResultsFormat_DoesNotWriteFile**: `Validation.Run` is called
with a context whose `ResultsFile` has a `.json` extension (unsupported); no file is created,
no exception is thrown, and an error message indicating the unsupported format is written to
the context. This scenario is tested by
`Validation_Run_WithUnsupportedResultsFormat_DoesNotWriteFile`.

**Validation_Run_WithSilentContext_ReportsEveryScenarioPassed**: `Validation.Run` is called with a silent context
whose log is read afterwards; the version check, the help check, and each of the thirteen spell-checking scenarios,
including `TextLintTool_CheckOverrides`, which applies an ordered `files` list with a negation, an override that
accepts a word for `docs`, and an override that disables `legacy` and expects only `a.md` to be reported with exit
code 1, `TextLintTool_CheckTechnicalTerms`, which expects software terms from the bundled technical dictionary to be
accepted under both languages beside exactly one misspelling, and `TextLintTool_CheckCspellTokenization`, which
expects exactly the camel-case findings that cspell records for the same constructs, are reported as passed by name, and
the totals equal the number of scenarios with no failure. This scenario
is tested by `Validation_Run_WithSilentContext_ReportsEveryScenarioPassed`.

**Validation_Run_WithTrxResultsFile_NamesEveryScenario**: `Validation.Run` is called with a TRX results path; the
file carries the name of every scenario, including `TextLintTool_CheckOverrides` and
`TextLintTool_CheckCspellTokenization`, so that requirements and platform
requirements can link to each. This scenario is tested by `Validation_Run_WithTrxResultsFile_NamesEveryScenario`.

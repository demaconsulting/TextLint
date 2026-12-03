## Utilities

![Utilities Structure](UtilitiesView.svg)

### Overview

The `Utilities` subsystem provides shared utility functions for the TextLint Tool. It
supplies reusable, independently testable helpers consumed by other subsystems. Its primary
responsibility is safe file-path manipulation, protecting callers from path-traversal
vulnerabilities when constructing paths from caller-supplied inputs. The `Utilities` subsystem
contains one unit: `PathHelpers`.

### Interfaces

**PathHelpers.SafePathCombine**: Combines a base path and a relative path, rejecting any result
that escapes the base directory.

- *Type*: In-process .NET static method.
- *Role*: Provider.
- *Contract*: Accepts `string basePath` and `string relativePath`. Returns the combined path
  produced by `Path.Combine(basePath, relativePath)` after verifying that the resolved result
  remains within `basePath`. Preserves the caller's relative/absolute style in the return value.
- *Constraints*: Throws `ArgumentNullException` for null inputs; throws `ArgumentException`
  when the combined path escapes the base directory; may propagate `NotSupportedException` or
  `PathTooLongException` from underlying BCL path operations.

**PathHelpers.CreateParentDirectory**: Creates the folder that will hold an output file.

- *Type*: In-process .NET static method.
- *Role*: Provider.
- *Contract*: Accepts `string filePath`. Creates every missing folder of the file's path; an
  existing folder is left unchanged. Does not create the file.
- *Constraints*: Throws `ArgumentNullException` for a null path and `ArgumentException` for an
  empty, blank, or invalid path; propagates `ArgumentException` or `NotSupportedException` for a malformed path,
  and `IOException` or `UnauthorizedAccessException` when a folder cannot be created. Callers report all of these
  as errors (`Error:` and exit code 1).

### Design

The `Utilities` subsystem contains only the `PathHelpers` unit. It has no dependencies on other
tool units or subsystems; it uses only .NET BCL types (`Path`, `Directory`, `ArgumentNullException`).

`PathHelpers.SafePathCombine` is a pure utility method: it performs no file-system I/O, holds
no state, and throws immediately on invalid input. All calls to `SafePathCombine` in the
codebase originate from the `SelfTest` subsystem (`Validation`), which uses it to construct
log and result file paths inside temporary directories created during self-validation test
execution.

`PathHelpers.CreateParentDirectory` is the one place that prepares an output file path: every
output file the tool writes (the `--log` file opened by `Context` and the `--results` file
written by `Validation`) passes through it first, so a missing folder is created the same way
everywhere.

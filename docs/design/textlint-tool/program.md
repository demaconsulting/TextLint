## Program

![TextLintTool Structure](TextLintToolView.svg)

### Purpose

`Program` is the entry point and execution orchestrator for the TextLint Tool. Its single
responsibility is to hand the `help` command to `HelpCommand`, otherwise create a `Context`
from the command-line arguments, dispatch to the appropriate handler based on the parsed flags,
and return the exit code.

### Data Model

**Version**: `string` (static property) — The tool version read from
`AssemblyInformationalVersionAttribute` on every access, falling back to `AssemblyVersion`, then
`"0.0.0"`. No caching is applied; callers that need the value more than once should store it
locally.

### Key Methods

**Main**: Entry point for the tool process.

- *Parameters*: `string[] args` — command-line arguments from the host environment.
- *Returns*: `int` — exit code; 0 for success, 1 for expected errors; for the `help` command,
  the exit code of `HelpCommand` (see *Help Command* in the system design).
- *Preconditions*: None.
- *Postconditions*: Exit code reflects whether any errors were reported during execution.

Registers a handler for Ctrl+C that cancels a token (and cancels the console's default termination, so the check
can stop cleanly), and then calls `HelpCommand.Default.TryRun(args, out exitCode)`. The `help` command is not an
option, so `Context.Create` would reject it; when the help command answers, `Main` returns its exit code.
Otherwise it creates a `Context` using `Context.Create(args)`, calls `RunCancelable(context, token)`,
and returns `context.ExitCode`; the handler is removed again in a `finally`. Catches any exception for which
`IsExpectedError` returns true — writes
`"Error: {message}"` to stderr and returns 1. Catches any other `Exception` — writes
`"Unexpected error: {message}"` to stderr and re-throws so the runtime can record it.

**IsExpectedError**: Classifies an exception that reached `Main`.

- *Parameters*: `Exception ex` — the exception; not null.
- *Returns*: `bool` — true for `ArgumentException`, `InvalidOperationException`, `IOException`
  (and its subclasses, such as `FileNotFoundException`), `UnauthorizedAccessException`,
  `FormatException`, and `InvalidDataException`; false otherwise.
- *Preconditions*: None.
- *Postconditions*: None; the method has no side effects.

The listed failures are caused by what the user supplied (arguments, files, or data), so they are reported as a
plain error rather than as a defect. The tool parses no JSON or XML and has no network code. The library's own
input exceptions (`InvalidGlobPatternException` and `InvalidPatternException`) derive from `ArgumentException`,
and the library reports YAML errors of a settings file as diagnostics instead of throwing them, so the list
already covers every parser failure that can reach `Main`; a parser exception that does not derive from these
types is added to this single list.

**Run**: Runs the program logic without a way to cancel it; it is `RunCancelable` with a token that is never
canceled, and is the form used by self-validation.

- *Parameters*: `Context context` — the parsed context.
- *Returns*: `void`.
- *Preconditions*: `context` is not null.
- *Postconditions*: Exactly one handler has been called.

**RunCancelable**: Dispatches execution based on parsed flags.

- *Parameters*: `Context context` — the parsed context; `CancellationToken cancellationToken` — stops a running
  check.
- *Returns*: `void`.
- *Preconditions*: `context` is not null.
- *Postconditions*: Exactly one handler has been called.

Inspects flags in priority order: (1) if `context.Version` is true, calls
`context.WriteLine(Version)` and returns; (2) calls `PrintBanner`; (3) if `context.Help` is
true, calls `PrintHelp` and returns; (4) if `context.Validate` is true, calls
`Validation.Run(context)`; (5) otherwise calls `RunToolLogic(context, cancellationToken)`.

**PrintBanner**: Writes the tool name, version, and copyright line to `context`.

- *Parameters*: `Context context` — output target.
- *Returns*: `void`.

**PrintHelp**: Writes the usage synopsis (including `textlint help [topic]`), the options table, the meaning of
the pattern arguments, and the exit codes (including code 2 of the help command) to `context`, and ends with
`HelpCommand.Default.Footer`, the pointer to the help command.

- *Parameters*: `Context context` — output target.
- *Returns*: `void`.

**RunToolLogic**: Runs the check by calling `LintRunner.Run(context, cancellationToken)`. The program holds no
linting logic.

- *Parameters*: `Context context` — the parsed context; `CancellationToken cancellationToken` — stops the check.
- *Returns*: `void`.

### Error Handling

`Main` handles errors at two levels. Expected errors (those for which `IsExpectedError` returns true: argument,
operation, file-system, and bad-data exceptions) are written to stderr as `"Error: {message}"` and cause exit
code 1 without a stack trace. They are written to stderr even when `--silent` was given, because they escaped
before or outside the `Context` (see *Error reporting* in the system design); this is also what the
other tools of the family do. Unexpected errors (`Exception`) are written to stderr as
`"Unexpected error: {message}"` and re-thrown so the runtime can record them in event logs.
`Run`, `RunCancelable`, `PrintBanner`, `PrintHelp`, and `RunToolLogic` do not catch exceptions; all errors
propagate to `Main`. Failures a user can cause during a check are handled inside `LintRunner`, which reports
them as errors; cancellation is reported there too.

### Dependencies

- **HelpCommand** — `Program.Main` offers the arguments to `HelpCommand.Default.TryRun` before
  the options are parsed, and `PrintHelp` writes `HelpCommand.Default.Footer`.
- **Context** — `Program` reads parsed flags from `Context` and calls `Context.WriteLine` and
  `Context.WriteError` for all output.
- **Validation** — `Program.RunCancelable` calls `Validation.Run(context)` when the `--validate` flag is
  set.
- **LintRunner** — `Program.RunCancelable` calls `LintRunner.Run` for everything that is not version, help, or
  validation.

### Callers

N/A - entry point, called by the host environment.

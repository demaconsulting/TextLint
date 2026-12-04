# Contributing to TextLint

Thank you for your interest in contributing to TextLint! We welcome contributions from the community and
appreciate your help in making this project better.

## Code of Conduct

This project adheres to a [Code of Conduct][code-of-conduct]. By participating, you are expected to uphold this code.
Please report unacceptable behavior through GitHub.

## How to Contribute

### Reporting Bugs

If you find a bug, please create an issue on GitHub with the following information:

- **Description**: Clear description of the bug
- **Steps to Reproduce**: Detailed steps to reproduce the issue
- **Expected Behavior**: What you expected to happen
- **Actual Behavior**: What actually happened
- **Environment**: Operating system, .NET version, TextLint version
- **Logs**: Any relevant error messages or logs

### Suggesting Features

We welcome feature suggestions! Please create an issue on GitHub with:

- **Feature Description**: Clear description of the proposed feature
- **Use Case**: Why this feature would be useful
- **Proposed Solution**: Your ideas on how to implement it (optional)
- **Alternatives**: Any alternative solutions you've considered (optional)

### Submitting Pull Requests

We follow a standard GitHub workflow for contributions:

1. **Fork** the repository
2. **Clone** your fork locally
3. **Create a branch** for your changes (`git checkout -b feature/my-feature`)
4. **Make your changes** following our coding standards
5. **Test your changes** thoroughly
6. **Commit your changes** with clear commit messages
7. **Push** to your fork
8. **Create a Pull Request** to the main repository

## Development Setup

### Prerequisites

- [.NET SDK][dotnet-download] 10.0 and 11.0 (the library and its tests target .NET 10 and 11; the tool, the
  DictionaryBuilder, and their tests target .NET 10)
- Git
- A code editor (Visual Studio, VS Code, or Rider recommended)

#### Optional Maintainer Tools

The build, the tests, the linters, and CI need only the .NET SDK and the restored dotnet tools. A few data
generators are run by hand, only when their output must be refreshed, and need extra tools that a normal build
never uses:

- `dictionaries/refresh.py` and `dictionaries/word_forms.py` regenerate the word lists under `dictionaries/`
  (Python, git, and npm; see `dictionaries/README.md`).
- `tools/javascript-oracles/*.mjs` regenerate `JavaScriptCaseData.cs` and the JavaScript test data of the
  pattern translator (Node.js; see the header of each script).

The cspell parity recordings under `test/DemaConsulting.TextLint.Tests/SpellChecking/Parity/expected/` were made
with cspell 10.1.1 and are frozen as the oracle; the repository no longer carries cspell or its recorder.

### Getting Started

1. Clone the repository:

   ```bash
   git clone https://github.com/demaconsulting/TextLint.git
   cd TextLint
   ```

2. Restore dependencies:

   ```bash
   dotnet tool restore
   dotnet restore
   ```

3. Build the project:

   ```bash
   dotnet build --configuration Release
   ```

4. Run unit tests:

   ```bash
   dotnet test --configuration Release
   ```

## Coding Standards

### General Guidelines

- Follow the [C# Coding Conventions][csharp-conventions]
- Use clear, descriptive names for variables, methods, and classes
- Write XML documentation comments for all public, internal, and private members
- Keep methods focused and single-purpose
- Write tests for new functionality

### Code Style

This project enforces code style through `.editorconfig`. Key requirements:

- **Indentation**: 4 spaces for C#, 2 spaces for YAML/JSON/XML
- **Line Endings**: LF (Unix-style)
- **Encoding**: UTF-8
- **Namespaces**: Use file-scoped namespace declarations
- **Braces**: Required for all control statements
- **Naming Conventions**:
  - Interfaces: `IInterfaceName`
  - Classes/Structs/Enums: `PascalCase`
  - Methods/Properties: `PascalCase`
  - Parameters/Local Variables: `camelCase`

### XML Documentation

All members require XML documentation with proper indentation:

```csharp
/// <summary>
///     Brief description of what this does.
/// </summary>
/// <param name="parameter">Description of the parameter.</param>
/// <returns>Description of the return value.</returns>
public int ExampleMethod(string parameter)
{
    // Implementation
}
```

Note the spaces after `///` for proper indentation in summary blocks.

## Testing Guidelines

### Test Framework

We use MSTest v4 for unit and integration tests.

### Test Naming Convention

Use the pattern: `ClassName_MethodUnderTest_Scenario_ExpectedBehavior`

Examples:

- `Program_Main_NoArguments_ReturnsSuccess`
- `Context_Create_WithInvalidFlag_ThrowsArgumentException`
- `Validation_Run_AllTests_ReturnsSuccess`

### Writing Tests

- Write tests that are clear and focused
- Use modern MSTest v4 assertions:
  - `Assert.HasCount(expectedCount, collection)`
  - `Assert.IsEmpty(collection)`
  - `Assert.DoesNotContain(item, collection)`
- Always clean up resources (use `try/finally` for console redirection)
- Link tests to requirements in `requirements.yaml` when applicable

### Running Tests

#### Unit Tests

```bash
# Run all unit tests
dotnet test --configuration Release

# Run specific unit test
dotnet test --filter "FullyQualifiedName~YourTestName"

# Run with coverage
dotnet test --collect "XPlat Code Coverage"
```

#### Self-Validation Tests

```bash
# Run self-validation tests
dotnet run --project src/DemaConsulting.TextLint.Tool \
  --configuration Release --framework net10.0 --no-build -- --validate
```

## Documentation

### Markdown Guidelines

All markdown files must follow these rules (enforced by LintMark):

- Maximum line length: 120 characters
- Use ATX-style headers (`# Header`)
- Lists must be surrounded by blank lines
- Use reference-style links: `[text][ref]` with `[ref]: url` at document end
- **Exceptions**:
  - `README.md` uses absolute URLs (it's included in the NuGet package)
  - AI agent markdown files (`.github/agents/*.agent.md`) use inline links
    `[text](url)` so URLs are visible in agent context

### Spell Checking

All files are spell-checked using TextLint. **Never** add a word to the `.textlint.yaml` word list in order to silence a
spell-checking failure. Doing so defeats the purpose of spell-checking and reduces the quality of the repository.

- If TextLint flags a word that is **misspelled**, fix the spelling in the source file.
- If TextLint flags a word that is a **genuine technical term** (tool name, project identifier, etc.) and is spelled
  correctly, raise a **proposal** (e.g. comment in a pull request) explaining why the word should be added. The
  proposal must be reviewed and approved before the word is added to the list.

#### Checking This Repository with TextLint

TextLint spell-checks its own repository with `.textlint.yaml`, using the tool built from this repository and never an
earlier release of it. `lint.ps1` builds `src/DemaConsulting.TextLint.Tool` (Release, `net10.0`) and runs it:

```pwsh
pwsh ./lint.ps1 -Check textlint
```

To run the built tool directly after a Release build:

```pwsh
dotnet run --project src/DemaConsulting.TextLint.Tool --configuration Release --framework net10.0 --no-build -- --root .
```

In CI the quality-checks job runs `lint.ps1 -All -Skip textlint`, because the tool has not been built and tested yet at
that point. The build-docs job, which runs after the unit tests and the self-validation of every integration-test job
have passed, installs the tool package built by the same run and spell-checks the repository with it.

The run prints every finding as `file(line,column): error: ...`, ends with a summary such as
`Checked 351 file(s): 0 issue(s) in 0 file(s)`, and exits with 0 only when there are no findings. Fix a misspelling or a
British spelling (the repository is written in American English), and propose a genuine term for `words` instead of
adding it. Text that is deliberate test data (a misspelling, or a directive written inside a test string) is hidden with
a narrow `textlint:disable-line`, `textlint:disable` and `textlint:enable`, or `textlint:ignore` comment next to it.

### Help Cards

The built-in help (`textlint help`) is served from Markdown help cards in
`src/DemaConsulting.TextLint.Tool/Help/`, which the DemaConsulting.HelpCards package embeds in the tool assembly.
`Cli/HelpCommand.cs` is the only code that uses the package.

- **One file per topic.** The path below `Help/`, without `.md`, is the card id. `_source.md` names the source
  (`name:`) and sets `schema: 2`.
- **Front matter.** Every card has a `title`, a `summary` (at most 80 characters for a topic, 100 otherwise), and
  exactly one purpose tag: `tutorial`, `reference`, or `troubleshooting`. Add `aliases` for topic names that users
  commonly guess, such as `examples`, so `help <name>` finds the card.
- **New topics.** Add the id of every new top-level card to `HelpCommand.RootCardIds`, the one list of topics; a
  missing or extra topic fails the tests.
- **Examples.** Give every task a runnable `command` example, one command per example: no pipes, redirection, or
  `&&`. Wrap `content` in single quotes and use double quotes inside the command, which bash, PowerShell, and cmd
  read alike. State the result when it matters with `exit:` (default 0) and `expect:`, a short fragment that must
  appear somewhere in the console output; `expect` cannot check a file that the command writes. Keep each
  `description` to about 50 characters.
- **Input files.** Show complete files only for formats that users author, such as `.textlint.yaml`, and describe
  formats that the tool produces (the findings, the validation report, TRX, JUnit) in prose. The `configuration`
  card shows the sample `.textlint.yaml` in its body, because HelpCards cannot save a `source` example under a name
  that starts with a dot; keep `test/DemaConsulting.TextLint.Tool.Tests/TestData/HelpExamples/.textlint.yaml`
  identical to it. The documents that the examples check are kept beside it. The example-runner test copies every
  file of that folder into `invocation.WorkingDirectory` before running the tool.
- **Deliberate misspellings.** The example documents contain misspellings and a made-up project word on purpose, so
  `.textlint.yaml` skips `TestData/HelpExamples` with an `enabled: false` override. A card that quotes such a
  word carries a full-line `# textlint:ignore <words>` comment in its front matter.
- **Write for the terminal.** Most readers see a card as plain text in a terminal, so follow *Write for the
  Terminal* in the HelpCards guide ([writing-cards.md][helpcards-terminal]): no tables (write a list of
  `- TERM: description` items, each on one logical line), backticks only where code must be told apart from prose,
  no bold lead-ins, the real command in a short fenced `shell` block (`dotnet textlint` in the getting-started
  walkthrough, which installs a local tool), card and example links only as parenthetical references such as
  "(more in `[[configuration]]`)" and never inside backticks, upper-case placeholders such as `FILE` or `N`, and what
  the topic does first, then the common usage, then the details.
- **Width.** Printed as text with `--width 80`, a card may have no line wider than 80 characters outside its fenced
  blocks, and no printed line may be wider than 120 characters. Text output rewraps paragraphs and list items after
  the links are expanded, so do not wrap text by hand around links; only fenced blocks and code spans, which are never
  split, can make a printed line too wide.
- **Text.** Cards are linted and spell-checked like any Markdown file. The title is the only level-1 heading, so no
  body line starts with `# `; use `##` sections, except the generated `## Examples`, `## Cards`, and `## See also`.
  Every fenced block names its language. Do not write a real `disable` directive in a card, because it would hide
  the rest of the card from the repository spell check. A card example that shows a GitHub Actions step never puts
  `${{ }}` inside `run:`; it passes the value through `env:` and reads it as `"$NAME"` with `shell: bash`.

Run `pwsh ./build.ps1 -Changed` after changing a card. The `HelpCommand` unit tests validate every card, with
warnings treated as errors, and check its printed width; an integration test runs every command example against
the built tool and compares the result with the card.

## Quality Checks

Before submitting a pull request, ensure all quality checks pass:

### 1. Build and Test

```bash
# Build the project
dotnet build --configuration Release

# Run unit tests
dotnet test --configuration Release
```

All tests must pass with zero warnings.

### 2. Linting

```pwsh
# After making changes: applies dotnet format, markdown, and YAML fixes for the changed files
pwsh ./fix.ps1 -Changed

# Before submitting a pull request: apply everything, then all linters must pass
pwsh ./fix.ps1 -All
pwsh ./lint.ps1 -All
```

### 3. Code Coverage

Maintain or improve code coverage. Use the `--collect "XPlat Code Coverage"` option when running tests.

## Commit Messages

Write clear, concise commit messages:

- Use present tense ("Add feature" not "Added feature")
- Use imperative mood ("Move cursor to..." not "Moves cursor to...")
- Limit first line to 72 characters
- Reference issues and pull requests when applicable

Examples:

- `Add support for custom report headers`
- `Fix crash when results file path is invalid`
- `Update documentation for --report-depth option`
- `Refactor argument parsing for better testability`

## Pull Request Process

1. **Update Documentation**: Update relevant documentation for your changes
2. **Add Tests**: Include tests that cover your changes
3. **Run Quality Checks**: Ensure all linters, tests, and builds pass
4. **Submit PR**: Create a pull request with a clear description
5. **Code Review**: Address feedback from maintainers
6. **Merge**: Once approved, a maintainer will merge your PR

### Pull Request Template

When creating a pull request, include:

- **Description**: What changes does this PR introduce?
- **Motivation**: Why are these changes needed?
- **Related Issues**: Link to any related issues
- **Testing**: How have you tested these changes?
- **Checklist**:
  - [ ] Tests added/updated
  - [ ] Documentation updated
  - [ ] All tests pass
  - [ ] Code follows style guidelines
  - [ ] No new warnings introduced

## Requirements Management

TextLint uses [DemaConsulting.ReqStream][reqstream] for requirements traceability:

- All requirements are defined in `requirements.yaml`
- Each requirement should be linked to test cases
- Run `dotnet reqstream` to generate requirements documentation
- Use the `--enforce` flag to ensure all requirements have test coverage

## Release Process

Releases are managed by project maintainers. The process includes:

1. Version bump in project files
2. Tag the release in Git
3. Build and test across all supported platforms
4. Publish NuGet package
5. Create GitHub release with artifacts and release notes

## Getting Help

- **Questions**: Use [GitHub Discussions][discussions]
- **Bugs**: Report via [GitHub Issues][issues]
- **Security**: See [SECURITY.md][security] for vulnerability reporting

## License

By contributing to TextLint, you agree that your contributions will be licensed under the MIT License.

Thank you for contributing to TextLint!

[code-of-conduct]: https://github.com/demaconsulting/TextLint/blob/main/CODE_OF_CONDUCT.md
[dotnet-download]: https://dotnet.microsoft.com/download
[csharp-conventions]: https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions
[reqstream]: https://github.com/demaconsulting/ReqStream
[discussions]: https://github.com/demaconsulting/TextLint/discussions
[issues]: https://github.com/demaconsulting/TextLint/issues
[security]: https://github.com/demaconsulting/TextLint/blob/main/SECURITY.md
[helpcards-terminal]: https://github.com/demaconsulting/HelpCards/blob/main/docs/user_guide/writing-cards.md#write-for-the-terminal

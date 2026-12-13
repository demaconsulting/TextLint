# OTS Software Verification

This section provides verification evidence for all Off-The-Shelf (OTS) software items used by
TextLint: the runtime dependencies of the `DemaConsulting.TextLint` library, the runtime dependencies of the
`textlint` tool, and the build, test, and documentation tools used by the repository.

## Scope

Each OTS item is verified according to its category:

- **Runtime OTS items** ship with the library or the tool and are verified by transitive evidence from the test
  suite of the system that uses them (YamlDotNet and Microsoft.Extensions.FileSystemGlobbing by the library's
  tests, HelpCards and TestResults by the tool's tests), which exercise them for real, without test doubles
- **OTS tools** never ship and are verified by the evidence they produce in CI: their own self-validation results
  (where the tool supports `--validate`), FileAssert assertions on the files they produce, or, for a test framework
  such as xUnit, the test run itself

Internal OTS design is out of scope; only integration and usage evidence is documented.

## Runtime OTS Items

- FileSystemGlobbing (*filesystemglobbing.md*) — glob pattern matching library
- HelpCards (*help-cards.md*) — built-in help library
- TestResults (*test-results.md*) — TRX and JUnit results writer
- YamlDotNet (*yamldotnet.md*) — YAML parsing library

## OTS Tools

The verification evidence of the OTS tools is in `ots/tools/`:

- BuildMark (*buildmark.md*) — build-notes documentation tool
- CanvasNet (*canvasnet.md*) — diagram and image rendering tool
- FileAssert (*fileassert.md*) — document assertion tool
- LintMark (*lintmark.md*) — Markdown lint and auto-fix tool
- Pandoc (*pandoc.md*) — Markdown-to-HTML conversion tool
- ReqStream (*reqstream.md*) — requirements traceability tool
- ReviewMark (*reviewmark.md*) — file review enforcement tool
- SarifMark (*sarifmark.md*) — SARIF report conversion tool
- SbomMark (*sbommark.md*) — package SBOM generation and checking tool
- SonarMark (*sonarmark.md*) — SonarCloud quality report tool
- SonarScanner (*sonarscanner.md*) — SonarCloud static analysis scanner
- SysML2Tools (*sysml2tools.md*) — architecture model validation and diagram rendering tool
- VersionMark (*versionmark.md*) — tool-version documentation tool
- WeasyPrint (*weasyprint.md*) — HTML-to-PDF conversion tool
- xUnit (*xunit.md*) — unit-testing framework
- YamlLint (*yamllint.md*) — YAML lint and auto-fix tool

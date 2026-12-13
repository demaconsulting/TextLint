# OTS Software Integration Design

This document provides the integration and usage design for all Off-The-Shelf (OTS) software
items used by TextLint: the runtime dependencies of the `DemaConsulting.TextLint` library, which
flow to consumers of its package, the runtime dependencies of the `textlint` tool, and the build, test,
and documentation tools used by the repository.

## Scope

OTS items are third-party tools and libraries consumed by the project. This document covers the
integration pattern and usage design for each item. The internal design of OTS items is out of
scope; only how this project integrates and uses each item is documented.

## Runtime OTS Items

Runtime OTS items ship with the library or the tool. They are parts of the system that uses them in
`docs/sysml2/model/ots.sysml`, and each unit that uses one declares a dependency on it:

- FileSystemGlobbing (*filesystemglobbing.md*) — glob pattern matching library, a package reference of the library
- HelpCards (*help-cards.md*) — built-in help library, a package reference of the tool
- TestResults (*test-results.md*) — TRX and JUnit results writer, a package reference of the tool
- YamlDotNet (*yamldotnet.md*) — YAML parsing library, a package reference of the library

## OTS Tools

OTS tools build, test, and document the repository but never ship. They are parts of the `Toolchain` in
`docs/sysml2/model/tools.sysml`, and their design documents are in `ots/tools/`:

![OTS Tools](ToolchainView.svg)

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

## References

N/A

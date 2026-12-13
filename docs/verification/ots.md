# OTS Software Verification

This section provides verification evidence for all Off-The-Shelf (OTS) software items
used by YamlLint (the library and the tool).

## Scope

Each OTS item is verified according to its category:

- **Runtime OTS items** ship with the library or the tool and are verified by its integration tests
- **OTS tools** never ship and are verified by the evidence they produce in CI: their own
  self-validation results (where the tool supports `--validate`), FileAssert assertions on the
  documents they produce, or, for a test framework such as xUnit, the test run itself

Internal OTS design is out of scope; only integration and usage evidence is documented.

## Runtime OTS Items

- HelpCards (*help-cards.md*) — built-in help library
- TestResults (*test-results.md*) — test result model and TRX and JUnit serializers, verified by `test/OtsSoftwareTests`
- YamlDotNet (*yamldotnet.md*) — YAML parser and node model, verified by `test/OtsSoftwareTests`

## OTS Tools

The verification evidence of the OTS tools is in `ots/tools/`:

- ApiMark (*apimark.md*) — API reference generation tool
- BuildMark (*buildmark.md*) — build-notes documentation tool
- CanvasNet (*canvasnet.md*) — diagram rendering tool run as a Pandoc filter
- FileAssert (*fileassert.md*) — document assertion tool
- LintMark (*lintmark.md*) — Markdown lint and auto-fix tool
- Pandoc (*pandoc.md*) — Markdown-to-HTML conversion tool
- ReqStream (*reqstream.md*) — requirements traceability tool
- ReviewMark (*reviewmark.md*) — file review enforcement tool
- SarifMark (*sarifmark.md*) — SARIF report conversion tool
- SbomMark (*sbommark.md*) — package SBOM generation and checking tool
- SonarMark (*sonarmark.md*) — SonarCloud quality report tool
- SonarScanner (*sonarscanner.md*) — SonarCloud analysis submission tool
- SysML2Tools (*sysml2tools.md*) — architecture model validation and diagram rendering tool
- TextLint (*textlint.md*) — spell-checking tool
- VersionMark (*versionmark.md*) — tool-version documentation tool
- WeasyPrint (*weasyprint.md*) — HTML-to-PDF conversion tool
- xUnit (*xunit.md*) — unit-testing framework

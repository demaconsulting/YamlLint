## CanvasNet

This document describes the integration and usage design for the `CanvasNet` OTS software item.

### Purpose

CanvasNet (`DemaConsulting.CanvasNet.Tool`) draws the diagrams and pictures of the Markdown documents (for example
the Mermaid diagrams of the design documents) into the HTML that WeasyPrint renders to PDF.

### Features Used

- Pandoc filter (`canvasnet pandoc-filter`), started by the `docs/filters/canvasnet.lua` shim
- Mermaid and SVG rendering
- Built-in self-validation suite (`--validate`)

### Integration Pattern

CanvasNet is consumed as a dotnet tool restored from the tool manifest. Every document definition
(`docs/*/definition.yaml`) lists `docs/filters/canvasnet.lua`, which starts `dotnet canvasnet pandoc-filter` once
per document while Pandoc compiles it. The CI build-docs job runs
`dotnet canvasnet --validate --results artifacts/canvasnet-self-validation.trx` before the first document is
compiled to produce its qualification evidence.

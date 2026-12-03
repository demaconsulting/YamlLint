## CanvasNet Verification

This document provides the verification evidence for the `CanvasNet` OTS software item. Requirements for this OTS
item are defined in the CanvasNet OTS Software Requirements document.

### Required Functionality

CanvasNet draws the diagram blocks and pictures of every document through its Pandoc filter while Pandoc compiles
the document.

### Verification Approach

CanvasNet is verified by its self-validation. The CI build-docs job runs
`dotnet canvasnet --validate --results artifacts/canvasnet-self-validation.trx` before the first document is
compiled, which exercises the built-in test suite and records the results for ReqStream. FileAssert then checks
each compiled document.

### Test Scenarios

#### CanvasNetTool_PandocFilter

**Scenario**: CanvasNet runs as a Pandoc filter over a document with a diagram block. **Expected**: the block is
replaced by the drawn diagram.

**Requirement coverage**: `YamlLint-OTS-CanvasNet-PandocFilter`.

#### CanvasNetTool_RenderMermaid

**Scenario**: CanvasNet renders a Mermaid diagram. **Expected**: a non-empty image is written.

**Requirement coverage**: `YamlLint-OTS-CanvasNet-PandocFilter`.

#### CanvasNetTool_RenderSvg

**Scenario**: CanvasNet renders an SVG drawing. **Expected**: a non-empty image is written.

**Requirement coverage**: `YamlLint-OTS-CanvasNet-PandocFilter`.

### Acceptance Criteria

N/A - This OTS item is considered verified when its self-validation tests pass in the CI pipeline.

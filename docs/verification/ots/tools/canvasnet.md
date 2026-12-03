## CanvasNet Verification

This document provides the verification evidence for the `CanvasNet` OTS software item.

### Required Functionality

DemaConsulting.CanvasNet.Tool renders the diagram blocks of every document through its Pandoc filter, and
renders and compares the README hero image for `docs/images/render-hero.ps1`.

### Verification Approach

The build-docs job runs `dotnet canvasnet --validate --results artifacts/canvasnet-self-validation.trx` before
the first document is compiled, exercising the tool's built-in self-validation suite and recording the results
for ReqStream. Every Pandoc step of the job then runs the CanvasNet filter, and FileAssert checks each
generated document.

### Test Scenarios

#### CanvasNetTool_PandocFilter

**Scenario**: Self-validation runs the tool as a Pandoc filter on a document with diagram blocks.

**Expected**: The diagram blocks are rendered.

**Requirement coverage**: `TextLint-OTS-CanvasNet-PandocFilter`.

#### CanvasNetTool_RenderMermaid

**Scenario**: Self-validation renders a Mermaid diagram.

**Expected**: The diagram is rendered.

**Requirement coverage**: `TextLint-OTS-CanvasNet-PandocFilter`.

#### CanvasNetTool_RenderSvg

**Scenario**: Self-validation renders a drawing to SVG.

**Expected**: A valid SVG is written.

**Requirement coverage**: `TextLint-OTS-CanvasNet-PandocFilter`.

#### CanvasNetTool_RenderPng

**Scenario**: Self-validation renders an SVG drawing to PNG.

**Expected**: A valid PNG is written.

**Requirement coverage**: `TextLint-OTS-CanvasNet-Render`.

#### CanvasNetTool_Compare

**Scenario**: Self-validation compares two images against thresholds.

**Expected**: The comparison reports the expected result.

**Requirement coverage**: `TextLint-OTS-CanvasNet-Render`.

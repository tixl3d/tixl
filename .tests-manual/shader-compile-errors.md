---
id: shader-compile-errors
title: Shader Compile Error Messages
scope: shaders
tags: [shaders, migration]
added: 2026-11-02
added-in-version: 4.4
prerequisites:
  - A project with a [CustomPixelShader] connected to an output.
related-help:
  - ../.help/docs/advanced/UpgradingToVulkan.md
---

Covers the message a user sees when a shader written for an earlier TiXL version does not compile.

## Step: Undefined identifier

**Action:**
Add `float3 d = rotate_vector(float3(1,0,0), float4(0,0,0,1));` as a line of the shader code.

**Expected:**
- The error names `rotate_vector` and a line number, and suggests `qRotateVec3`.

## Step: Error below the code field

**Action:**
Keep the `rotate_vector` line from the previous step and look at the parameter window of [CustomPixelShader].

**Expected:**
- The ShaderCode field has an error border, and below it the error with the line number counted within the field
  (the line you typed, not a line of the full shader), followed by the `qRotateVec3` hint.
- That line is highlighted in red inside the field, as in the code editor popup.
- An error in AdditionalCode shows below that field instead.
- Fixing the line removes the border and the message.

## Step: Code editor popup

**Action:**
Keep the `rotate_vector` line, add a second broken line such as `float x = undefinedThing;`, and click the icon at the
right end of the ShaderCode row.

**Expected:**
- The icon is red while the code has an error.
- A popup opens below the row with line numbers beside the code; the broken lines are tinted red.
- The footer lists both errors as `Line N`, counted within the field. Clicking one moves the cursor to that line.
- Typing in the popup updates the operator. One `Ctrl+Z` after closing undoes the whole edit.
- `Esc` closes the popup and keeps what you typed.
- The grip at the top left moves the popup, the corner resizes it.

## Step: Pinned code editor

**Action:**
Open the code editor popup and click the pin icon at its top right. Then pan the graph, orbit the camera in the
output window and select another operator.

**Expected:**
- The editor stays where it was and shows the operator's name in its header.
- Panning the graph and orbiting the camera work while it is open; clicking outside does not close it.
- Selecting another operator does not change the edited code. Typing still updates the pinned operator, and one
  `Ctrl+Z` undoes the edit.
- `Esc` leaves the code field without closing the editor.
- Clicking the code icon of the pinned operator's row brings the pinned editor to the front instead of opening a second one.
- Unpinning closes the editor, or turns it back into a popup when its operator is shown in the Parameter Window.
- Pinning the code editor of a second operator keeps the first one open; the new window opens slightly offset instead
  of covering it. Typing in either one changes only its own operator.

## Step: Compiled source

**Action:**
In the popup, turn on **Compiled source**. Then add `#define p 1` to AdditionalDefines (or another define that
breaks the template) and reopen the ShaderCode popup.

**Expected:**
- Compiled source shows the whole shader, read-only, with its own line numbers; your code is tinted.
- The error outside your code is listed as `Template line N`. Clicking it shows the compiled source at that line.
- An error in an included file is listed with that file's name and is not mapped into your code.

## Step: Vector size mismatch

**Action:**
Replace that line with `c.rgb *= ImageA.Sample(Sampler, uv);`.

**Expected:**
- The error names the `*=` operator and both vector types, and says that vector sizes must match.

## Step: Fixing the shader

**Action:**
Change the line to `c.rgb *= ImageA.Sample(Sampler, uv).rgb;`.

**Expected:**
- The error disappears and the operator renders.

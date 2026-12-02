# Lib.flow.context

## Operators

- [**ExecuteRawBufferUpdate**](ExecuteRawBufferUpdate.md) — Internal helper. Executes the connected update commands and then passes through the buffer.
- [**GetBoolVar**](GetBoolVar.md) — Reads a bool variable from the evaluation context.
- [**GetFloatVar**](GetFloatVar.md) — Reads a float variable from the evaluation context.
- [**GetForegroundColor**](GetForegroundColor.md) — Returns the current foreground color from the evaluation context.
- [**GetIntVar**](GetIntVar.md) — Reads an int variable from the evaluation context.
- [**GetMatrixVar**](GetMatrixVar.md) — Reads a matrix (as an array of four Vector4 rows) from the evaluation context.
- [**GetObjectVar**](GetObjectVar.md) — Reads a object variable from the evaluation context.
- [**GetPosition**](GetPosition.md) — Returns the current position, scale and transform matrix of the evaluation context.
- [**GetPreviewState**](GetPreviewState.md) — Reads what the output window asks its preview to draw: a flag per overlay (wireframe, points, indices, selection, hover, normals) and the table's selected and hovered elements as small geometries.
- [**GetRenderPassState**](GetRenderPassState.md) — Reads a value of the render pass the graph is evaluated in.
- [**GetStringVar**](GetStringVar.md) — Reads a string variable from the evaluation context.
- [**GetVec2Var**](GetVec2Var.md) — Reads a vec2 variable from the evaluation context.
- [**GetVec3Var**](GetVec3Var.md) — Reads a vec3 variable from the evaluation context.
- [**SetBoolVar**](SetBoolVar.md) — Sets a bool variable in the evaluation context that can be read by [GetBoolVar] in the connected subgraph.
- [**SetFloatVar**](SetFloatVar.md) — Sets a float variable in the evaluation context that can be read by [GetFloatVar] in the connected subgraph.
- [**SetIntVar**](SetIntVar.md) — Sets an int variable in the evaluation context that can be read by [GetIntVar] in the connected subgraph.
- [**SetMatrixVar**](SetMatrixVar.md) — Stores a matrix (as an array of four Vector4 rows) in the evaluation context.
- [**SetObjectVar**](SetObjectVar.md) — Sets a object variable in the evaluation context that can be read by [GetObjectVar] in the connected subgraph.
- [**SetRenderPassState**](SetRenderPassState.md) — Sets a value of the render pass for the ops evaluated inside it.
- [**SetRequestedResolutionCmd**](SetRequestedResolutionCmd.md) — Internal helper. Overrides the requested resolution of the evaluation context while executing the connected commands.
- [**SetStringVar**](SetStringVar.md) — Sets a string variable in the evaluation context that can be read by [GetStringVar] in the connected subgraph.
- [**SetVec2Var**](SetVec2Var.md) — Sets a vec2 variable in the evaluation context that can be read by [GetVec2Var] in the connected subgraph.
- [**SetVec3Var**](SetVec3Var.md) — Sets a vec3 variable in the evaluation context that can be read by [GetVec3Var] in the connected subgraph.

---

*Auto-generated from the operator library.*

---
id: mesh-chunk-drawing
title: Drawing Mesh Chunks
scope: rendering
tags: [rendering, mesh]
added: 2026-11-27
added-in-version: 4.4
prerequisites:
  - Vulkan (Linux or macOS); the chunk draws render nothing on D3D11.
  - A project open with an empty composition.
---

[DrawMeshChunks] (formerly DrawMeshChunksAtPoints) draws one chunk of a mesh at each point; [CustomDrawMeshChunks]
does the same with custom pixel shader code. Meshes from [GeometryToMeshChunks] and [LoadGltfScene] carry per-chunk
attributes that the custom code can read.

## Step: Shading modes

**Action:**
Add the [DrawMeshChunksExample] and open it. Select its [DrawMeshChunks] and switch **Shading** through Shaded,
Flat and Unlit.

**Expected:**
- Shaded: smooth PBR lighting, as before the parameter existed.
- Flat: every face is lit evenly, so the torus looks faceted.
- Unlit: the chunks show their plain color without lighting or shadows.

## Step: Chunks without points

**Action:**
Create [CubeGeometry] → [VoronoiFracture] → [GeometryToMeshChunks] and connect only its **Buffers** output to the
**Mesh** of a new [DrawMeshChunks]; leave GPoints and ChunkIndices unconnected. Then connect a [ScatterPointsInVolume]
to the **Points** of [VoronoiFracture].

**Expected:**
- Without fracture points, the whole cube is drawn as one chunk, in place.
- With fracture points, the fractured cells are drawn where they were, so the cube looks intact.
- GPoints and ChunkIndices are not flagged as missing required inputs.

## Step: Custom chunk shader matches the default draw

**Action:**
Next to the [DrawMeshChunks] in the example, add a [CustomDrawMeshChunks] with the same GPoints, Mesh and
ChunkIndices connections and the same **Shading**, and compare both outputs.

**Expected:**
- With its default ShaderCode, [CustomDrawMeshChunks] renders the same image as [DrawMeshChunks].
- No shader errors in the console.

## Step: Per-chunk data in custom code

**Action:**
Replace the ShaderCode of the [CustomDrawMeshChunks] with:
`SetupFrag(pin); frag.albedo.rgb = 0.5 + 0.5 * cos(6.2832 * (pin.chunkIndex * 0.13 + float3(0, 0.33, 0.67))); c = ComputeShadedColor(pin);`

**Expected:**
- Every chunk of the torus gets its own color.

## Step: Chunk attributes from geometry parts

**Action:**
Create [StringToCurves] with the text `TIXL` → [ExtrudeCurves] → [GeometryToMeshChunks], and draw it with a
[CustomDrawMeshChunks] (GPoints, Mesh and ChunkIndices from [GeometryToMeshChunks]). Set its ShaderCode to:
`SetupFrag(pin); frag.albedo.rgb = 0.5 + 0.5 * cos(6.2832 * (Chunk.SeedIndex * 0.23 + float3(0, 0.33, 0.67))); c = ComputeShadedColor(pin);`

**Expected:**
- Each letter has a different color, taken from its character index (`Chunk.SeedIndex`).

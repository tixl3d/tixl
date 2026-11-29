---
id: mesh-lod-culling
title: Mesh LOD and culling
scope: rendering
tags: [mesh, performance]
added: 2026-11-29
added-in-version: 4.4
prerequisites:
  - The Examples package is available.
related-help:
  - ../.help/docs/using/OptimizingRenderingPerformance.md
---

## Step: Open the field

**Action:**
Open DrawMeshLodFieldExample, view its image output and open the Performance window. Play the camera loop, then pause at bar 0. Select DepthGroup.

**Expected:**
- The camera moves between the wall and the distant view of the field.
- Each DrawMeshLod has Repeated Mesh Count at 0 (automatic).
- Both is the default. One Mode control applies to both the rings and the spheres.

## Step: Check the near pose

**Action:**
At bar 0, select None, Culling, LOD and Both in turn. Let the counters refresh after each change.

**Expected:**
- Total triangles stays at 9,920,012. Candidates is 9,920,012 in None and Culling, and 11,848,012 in LOD and Both.
- Rendered triangles reads 9,920,012, 1,200,652, 3,749,916 and 821,740 respectively.
- Switching from None to Culling or from LOD to Both preserves the visible image.

## Step: Check distance and occlusion together

**Action:**
Repeat the four modes at bar 2 and bar 4. Compare Culling with Both at each pose.

**Expected:**
- At bar 2, Rendered triangles reads 9,920,012, 4,514,892, 2,547,244 and 1,356,812 in mode order.
- At bar 4, it reads 9,920,012, 6,312,332, 1,510,908 and 936,156.
- The full-detail baseline stays constant while the camera moves.

## Step: Check CPU command generation

**Action:**
Repeat the pose checks on macOS. To exercise the same command producer on a Vulkan test machine, set TIXL_CPU_INDEXED_INDIRECT=1 for a fresh TiXL process before launching the editor.

**Expected:**
- The same modes produce the same triangle counts and visible geometry.

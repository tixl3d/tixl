# KeepInTextureArray

*in [Lib.image.use](README.md)*

Stores copies of a texture in the slices of a texture array and outputs the array and one selected slice.

When TriggerWrite is true, SourceTexture is copied into the slice at WriteIndex. ReadIndex selects the slice that is output as SelectedSlice.

AKA: buffer, history, frames, slices

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ArraySize** (Int32) | Number of slices in the array (1 to 256). |
| **SourceTexture** (Texture2D) | — |
| **TriggerWrite** (Boolean) | While true, the source texture is copied into the slice at WriteIndex. |
| **WriteIndex** (Int32) | — |
| **ReadIndex** (Int32) | Slice that is output as SelectedSlice. Wraps around the array size. |

## Outputs
| Name | Type |
|---|---|
| **SelectedSlice** | T3.Core.DataTypes.Texture2D |
| **TextureArray** | T3.Core.DataTypes.Texture2D |


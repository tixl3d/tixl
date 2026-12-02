# TemporalAccumulation

*in [Lib.render.postfx](README.md)*

Blends each new frame of an image over the accumulated result of the previous frames.

This creates trails, smooths noisy renderings over time or averages jittered samples. Unlike [TXAA], there is no reprojection, so moving content leaves trails.

AKA: feedback, trails, accumulate, afterimage, echo

See also: [TXAA], [AfterGlow]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture** (Texture2D) | — |
| **FeedbackAmount** (Single) | How much of the previous result is kept. 0 shows only the new frame, values close to 1 produce long trails, 1 freezes the image. |

## Outputs
| Name | Type |
|---|---|
| **ColorBuffer** | T3.Core.DataTypes.Texture2D |


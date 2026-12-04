# Lib.numbers.float.process

## Operators

- [**Accumulator**](Accumulator.md) — Accumulates a value with the incoming increment.
- [**BlendValues**](BlendValues.md) — Blends between a number of connected values with a float index.
- [**Damp**](Damp.md) — Damps (i.e. smoothens or filters) an incoming float value.
- [**DampAngle**](DampAngle.md) — Damps (i.e. smoothens or filters) an incoming float value. Avoids flips when jumping from 359 to 0 degrees.
- [**DetectPulse**](DetectPulse.md) — Detects if rapid changes within an input signal exceed a threshold. This can be useful for detecting beats in OSC or audio signals.
- [**Ease**](Ease.md) — Creates smooth eased transitions whenever the input value changes.
- [**EaseKeys**](EaseKeys.md) — Overrides the interpolation between keyframes with an easing curve.
- [**FreezeValue**](FreezeValue.md) — Holds the input value depending on the Freeze input.
- [**HasValueDecreased**](HasValueDecreased.md) — Tests whether the incoming value has decreased by more than a threshold since the last update and outputs the result as a boolean.
- [**Lerp**](Lerp.md) — Blends linearly between two values.
- [**PeakLevel**](PeakLevel.md) — Analyzes the incoming value changes and outputs information about peaks.
- [**RemapValues**](RemapValues.md) — Maps an input value to the Y component of the Vector2 pair whose X component is closest to it.
- [**SmoothStep**](SmoothStep.md) — Remaps a value between Min and Max to a smooth 0 to 1 transition.
- [**Spring**](Spring.md) — Adds a bounce effect to the incoming value.

---

*Auto-generated from the operator library.*

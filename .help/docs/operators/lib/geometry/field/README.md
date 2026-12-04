# Lib.geometry.field

## Operators

- [**CustomScalarField**](CustomScalarField.md) — Compiles a C# snippet into a ScalarField.
- [**DistanceToPointsField**](DistanceToPointsField.md) — Produces a ScalarField measuring the distance to the closest point of a point list.
- [**GainAndBiasCurve**](GainAndBiasCurve.md) — Produces a RemapCurve applying Schlick gain and bias to a 0..1 value. X is gain, Y is bias; 0.5/0.5 is the identity.
- [**NoiseField**](NoiseField.md) — A ScalarField of 3D gradient noise sampled at the field position.
- [**RemapFieldValues**](RemapFieldValues.md) — Composes a ScalarField with a RemapCurve: evaluates the field, then remaps its value (e.g. with [GainAndBiasCurve]).

---

*Auto-generated from the operator library.*

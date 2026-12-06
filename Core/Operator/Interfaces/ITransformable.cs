using System;
using System.Numerics;
using T3.Core.Operator.Slots;

namespace T3.Core.Operator.Interfaces;

/// <summary>
/// Allows operators to be controlled by a 3d transform gizmo
/// </summary>
public interface ITransformable
{
    IInputSlot TranslationInput { get; }
    IInputSlot RotationInput { get;  }
    IInputSlot ScaleInput { get;  }

    /// <summary>
    /// A point (Vector3) the operator aims at, such as a light's or camera's target. When set, the rotate gizmo
    /// swings this point around <see cref="TranslationInput"/> instead of editing <see cref="RotationInput"/>,
    /// and moving the operator leaves it in place.
    /// </summary>
    IInputSlot AimTargetInput => null;

    /// <summary>
    /// Where the gizmo is drawn relative to <see cref="TranslationInput"/>, such as a scale and rotation pivot.
    /// Moving the gizmo still writes <see cref="TranslationInput"/>, so the offset is kept.
    /// </summary>
    Vector3 GizmoOffset => Vector3.Zero;
        
    Action<Instance, EvaluationContext> TransformCallback { get; set; }
}
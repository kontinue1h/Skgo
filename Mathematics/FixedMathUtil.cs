using FixedMathSharp;

namespace skgo.Mathematics;

/// <summary>Deterministic helpers on top of FixedMathSharp.</summary>
public static class FixedMathUtil
{
    public static readonly Fixed64 Two = (Fixed64)2;
    public static readonly Fixed64 Half = (Fixed64)1 / (Fixed64)2;
    public static readonly Fixed64 FullTurnDegrees = (Fixed64)360;

    /// <summary>Wraps an angle in degrees into the range [0, 360).</summary>
    public static Fixed64 WrapDegrees(Fixed64 degrees)
    {
        while (degrees >= FullTurnDegrees) degrees -= FullTurnDegrees;
        while (degrees < Fixed64.Zero) degrees += FullTurnDegrees;
        return degrees;
    }
}

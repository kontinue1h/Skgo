using FixedMathSharp;
using Microsoft.Xna.Framework;

namespace skgo.Mathematics;

/// <summary>Immutable 2D vector backed by fixed-point numbers.</summary>
public readonly struct FixVector2
{
    public readonly Fixed64 X;
    public readonly Fixed64 Y;

    public FixVector2(Fixed64 x, Fixed64 y)
    {
        X = x;
        Y = y;
    }

    public FixVector2(int v1, int v2) : this()
    {
        X = (Fixed64)v1;
       Y = (Fixed64)v2;
    }

    public static FixVector2 Zero => new(Fixed64.Zero, Fixed64.Zero);
    public static FixVector2 UnitX => new((Fixed64)1, Fixed64.Zero);

    public int V1 { get; }
    public int V2 { get; }

    // ── Conversions ─────────────────────────────────────────────
    public static explicit operator Vector2(FixVector2 v) => new((float)v.X, (float)v.Y);

    // ── Operators ───────────────────────────────────────────────
    public static FixVector2 operator +(FixVector2 a, FixVector2 b) => new(a.X + b.X, a.Y + b.Y);
    public static FixVector2 operator -(FixVector2 a, FixVector2 b) => new(a.X - b.X, a.Y - b.Y);
    public static FixVector2 operator *(FixVector2 a, Fixed64 s) => new(a.X * s, a.Y * s);
    public static FixVector2 operator /(FixVector2 a, Fixed64 s) => new(a.X / s, a.Y / s);

    // ── Length / direction ─────────────────────────────────────
    public Fixed64 Dot(FixVector2 other) => X * other.X + Y * other.Y;
    public Fixed64 LengthSquared() => X * X + Y * Y;
    public Fixed64 Length() => FixedMath.Sqrt(LengthSquared());

    public FixVector2 Normalized()
    {
        Fixed64 len = Length();
        return len <= Fixed64.Zero ? Zero : this / len;
    }

    /// <summary>Unit vector pointing along <paramref name="degrees"/> (0 = +X, increasing toward +Y).</summary>
    public static FixVector2 FromAngleDegrees(Fixed64 degrees)
    {
        Fixed64 rad = FixedMath.DegToRad(degrees);
        return new FixVector2(FixedMath.Cos(rad), FixedMath.Sin(rad));
    }

    public FixVector2 PerpCW() => new(Y, -X);
    public FixVector2 PerpCCW() => new(-Y, X);

    /// <summary>Angle in degrees [0, 360) of the line from <paramref name="from"/> to <paramref name="to"/>.</summary>
    public static Fixed64 AngleBetween(FixVector2 from, FixVector2 to)
    {
        FixVector2 d = to - from;
        Fixed64 deg = FixedMath.RadToDeg(FixedMath.Atan2(d.Y, d.X));
        if (deg < Fixed64.Zero) deg += FixedMathUtil.FullTurnDegrees;
        return deg;
    }
}

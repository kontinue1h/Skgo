using FixedMathSharp;

namespace skgo;

/// <summary>
/// The grapple's timing challenge: a point sweeps back and forth along a bar, and the grappling
/// player must stop it inside a zone. Holds no data. Positions on the bar go from 0 to 1.
/// </summary>
public static class GrappleTiming
{
    /// <summary>The zone never starts closer than this to where the point starts, so there is time to react.</summary>
    private static readonly Fixed64 EarliestZoneStart = Fixed64.One / (Fixed64)4;

    public static bool IsStopped(in Character grappler) => grappler.TimingStopFrame > 0;

    /// <summary>Where the point is, or where it was stopped.</summary>
    public static Fixed64 Point(TimingConfig timing, in Character grappler) =>
        PointAt(timing, IsStopped(grappler) ? grappler.TimingStopFrame : grappler.StateFrame);

    public static Fixed64 PointAt(TimingConfig timing, int frame)
    {
        int there = timing.SweepFrames;
        int phase = frame % (there * 2);
        return (Fixed64)(phase <= there ? phase : there * 2 - phase) / (Fixed64)there;
    }

    /// <summary>
    /// The zone for the current attempt. It is wider for easier choices and the more knockback the
    /// opponent has built up; a width of 0 means the attempt can't succeed. Its place on the bar
    /// changes every attempt, but is worked out from the frame the attempt started on, so it
    /// needs no random numbers and every machine agrees on it.
    /// </summary>
    public static (Fixed64 Start, Fixed64 Width) Zone(GameConfig config, in GameState state)
    {
        bool isP1 = state.P1.State == CharacterState.GrappleTiming;
        Character grappler = isP1 ? state.P1 : state.P2;
        Character target = isP1 ? state.P2 : state.P1;

        Fixed64 width = ZoneWidth(config, grappler.GrappleChoice, target.Knockback, isP1 ? config.Weight.P2 : config.Weight.P1);
        Fixed64 latestStart = Fixed64.One - width;
        Fixed64 earliestStart = FixedMath.Min(EarliestZoneStart, latestStart);
        Fixed64 start = earliestStart + (latestStart - earliestStart) * Scatter(state.Frame - grappler.StateFrame);
        return (start, width);
    }

    /// <summary>A heavier target's knockback counts for less, just as it moves them less.</summary>
    public static Fixed64 ZoneWidth(GameConfig config, GrappleChoice choice, Fixed64 knockback, Fixed64 targetWeight)
    {
        TimingConfig timing = config.Timing;
        Fixed64 zone = choice switch
        {
            GrappleChoice.Push => timing.PushZone,
            GrappleChoice.Swap => timing.SwapZone,
            _ => timing.PinZone,
        };
        zone += timing.ZonePerKnockback * knockback * config.Weight.KnockbackTakenFactor(targetWeight);
        return FixedMath.Max(Fixed64.Zero, FixedMath.Min(zone, timing.MaxZone));
    }

    public static bool IsInZone(Fixed64 point, (Fixed64 Start, Fixed64 Width) zone) =>
        zone.Width > Fixed64.Zero && point >= zone.Start && point <= zone.Start + zone.Width;

    /// <summary>Turns a number into an unrelated-looking one from 0 up to, but not including, 1.</summary>
    private static Fixed64 Scatter(int seed)
    {
        uint x = (uint)seed;
        x = (x ^ (x >> 16)) * 0x45d9f3bu;
        x = (x ^ (x >> 16)) * 0x45d9f3bu;
        x ^= x >> 16;
        return Fixed64.FromRaw(x); // Fixed64 has 32 fractional bits, so any uint is below 1.
    }
}

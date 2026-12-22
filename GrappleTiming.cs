using FixedMathSharp;

namespace skgo;

/// <summary>
/// The grapple's timing challenge: a point sweeps back and forth along a bar, and the grappling
/// player must stop it inside a zone. Worked out from the state whenever it is needed, never
/// stored. Positions on the bar go from 0 to 1.
/// </summary>
public readonly struct GrappleTiming
{
    /// <summary>The zone never starts closer than this to where the point starts, so there is time to react.</summary>
    private static readonly Fixed64 EarliestZoneStart = Fixed64.One / (Fixed64)6;

    /// <summary>Frames the point takes to cross the bar once.</summary>
    public readonly int SweepFrames;
    /// <summary>Frames until the attempt fails by itself: the same number of crossings at any speed.</summary>
    public readonly int TotalFrames;
    /// <summary>Whether the grappled player braced for the right choice, which makes the point faster.</summary>
    public readonly bool IsBraced;
    public readonly Fixed64 ZoneStart;
    public readonly Fixed64 ZoneEnd;
    /// <summary>Whether the player has stopped the point.</summary>
    public readonly bool IsStopped;
    /// <summary>Where the point is, or where it was stopped.</summary>
    public readonly Fixed64 Point;

    /// <summary>The challenge in progress. One of the characters must be in GrappleTiming.</summary>
    public GrappleTiming(GameConfig config, in GameState state)
    {
        bool isP1 = state.P1.State == CharacterState.GrappleTiming;
        Character grappler = isP1 ? state.P1 : state.P2;
        Character target = isP1 ? state.P2 : state.P1;

        SweepFrames = GetSweepFrames(
            config, grappler.GrappleChoice, target.Knockback, isP1 ? config.Weight.P2 : config.Weight.P1);
        IsBraced = config.Timing.Bracing && target.GrappleChoice == grappler.GrappleChoice;
        if (IsBraced)
            SweepFrames = System.Math.Max(config.Timing.MinSweepFrames, (int)((Fixed64)SweepFrames * config.Timing.BracedSweepFactor));
        TotalFrames = SweepFrames * config.Timing.Sweeps;

        // The zone's place changes every attempt, but is worked out from the frame the attempt
        // started on, so it needs no random numbers and every machine agrees on it.
        Fixed64 latestStart = Fixed64.One - config.Timing.Zone;
        Fixed64 earliestStart = FixedMath.Min(EarliestZoneStart, latestStart);
        ZoneStart = earliestStart + (latestStart - earliestStart) * Scatter(state.Frame - grappler.StateFrame);
        ZoneEnd = ZoneStart + config.Timing.Zone;

        IsStopped = grappler.TimingStopFrame > 0;
        Point = PointAt(IsStopped ? grappler.TimingStopFrame : grappler.StateFrame, SweepFrames);
    }

    public bool IsInZone => Point >= ZoneStart && Point <= ZoneEnd;

    /// <summary>
    /// Harder choices sweep faster. The opponent's knockback slows every choice down, but a
    /// heavier opponent's counts for less, just as it moves them less. A pin only starts slowing
    /// down at the threshold, and gets much faster below it.
    /// </summary>
    public static int GetSweepFrames(GameConfig config, GrappleChoice choice, Fixed64 knockback, Fixed64 targetWeight)
    {
        TimingConfig timing = config.Timing;
        Fixed64 effective = knockback * config.Weight.KnockbackTakenFactor(targetWeight);
        Fixed64 frames;
        if (choice == GrappleChoice.Pin)
        {
            Fixed64 progress = config.KnockbackFraction(knockback, targetWeight) / timing.PinThreshold;
            Fixed64 pastThreshold = effective - timing.PinThreshold * config.Arena.Right;
            // Squared, so a pin gets hard quickly below the threshold.
            frames = progress < Fixed64.One
                ? (Fixed64)timing.PinSweepFrames * progress * progress
                : (Fixed64)timing.PinSweepFrames + timing.SweepFramesPerKnockback * pastThreshold;
        }
        else
        {
            int unslowed = choice == GrappleChoice.Push ? timing.PushSweepFrames : timing.SwapSweepFrames;
            frames = (Fixed64)unslowed + timing.SweepFramesPerKnockback * effective;
        }
        return System.Math.Max(timing.MinSweepFrames, (int)FixedMath.Min(frames, (Fixed64)timing.MaxSweepFrames));
    }

    public static Fixed64 PointAt(int frame, int sweepFrames)
    {
        int phase = frame % (sweepFrames * 2);
        return (Fixed64)(phase <= sweepFrames ? phase : sweepFrames * 2 - phase) / (Fixed64)sweepFrames;
    }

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

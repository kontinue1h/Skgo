#nullable enable
using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using FixedMathSharp;
using skgo.Mathematics;

namespace skgo;

/// <summary>
/// The values a match is played with, read from JSON. Immutable, and kept out of
/// <see cref="GameState"/>: it never changes during a match, so it needn't be saved or rolled
/// back. Both sides of a netplay match must use the same config.
/// </summary>
public sealed record GameConfig
{
    public required ArenaConfig Arena { get; init; }
    public required CharacterConfig Character { get; init; }
    public required WeightConfig Weight { get; init; }
    public required DashConfig Dash { get; init; }
    public required AttackConfig Attack { get; init; }
    public required GuardConfig Guard { get; init; }
    public required GrabConfig Grab { get; init; }
    public required TimingConfig Timing { get; init; }
    public required RoundConfig Round { get; init; }

    /// <summary>Keeps the arithmetic on frame counts well clear of overflow.</summary>
    private const int MaxFrames = 10_000;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        // Report misspelt, repeated and null fields instead of ignoring them.
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        Converters = { new Fixed64Converter() },
    };

    /// <exception cref="InvalidDataException">The file has a mistake; the message says what and where.</exception>
    public static GameConfig Load(string path)
    {
        try
        {
            return Parse(File.ReadAllText(path));
        }
        catch (InvalidDataException e)
        {
            throw new InvalidDataException($"{path}: {e.Message}", e);
        }
    }

    /// <exception cref="InvalidDataException">The JSON has a mistake; the message says what and where.</exception>
    public static GameConfig Parse(string json)
    {
        GameConfig config;
        try
        {
            config = JsonSerializer.Deserialize<GameConfig>(json, Options)
                ?? throw new InvalidDataException("the config is null");
        }
        catch (JsonException e)
        {
            throw new InvalidDataException(e.Message, e);
        }
        config.Validate();
        return config;
    }

    private void Validate()
    {
        Require(Character.Width > Fixed64.Zero, "character.width must be more than 0");
        Require(Character.Height > Fixed64.Zero, "character.height must be more than 0");
        Require(Character.WalkSpeed >= Fixed64.Zero, "character.walkSpeed can't be negative");
        Require(Weight.P1 > Fixed64.Zero && Weight.P1 <= (Fixed64)100, "weight.p1 must be more than 0, up to 100");
        Require(Weight.P2 > Fixed64.Zero && Weight.P2 <= (Fixed64)100, "weight.p2 must be more than 0, up to 100");
        Require(Weight.SpeedPenalty >= Fixed64.Zero && Weight.SpeedPenalty <= Fixed64.One, "weight.speedPenalty must be 0 to 1");
        Require(Weight.KnockbackResistance >= Fixed64.Zero && Weight.KnockbackResistance <= Fixed64.One,
            "weight.knockbackResistance must be 0 to 1");
        Require(Weight.Power >= Fixed64.Zero && Weight.Power <= Fixed64.One, "weight.power must be 0 to 1");
        Require(Dash.DoubleTapFrames is >= 1 and <= MaxFrames, "dash.doubleTapFrames must be 1 to 10000");
        Require(Dash.Frames is >= 1 and <= MaxFrames, "dash.frames must be 1 to 10000");
        Require(Dash.RecoveryFrames is >= 0 and <= MaxFrames, "dash.recoveryFrames must be 0 to 10000");
        Require(Dash.TowardDistance >= Fixed64.Zero, "dash.towardDistance can't be negative");
        Require(Dash.AwayDistance >= Fixed64.Zero, "dash.awayDistance can't be negative");
        Require(Attack.StartupFrames is >= 1 and <= MaxFrames, "attack.startupFrames must be 1 to 10000");
        Require(Attack.MaxChargeFrames is >= 0 and <= MaxFrames, "attack.maxChargeFrames must be 0 to 10000");
        Require(Attack.ChargedKnockback >= Attack.Knockback, "attack.chargedKnockback must be at least attack.knockback");
        Require(Attack.ActiveFrames is >= 1 and <= MaxFrames, "attack.activeFrames must be 1 to 10000");
        Require(Attack.RecoveryFrames is >= 0 and <= MaxFrames, "attack.recoveryFrames must be 0 to 10000");
        Require(Attack.ChargedRecoveryFrames >= Attack.RecoveryFrames && Attack.ChargedRecoveryFrames <= MaxFrames,
            "attack.chargedRecoveryFrames must be at least attack.recoveryFrames, up to 10000");
        Require(Attack.Reach >= Fixed64.Zero, "attack.reach can't be negative");
        Require(Attack.Lunge >= Fixed64.Zero, "attack.lunge can't be negative");
        Require(Attack.ChargedLunge >= Attack.Lunge, "attack.chargedLunge must be at least attack.lunge");
        Require(Attack.HitstunFrames is >= 2 and <= MaxFrames, "attack.hitstunFrames must be 2 to 10000");
        Require(Attack.Knockback >= Fixed64.Zero, "attack.knockback can't be negative");
        Require(Attack.KnockbackGain >= Fixed64.Zero, "attack.knockbackGain can't be negative");
        Require(Guard.StunFrames is >= 2 and <= MaxFrames, "guard.stunFrames must be 2 to 10000");
        Require(Guard.Push >= Fixed64.Zero, "guard.push can't be negative");
        Require(Grab.StartupFrames is >= 0 and <= MaxFrames, "grab.startupFrames must be 0 to 10000");
        Require(Grab.ActiveFrames is >= 1 and <= MaxFrames, "grab.activeFrames must be 1 to 10000");
        Require(Grab.RecoveryFrames is >= 0 and <= MaxFrames, "grab.recoveryFrames must be 0 to 10000");
        Require(Grab.Reach >= Fixed64.Zero, "grab.reach can't be negative");
        Require(Grab.GrappleFrames is >= 1 and <= MaxFrames, "grab.grappleFrames must be 1 to 10000");
        Require(Grab.PushDistance >= Fixed64.Zero, "grab.pushDistance can't be negative");
        Require(Grab.ChoiceLockFrames >= 0 && Grab.ChoiceLockFrames < Grab.GrappleFrames,
            "grab.choiceLockFrames must be 0 or more, and less than grab.grappleFrames");
        Require(Grab.MaxReversals is >= 0 and <= MaxFrames, "grab.maxReversals must be 0 to 10000");
        Require(Grab.PushFollow >= Fixed64.Zero, "grab.pushFollow can't be negative");
        Require(Grab.PushRecoveryFrames is >= 2 and <= MaxFrames, "grab.pushRecoveryFrames must be 2 to 10000");
        Require(Grab.FailShiftDistance >= Fixed64.Zero, "grab.failShiftDistance can't be negative");
        Require(Grab.FailShiftFrames >= 1 && Grab.FailShiftFrames < Grab.GrappleFrames,
            "grab.failShiftFrames must be at least 1 and less than grab.grappleFrames");
        Require(Grab.BreakFrames is >= 2 and <= MaxFrames, "grab.breakFrames must be 2 to 10000");
        Require(Grab.BreakPush >= Fixed64.Zero, "grab.breakPush can't be negative");
        Require(Grab.KnockbackGain >= Fixed64.Zero, "grab.knockbackGain can't be negative");
        Require(Timing.Zone > Fixed64.Zero && Timing.Zone <= Fixed64.One, "timing.zone must be more than 0, up to 1");
        Require(Timing.Sweeps is >= 1 and <= 100, "timing.sweeps must be 1 to 100");
        Require(Timing.StopFrames is >= 0 and <= MaxFrames, "timing.stopFrames must be 0 to 10000");
        Require(Timing.MaxSweepFrames is >= 2 and <= MaxFrames, "timing.maxSweepFrames must be 2 to 10000");
        Require(IsSweep(Timing.PushSweepFrames), "timing.pushSweepFrames must be 2 to timing.maxSweepFrames");
        Require(IsSweep(Timing.SwapSweepFrames), "timing.swapSweepFrames must be 2 to timing.maxSweepFrames");
        Require(IsSweep(Timing.PinSweepFrames), "timing.pinSweepFrames must be 2 to timing.maxSweepFrames");
        Require(Timing.PinThreshold > Fixed64.Zero && Timing.PinThreshold <= Fixed64.One,
            "timing.pinThreshold must be more than 0, up to 1");
        Require(Timing.SweepFramesPerKnockback >= Fixed64.Zero && Timing.SweepFramesPerKnockback <= (Fixed64)100,
            "timing.sweepFramesPerKnockback must be 0 to 100");
        Require(Timing.BracedSweepFactor > Fixed64.Zero && Timing.BracedSweepFactor <= Fixed64.One,
            "timing.bracedSweepFactor must be more than 0, up to 1");
        Require(Round.WinsNeeded is >= 0 and <= 100, "round.winsNeeded must be 0 to 100");
        Require(Round.EndPauseFrames >= 1, "round.endPauseFrames must be at least 1");
        Require(Round.StartDistance >= Character.Width,
            "round.startDistance must be at least character.width, or the characters start overlapping");
        Require(Arena.Width - Character.Width >= Round.StartDistance,
            "arena.width must be at least round.startDistance + character.width, so both characters fit");
    }

    /// <summary>
    /// A knockback value on the scale that rules and the screen use. At 1 (100%), the value alone
    /// would send the character from the centre of the arena out of it. Can go above 1.
    /// </summary>
    public Fixed64 KnockbackFraction(Fixed64 knockback, Fixed64 weight) =>
        knockback * Weight.KnockbackTakenFactor(weight) / Arena.Right;

    private bool IsSweep(int frames) => frames >= 2 && frames <= Timing.MaxSweepFrames;

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidDataException(message);
    }

    /// <summary>Converts through decimal, never float, so every machine gets exactly the same value.</summary>
    private sealed class Fixed64Converter : JsonConverter<Fixed64>
    {
        private const decimal RawPerUnit = 4294967296m; // 2^32: Fixed64 has 32 fractional bits

        public override Fixed64 Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.Number || !reader.TryGetDecimal(out decimal value))
                throw new JsonException("Expected a number.");
            // Well inside Fixed64's range, so sums of config values can't overflow.
            if (Math.Abs(value) > 1_000_000m)
                throw new JsonException("Numbers can't be larger than 1000000.");
            return Fixed64.FromRaw((long)decimal.Round(value * RawPerUnit));
        }

        public override void Write(Utf8JsonWriter writer, Fixed64 value, JsonSerializerOptions options) =>
            writer.WriteNumberValue(value.m_rawValue / RawPerUnit);
    }
}

/// <summary>The stage: a flat floor at Y = 0, centred on X = 0.</summary>
public sealed record ArenaConfig
{
    public required Fixed64 Width { get; init; }

    [JsonIgnore] public Fixed64 Left => -Right;
    [JsonIgnore] public Fixed64 Right => Width * FixedMathUtil.Half;
}

/// <summary>Shared by both characters.</summary>
public sealed record CharacterConfig
{
    public required Fixed64 Width { get; init; }
    public required Fixed64 Height { get; init; }

    /// <summary>Pixels per frame.</summary>
    public required Fixed64 WalkSpeed { get; init; }
}

/// <summary>
/// Each character's weight, and how strongly weight changes what they can do. At weight 1 every
/// factor is exactly 1. Weight stands for progression, so with sensible settings more must
/// always be better overall: the slower movement has to cost less than the rest gains.
/// </summary>
public sealed record WeightConfig
{
    public required Fixed64 P1 { get; init; }
    public required Fixed64 P2 { get; init; }

    /// <summary>How much weight slows walking and dashing. 0 is not at all, 1 is the most.</summary>
    public required Fixed64 SpeedPenalty { get; init; }
    /// <summary>How much weight shortens the distance hits and grapple pushes send the character.</summary>
    public required Fixed64 KnockbackResistance { get; init; }
    /// <summary>How much weight strengthens the character's own hits and grapple pushes.</summary>
    public required Fixed64 Power { get; init; }

    /// <summary>Multiplies walk and dash speed.</summary>
    public Fixed64 SpeedFactor(Fixed64 weight) => Fixed64.One / Scale(SpeedPenalty, weight);
    /// <summary>Multiplies the distance the character is sent.</summary>
    public Fixed64 KnockbackTakenFactor(Fixed64 weight) => Fixed64.One / Scale(KnockbackResistance, weight);
    /// <summary>Multiplies the knockback the character deals and builds up in the opponent.</summary>
    public Fixed64 PowerFactor(Fixed64 weight) => Scale(Power, weight);

    // Always more than 0, because weight is more than 0 and strength is at most 1.
    private static Fixed64 Scale(Fixed64 strength, Fixed64 weight) =>
        Fixed64.One + strength * (weight - Fixed64.One);
}

public sealed record DashConfig
{
    /// <summary>Longest time from the first press of a direction to the second for a double tap.</summary>
    public required int DoubleTapFrames { get; init; }
    /// <summary>How long a dash moves for. It can't be cancelled.</summary>
    public required int Frames { get; init; }
    /// <summary>Frames after that, standing still, before the character can act or guard.</summary>
    public required int RecoveryFrames { get; init; }
    /// <summary>Pixels covered by a dash toward the opponent.</summary>
    public required Fixed64 TowardDistance { get; init; }
    /// <summary>Pixels covered by a dash away. Stops at the arena's edge.</summary>
    public required Fixed64 AwayDistance { get; init; }
    /// <summary>Prototype: dashing into the opponent starts a grapple, by the same rules as a grab.</summary>
    public required bool StartsGrapple { get; init; }

    [JsonIgnore] public int TotalFrames => Frames + RecoveryFrames;
}

public sealed record AttackConfig
{
    /// <summary>Frames before the attack can hit.</summary>
    public required int StartupFrames { get; init; }
    /// <summary>Frames during which it can hit.</summary>
    public required int ActiveFrames { get; init; }
    /// <summary>Frames after that before the attacker can act.</summary>
    public required int RecoveryFrames { get; init; }
    /// <summary>The same, at full charge.</summary>
    public required int ChargedRecoveryFrames { get; init; }

    /// <summary>Pixels the attack extends from the front of the attacker's rectangle.</summary>
    public required Fixed64 Reach { get; init; }

    /// <summary>Pixels an uncharged attack carries the attacker forward, spread over its active frames.</summary>
    public required Fixed64 Lunge { get; init; }
    /// <summary>The same, at full charge.</summary>
    public required Fixed64 ChargedLunge { get; init; }

    /// <summary>Frames a hit or pushed target can't act for, during which they slide back.</summary>
    public required int HitstunFrames { get; init; }
    /// <summary>Pixels an uncharged hit sends a target with no knockback built up.</summary>
    public required Fixed64 Knockback { get; init; }
    /// <summary>The same, at full charge.</summary>
    public required Fixed64 ChargedKnockback { get; init; }
    /// <summary>Longest an attack can be held at the end of its startup. 0 turns charging off.</summary>
    public required int MaxChargeFrames { get; init; }
    /// <summary>Pixels each hit adds to how far later hits send the target.</summary>
    public required Fixed64 KnockbackGain { get; init; }
}

public sealed record GuardConfig
{
    /// <summary>Frames the defender is held in guard after blocking an attack.</summary>
    public required int StunFrames { get; init; }
    /// <summary>Pixels a blocked attack slides the defender back. Stops at the arena's edge.</summary>
    public required Fixed64 Push { get; init; }
}

public sealed record GrabConfig
{
    /// <summary>Frames before the grab can connect.</summary>
    public required int StartupFrames { get; init; }
    /// <summary>Frames during which it can connect.</summary>
    public required int ActiveFrames { get; init; }
    /// <summary>Frames before the grabber can act after a miss.</summary>
    public required int RecoveryFrames { get; init; }

    /// <summary>Pixels the grab extends from the front of the grabber's rectangle.</summary>
    public required Fixed64 Reach { get; init; }

    /// <summary>
    /// How long the grappling player has. They can choose push, swap or pin, and change their
    /// mind, until it runs out. A reversal gives the opponent the same time.
    /// </summary>
    public required int GrappleFrames { get; init; }
    /// <summary>
    /// The choice can't change for this long before the time runs out, so the opponent has a
    /// moment to brace for it.
    /// </summary>
    public required int ChoiceLockFrames { get; init; }
    /// <summary>
    /// How many times in a row a grapple can be reversed. The next failure breaks both apart, so
    /// a grapple always ends.
    /// </summary>
    public required int MaxReversals { get; init; }

    /// <summary>
    /// Prototype: a failed grapple shifts both characters toward the side of the one who failed,
    /// which can ring them out.
    /// </summary>
    public required bool FailShifts { get; init; }
    /// <summary>Pixels both characters shift.</summary>
    public required Fixed64 FailShiftDistance { get; init; }
    /// <summary>How long the shift takes, at the start of the new grappling player's turn.</summary>
    public required int FailShiftFrames { get; init; }

    /// <summary>Frames neither can act for while being pushed apart by a break.</summary>
    public required int BreakFrames { get; init; }
    /// <summary>Pixels a break pushes each character back. Stops at the arena's edge.</summary>
    public required Fixed64 BreakPush { get; init; }

    /// <summary>Pixels a grapple push sends a target with no knockback built up.</summary>
    public required Fixed64 PushDistance { get; init; }
    /// <summary>
    /// Pixels the grappler follows a pushed opponent. The same at any knockback, so the gap left
    /// grows as the opponent's knockback builds up.
    /// </summary>
    public required Fixed64 PushFollow { get; init; }
    /// <summary>
    /// Frames before the grappler can act after a push. The target is in hitstun for
    /// attack.hitstunFrames, so the difference is the grappler's advantage.
    /// </summary>
    public required int PushRecoveryFrames { get; init; }
    /// <summary>Pixels each grapple push adds to how far later hits and pushes send the target.</summary>
    public required Fixed64 KnockbackGain { get; init; }

    [JsonIgnore] public int TotalFrames => StartupFrames + ActiveFrames + RecoveryFrames;
    /// <summary>The last frame of a grapple on which the choice can change.</summary>
    [JsonIgnore] public int LastChoiceFrame => GrappleFrames - ChoiceLockFrames;
}

/// <summary>The timing challenge that decides whether a grapple choice succeeds.</summary>
public sealed record TimingConfig
{
    /// <summary>Size of the zone as a fraction of the bar, the same for every choice.</summary>
    public required Fixed64 Zone { get; init; }

    /// <summary>
    /// Frames the point takes to cross the bar once, for each choice. Push and swap are against an
    /// opponent with no knockback, pin against one at <see cref="PinThreshold"/>. Lower is harder.
    /// </summary>
    public required int PushSweepFrames { get; init; }
    public required int SwapSweepFrames { get; init; }
    public required int PinSweepFrames { get; init; }
    /// <summary>
    /// The opponent's knockback, as a fraction, from which a pin is a fair attempt. Below it the
    /// point speeds up sharply, so pins mostly fail.
    /// </summary>
    public required Fixed64 PinThreshold { get; init; }
    /// <summary>How many frames each pixel of the opponent's knockback adds to a crossing.</summary>
    public required Fixed64 SweepFramesPerKnockback { get; init; }
    /// <summary>The slowest a crossing can get.</summary>
    public required int MaxSweepFrames { get; init; }
    /// <summary>The fastest a crossing can get. Any faster and the point could skip over the zone.</summary>
    [JsonIgnore] public int MinSweepFrames =>
        (int)Math.Min((Fixed64.One.m_rawValue + Zone.m_rawValue - 1) / Zone.m_rawValue, MaxSweepFrames); // 1 / Zone, rounded up

    /// <summary>
    /// Prototype: the grappled player can brace for one of the choices. If they are right, the
    /// point crosses faster.
    /// </summary>
    public required bool Bracing { get; init; }
    /// <summary>A crossing's time is multiplied by this when they braced for the right choice.</summary>
    public required Fixed64 BracedSweepFactor { get; init; }

    /// <summary>How many times the point crosses the bar before the attempt fails by itself.</summary>
    public required int Sweeps { get; init; }
    /// <summary>How long the stopped point is shown before the result happens.</summary>
    public required int StopFrames { get; init; }
}

public sealed record RoundConfig
{
    /// <summary>Distance between the characters' centres when a round starts.</summary>
    public required Fixed64 StartDistance { get; init; }

    /// <summary>How long the controls are disabled after a round ends, before the next one starts.</summary>
    public required int EndPauseFrames { get; init; }

    /// <summary>Rounds a player must win to win the match. 0 is endless.</summary>
    public required int WinsNeeded { get; init; }
}

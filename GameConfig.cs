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
        Require(Grab.BreakFrames is >= 2 and <= MaxFrames, "grab.breakFrames must be 2 to 10000");
        Require(Grab.BreakPush >= Fixed64.Zero, "grab.breakPush can't be negative");
        Require(Grab.KnockbackGain >= Fixed64.Zero, "grab.knockbackGain can't be negative");
        Require(Timing.SweepFrames is >= 2 and <= MaxFrames, "timing.sweepFrames must be 2 to 10000");
        Require(Timing.Sweeps is >= 1 and <= 100, "timing.sweeps must be 1 to 100");
        Require(Timing.StopFrames is >= 0 and <= MaxFrames, "timing.stopFrames must be 0 to 10000");
        Require(Timing.MaxZone > Fixed64.Zero && Timing.MaxZone <= Fixed64.One, "timing.maxZone must be more than 0, up to 1");
        Require(IsZone(Timing.PushZone), "timing.pushZone must be -10 to 1");
        Require(IsZone(Timing.SwapZone), "timing.swapZone must be -10 to 1");
        Require(IsZone(Timing.PinZone), "timing.pinZone must be -10 to 1");
        Require(Timing.ZonePerKnockback >= Fixed64.Zero && Timing.ZonePerKnockback <= Fixed64.One,
            "timing.zonePerKnockback must be 0 to 1");
        Require(Round.EndPauseFrames >= 1, "round.endPauseFrames must be at least 1");
        Require(Round.StartDistance >= Character.Width,
            "round.startDistance must be at least character.width, or the characters start overlapping");
        Require(Arena.Width - Character.Width >= Round.StartDistance,
            "arena.width must be at least round.startDistance + character.width, so both characters fit");
    }

    private static bool IsZone(Fixed64 zone) => zone >= (Fixed64)(-10) && zone <= Fixed64.One;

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
    /// <summary>Frames before the grabber can act, after a miss or a push.</summary>
    public required int RecoveryFrames { get; init; }

    /// <summary>Pixels the grab extends from the front of the grabber's rectangle.</summary>
    public required Fixed64 Reach { get; init; }

    /// <summary>
    /// How long the grappling player has. They can choose push, swap or pin, and change their
    /// mind, until it runs out. A reversal gives the opponent the same time.
    /// </summary>
    public required int GrappleFrames { get; init; }
    /// <summary>Frames neither can act for while being pushed apart by a break.</summary>
    public required int BreakFrames { get; init; }
    /// <summary>Pixels a break pushes each character back. Stops at the arena's edge.</summary>
    public required Fixed64 BreakPush { get; init; }

    /// <summary>Pixels a grapple push sends a target with no knockback built up.</summary>
    public required Fixed64 PushDistance { get; init; }
    /// <summary>Pixels each grapple push adds to how far later hits and pushes send the target.</summary>
    public required Fixed64 KnockbackGain { get; init; }

    [JsonIgnore] public int TotalFrames => StartupFrames + ActiveFrames + RecoveryFrames;
}

/// <summary>
/// The timing challenge that decides whether a grapple choice succeeds. Zones are fractions of the
/// bar: 0.25 is a quarter of it.
/// </summary>
public sealed record TimingConfig
{
    /// <summary>Frames the point takes to cross the bar once. Lower is faster and harder.</summary>
    public required int SweepFrames { get; init; }
    /// <summary>How many times it crosses before the attempt fails by itself.</summary>
    public required int Sweeps { get; init; }
    /// <summary>How long the stopped point is shown before the result happens.</summary>
    public required int StopFrames { get; init; }

    /// <summary>Zone for each choice against an opponent with no knockback. Negative means they need some first.</summary>
    public required Fixed64 PushZone { get; init; }
    public required Fixed64 SwapZone { get; init; }
    public required Fixed64 PinZone { get; init; }
    /// <summary>How much each pixel of the opponent's knockback adds to the zone.</summary>
    public required Fixed64 ZonePerKnockback { get; init; }
    /// <summary>The widest the zone can get.</summary>
    public required Fixed64 MaxZone { get; init; }

    [JsonIgnore] public int TotalFrames => SweepFrames * Sweeps;
}

public sealed record RoundConfig
{
    /// <summary>Distance between the characters' centres when a round starts.</summary>
    public required Fixed64 StartDistance { get; init; }

    /// <summary>How long play freezes after a round ends.</summary>
    public required int EndPauseFrames { get; init; }
}

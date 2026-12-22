using FixedMathSharp;
using skgo.Mathematics;

namespace skgo;

/// <summary>
/// What each <see cref="CharacterState"/> does and what it can change into. Holds no data:
/// everything is worked out from the <see cref="Character"/> and the config.
/// </summary>
/// <remarks>
/// A state that lasts N frames covers StateFrame 0 to N - 1, counting the frame it was entered.
/// Charging an attack holds StateFrame still, so an attack's real length includes AttackCharge.
/// </remarks>
public static class CharacterStates
{
    /// <summary>Advances one character by a frame: ends finished states, then acts on input if free to.</summary>
    public static void Update(GameConfig config, ref Character c, Buttons input)
    {
        Buttons pressed = input & ~c.Input;
        c.Input = input;
        c.StateFrame++;
        Buttons doubleTap = TrackDoubleTap(ref c, pressed, config.Dash.DoubleTapFrames);

        switch (c.State)
        {
            case CharacterState.Idle:
            case CharacterState.Walk:
            case CharacterState.Guard:
                UpdateFree(ref c, pressed, doubleTap);
                break;
            case CharacterState.DashToward:
            case CharacterState.DashAway:
                if (c.StateFrame >= config.Dash.TotalFrames) UpdateFree(ref c, pressed, doubleTap);
                break;
            case CharacterState.Attack:
                UpdateCharge(config.Attack, ref c);
                if (c.StateFrame >= AttackFrames(config.Attack, c)) UpdateFree(ref c, pressed, doubleTap);
                break;
            case CharacterState.Hitstun:
                if (c.StateFrame >= config.Attack.HitstunFrames) UpdateFree(ref c, pressed, doubleTap);
                break;
            case CharacterState.GuardStun:
                if (c.StateFrame >= config.Guard.StunFrames) UpdateFree(ref c, pressed, doubleTap);
                break;
            case CharacterState.Grab:
                if (c.StateFrame >= config.Grab.TotalFrames) UpdateFree(ref c, pressed, doubleTap);
                break;
            case CharacterState.PushFollow:
                if (c.StateFrame >= config.Grab.PushRecoveryFrames) UpdateFree(ref c, pressed, doubleTap);
                break;
            case CharacterState.GrappleBreak:
                if (c.StateFrame >= config.Grab.BreakFrames) UpdateFree(ref c, pressed, doubleTap);
                break;
            case CharacterState.Grappling:
            case CharacterState.GrappleTiming:
            case CharacterState.Grappled:
                break; // Involves both characters, so Simulation ends it.
        }
    }

    /// <summary>Starts a state from its first frame, even if already in it.</summary>
    public static void Enter(ref Character c, CharacterState state)
    {
        c.State = state;
        c.StateFrame = 0;
        c.AttackCharge = 0;
        c.AttackHasLanded = false;
        c.GrappleChoice = GrappleChoice.None;
        c.GrappleReversals = 0;
        c.TimingStopFrame = 0;
    }

    /// <summary>How far the character moves itself this frame. Positive is toward the opponent.</summary>
    public static Fixed64 MoveToward(GameConfig config, Fixed64 weight, in Character c) => c.State switch
    {
        CharacterState.Walk => config.Character.WalkSpeed * (Fixed64)WalkDirection(c.Input) * config.Weight.SpeedFactor(weight),
        CharacterState.DashToward when IsDashMoving(config.Dash, c) => config.Dash.TowardDistance / (Fixed64)config.Dash.Frames * config.Weight.SpeedFactor(weight),
        CharacterState.DashAway when IsDashMoving(config.Dash, c) => -config.Dash.AwayDistance / (Fixed64)config.Dash.Frames * config.Weight.SpeedFactor(weight),
        CharacterState.Attack when IsAttackActive(config.Attack, c) =>
            ByCharge(config.Attack, c, config.Attack.Lunge, config.Attack.ChargedLunge) / (Fixed64)config.Attack.ActiveFrames,
        CharacterState.Hitstun => -SlideDistance(c.HitDistance, c.StateFrame, config.Attack.HitstunFrames),
        CharacterState.GuardStun => -SlideDistance(config.Guard.Push, c.StateFrame, config.Guard.StunFrames),
        // Steady, so it doesn't catch up with the opponent, whose slide starts fast. It starts on
        // frame 1, because the push happens after movement on frame 0.
        CharacterState.PushFollow => config.Grab.PushFollow / (Fixed64)(config.Grab.PushRecoveryFrames - 1),
        CharacterState.GrappleBreak => -SlideDistance(config.Grab.BreakPush, c.StateFrame, config.Grab.BreakFrames),
        _ => Fixed64.Zero,
    };

    private static bool IsDash(in Character c) =>
        c.State is CharacterState.DashToward or CharacterState.DashAway;

    /// <summary>Whether a dash is still moving, rather than recovering.</summary>
    public static bool IsDashMoving(DashConfig dash, in Character c) => IsDash(c) && c.StateFrame < dash.Frames;

    public static bool IsDashRecovering(DashConfig dash, in Character c) => IsDash(c) && c.StateFrame >= dash.Frames;

    public static bool IsAttackActive(AttackConfig attack, in Character c) =>
        c.State == CharacterState.Attack
        && c.StateFrame >= attack.StartupFrames
        && c.StateFrame < attack.StartupFrames + attack.ActiveFrames;

    /// <summary>
    /// How long the current attack lasts, not counting time spent charging. Recovery rises evenly
    /// from RecoveryFrames to ChargedRecoveryFrames with the charge, whether or not it lands.
    /// </summary>
    public static int AttackFrames(AttackConfig attack, in Character c)
    {
        int recovery = attack.RecoveryFrames;
        if (attack.MaxChargeFrames > 0)
            recovery += (attack.ChargedRecoveryFrames - attack.RecoveryFrames) * c.AttackCharge / attack.MaxChargeFrames;
        return attack.StartupFrames + attack.ActiveFrames + recovery;
    }

    /// <summary>Whether an attack has been held past its startup and not yet released.</summary>
    public static bool IsCharging(AttackConfig attack, in Character c) =>
        c.State == CharacterState.Attack && c.AttackCharge > 0 && c.StateFrame < attack.StartupFrames;

    /// <summary>How charged the current attack is, from 0 to 1.</summary>
    public static Fixed64 ChargeFraction(AttackConfig attack, in Character c) =>
        attack.MaxChargeFrames == 0 ? Fixed64.Zero : (Fixed64)c.AttackCharge / (Fixed64)attack.MaxChargeFrames;

    /// <summary>A value that rises evenly from uncharged to fully charged, for the current attack.</summary>
    public static Fixed64 ByCharge(AttackConfig attack, in Character c, Fixed64 uncharged, Fixed64 charged) =>
        uncharged + (charged - uncharged) * ChargeFraction(attack, c);

    /// <summary>
    /// Holding attack at the end of startup keeps the attack on its last startup frame, until it
    /// is released or fully charged. Letting go earlier adds no frames.
    /// </summary>
    private static void UpdateCharge(AttackConfig attack, ref Character c)
    {
        bool startupEnded = c.StateFrame == attack.StartupFrames;
        bool held = (c.Input & Buttons.Attack) != 0;
        if (!startupEnded || !held || c.AttackCharge >= attack.MaxChargeFrames) return;
        c.StateFrame--;
        c.AttackCharge++;
    }

    public static bool IsGrabActive(GrabConfig grab, in Character c) =>
        c.State == CharacterState.Grab
        && c.StateFrame >= grab.StartupFrames
        && c.StateFrame < grab.StartupFrames + grab.ActiveFrames;

    /// <summary>
    /// Attack beats grab, so an attack can only be grabbed once it is recovering. Stunned
    /// characters can't be grabbed, so a grab never follows a hit for free.
    /// </summary>
    public static bool CanBeGrabbed(AttackConfig attack, in Character c) => c.State switch
    {
        CharacterState.Attack => c.StateFrame >= attack.StartupFrames + attack.ActiveFrames,
        CharacterState.Hitstun or CharacterState.GuardStun or CharacterState.GrappleBreak => false,
        _ => true,
    };

    /// <summary>In control of a grapple, whether still choosing or already attempting the choice.</summary>
    public static bool IsGrappler(in Character c) =>
        c.State is CharacterState.Grappling or CharacterState.GrappleTiming;

    public static bool IsGuarding(in Character c) =>
        c.State is CharacterState.Guard or CharacterState.GuardStun;

    /// <summary>
    /// Returns the direction double-tapped this frame, or None. Runs in every state, so the
    /// first tap can be made before the character is free to dash.
    /// </summary>
    private static Buttons TrackDoubleTap(ref Character c, Buttons pressed, int window)
    {
        if (c.TapDirection != Buttons.None && ++c.TapAge > window)
        {
            c.TapDirection = Buttons.None;
            c.TapAge = 0;
        }

        Buttons direction = pressed & (Buttons.Toward | Buttons.Away);
        if (direction == Buttons.None) return Buttons.None;

        // Pressing both directions at once isn't a tap of either. A completed double tap is
        // cleared too, so a third tap starts a new one.
        bool isDouble = direction == c.TapDirection;
        bool isTap = direction is Buttons.Toward or Buttons.Away;
        c.TapDirection = isTap && !isDouble ? direction : Buttons.None;
        c.TapAge = 0;
        return isDouble ? direction : Buttons.None;
    }

    private static void UpdateFree(ref Character c, Buttons pressed, Buttons doubleTap)
    {
        if ((pressed & Buttons.Attack) != 0)
        {
            Enter(ref c, CharacterState.Attack);
            return;
        }
        if ((pressed & Buttons.Grab) != 0)
        {
            Enter(ref c, CharacterState.Grab);
            return;
        }
        CharacterState state =
            (c.Input & Buttons.Guard) != 0 ? CharacterState.Guard
            : doubleTap == Buttons.Toward ? CharacterState.DashToward
            : doubleTap == Buttons.Away ? CharacterState.DashAway
            : WalkDirection(c.Input) != 0 ? CharacterState.Walk
            : CharacterState.Idle;
        if (c.State != state) Enter(ref c, state);
    }

    /// <summary>1 toward, -1 away, 0 for neither or both.</summary>
    private static int WalkDirection(Buttons input)
    {
        bool toward = (input & Buttons.Toward) != 0;
        bool away = (input & Buttons.Away) != 0;
        if (toward == away) return 0;
        return toward ? 1 : -1;
    }

    /// <summary>
    /// One frame of a slide that starts fast and slows evenly to a stop, covering
    /// <paramref name="total"/> over frames 1 to <paramref name="frames"/> - 1. (The hit lands
    /// after movement on frame 0.)
    /// </summary>
    private static Fixed64 SlideDistance(Fixed64 total, int frame, int frames) =>
        total * (Fixed64)(2 * (frames - frame)) / (Fixed64)(frames * (frames - 1));
}

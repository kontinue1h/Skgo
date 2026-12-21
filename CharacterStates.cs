using FixedMathSharp;
using skgo.Mathematics;

namespace skgo;

/// <summary>
/// What each <see cref="CharacterState"/> does and what it can change into. Holds no data:
/// everything is worked out from the <see cref="Character"/> and the config.
/// </summary>
/// <remarks>
/// A state that lasts N frames covers StateFrame 0 to N - 1, counting the frame it was entered.
/// </remarks>
public static class CharacterStates
{
    /// <summary>Advances one character by a frame: ends finished states, then acts on input if free to.</summary>
    public static void Update(GameConfig config, ref Character c, Buttons input)
    {
        Buttons pressed = input & ~c.Input;
        c.Input = input;
        c.StateFrame++;

        switch (c.State)
        {
            case CharacterState.Idle:
            case CharacterState.Walk:
            case CharacterState.Guard:
                UpdateFree(ref c, pressed);
                break;
            case CharacterState.Attack:
                if (c.StateFrame >= config.Attack.TotalFrames) UpdateFree(ref c, pressed);
                break;
            case CharacterState.Hitstun:
                if (c.StateFrame >= config.Attack.HitstunFrames) UpdateFree(ref c, pressed);
                break;
            case CharacterState.GuardStun:
                if (c.StateFrame >= config.Guard.StunFrames) UpdateFree(ref c, pressed);
                break;
            case CharacterState.Grab:
                if (c.StateFrame >= config.Grab.TotalFrames) UpdateFree(ref c, pressed);
                break;
            case CharacterState.Grappling:
            case CharacterState.Grappled:
                break; // Involves both characters, so Simulation ends it.
        }
    }

    /// <summary>Starts a state from its first frame, even if already in it.</summary>
    public static void Enter(ref Character c, CharacterState state)
    {
        c.State = state;
        c.StateFrame = 0;
        c.AttackHasHit = false;
    }

    /// <summary>How far the character moves itself this frame. Positive is toward the opponent.</summary>
    public static Fixed64 MoveToward(GameConfig config, in Character c) => c.State switch
    {
        CharacterState.Walk => config.Character.WalkSpeed * (Fixed64)WalkDirection(c.Input),
        CharacterState.Hitstun => -SlideDistance(c.HitDistance, c.StateFrame, config.Attack.HitstunFrames),
        CharacterState.GuardStun => -SlideDistance(config.Guard.Push, c.StateFrame, config.Guard.StunFrames),
        _ => Fixed64.Zero,
    };

    public static bool IsAttackActive(AttackConfig attack, in Character c) =>
        c.State == CharacterState.Attack
        && c.StateFrame >= attack.StartupFrames
        && c.StateFrame < attack.StartupFrames + attack.ActiveFrames;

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
        CharacterState.Hitstun or CharacterState.GuardStun => false,
        _ => true,
    };

    public static bool IsGuarding(in Character c) =>
        c.State is CharacterState.Guard or CharacterState.GuardStun;

    private static void UpdateFree(ref Character c, Buttons pressed)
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

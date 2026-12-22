using System;
using FixedMathSharp;
using skgo.Mathematics;

namespace skgo;

/// <summary>The buttons one player holds during a frame. Directions are relative to the opponent.</summary>
[Flags]
public enum Buttons : byte
{
    None = 0,
    Toward = 1 << 0,
    Away = 1 << 1,
    Attack = 1 << 2,
    Guard = 1 << 3,
    Grab = 1 << 4,
}

/// <summary>What a character is doing. The behaviour is in <see cref="CharacterStates"/>.</summary>
public enum CharacterState : byte
{
    Idle,
    Walk,
    DashToward,
    DashAway,
    Attack,
    Hitstun,
    Guard,
    /// <summary>Held in guard after blocking an attack.</summary>
    GuardStun,
    /// <summary>Reaching for a grab. Becomes <see cref="Grappling"/> if it connects.</summary>
    Grab,
    /// <summary>Holding the opponent, who is <see cref="Grappled"/>.</summary>
    Grappling,
    /// <summary>Trying to stop the point in the zone, to carry out the choice. The opponent is still <see cref="Grappled"/>.</summary>
    GrappleTiming,
    /// <summary>Following the opponent after a successful grapple push.</summary>
    PushFollow,
    /// <summary>Held by the opponent, who is <see cref="Grappling"/>.</summary>
    Grappled,
    /// <summary>Being pushed apart after a grapple swap or when two grabs clash.</summary>
    GrappleBreak,
}

/// <summary>
/// One character's data. A struct, so copying a <see cref="GameState"/> copies it too. Don't
/// store anything that can be worked out from these fields and the config.
/// </summary>
public struct Character
{
    /// <summary>Bottom centre of the character's rectangle (its feet).</summary>
    public FixVector2 Position;

    public CharacterState State;
    /// <summary>Frames since the state was entered; 0 on the frame it was.</summary>
    public int StateFrame;

    /// <summary>Buttons held on the latest frame, used to tell new presses from held ones.</summary>
    public Buttons Input;

    /// <summary>The last direction pressed, or None. Pressing it again soon enough is a double tap.</summary>
    public Buttons TapDirection;
    /// <summary>Frames since <see cref="TapDirection"/> was pressed.</summary>
    public int TapAge;

    /// <summary>Extra pixels every hit sends this character. Builds up over a round.</summary>
    public Fixed64 Knockback;

    /// <summary>Total pixels the latest hit slides this character.</summary>
    public Fixed64 HitDistance;

    /// <summary>Frames the current attack has been charged for.</summary>
    public int AttackCharge;

    /// <summary>The current attack has already hit or been blocked, so it can't land again.</summary>
    public bool AttackHasLanded;

    /// <summary>
    /// For the grappling player, what they will do when their time is up. For the grappled one,
    /// the choice they are bracing for. Both can change until then.
    /// </summary>
    public GrappleChoice GrappleChoice;

    /// <summary>
    /// How many times in a row the current grapple has been reversed. Kept on the grappling
    /// player; 0 when the grapple came straight from a grab.
    /// </summary>
    public int GrappleReversals;

    /// <summary>The StateFrame at which the point was stopped in the timing challenge; 0 while it is moving.</summary>
    public int TimingStopFrame;
}

public enum GrappleChoice : byte
{
    /// <summary>Nothing chosen yet. If it stays that way the grapple is reversed.</summary>
    None,
    Push,
    Swap,
    Pin,
}

public enum RoundResult : byte
{
    /// <summary>The round is still being played.</summary>
    None,
    P1Wins,
    P2Wins,
    Draw,
}

/// <summary>
/// Everything that changes during a match, as a plain value: assigning it takes a complete snapshot.
/// Values that stay fixed for the whole match belong in <see cref="GameConfig"/> instead.
/// Keep it a plain value: no classes, arrays or other references in here or in its fields.
/// </summary>
public struct GameState
{
    /// <summary>Counts every step, including pauses; never resets between rounds.</summary>
    public int Frame;

    public RoundResult Result;
    /// <summary>Frames left before the next round starts, once <see cref="Result"/> is set. Stays at 0 after the last round.</summary>
    public int PauseFrames;

    /// <summary>Rounds each player has won this match.</summary>
    public int P1Wins;
    public int P2Wins;

    public Character P1;
    public Character P2;
}

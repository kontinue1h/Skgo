using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace skgo;

/// <summary>
/// Draws one character as a puppet, posed from the game state. Only reads the state, and never
/// changes it. Idle, attacks and guarding are animated so far; every other state uses the pose
/// the character was drawn in.
/// </summary>
/// <remarks>
/// Remembers the last pose it drew, to blend from it when the state changes. That is only for
/// looks, so it isn't part of the game state, and each character needs its own controller.
/// </remarks>
public sealed class AnimationController(Puppet puppet, Texture2D pixel)
{
    private static readonly PuppetPose Neutral = new();
    private static readonly PuppetPose WindUp = new(Torso: -10, Head: 6, FrontArm: 65, BackArm: -25, FrontLeg: 3, BackLeg: -3);
    private static readonly PuppetPose ChargedWindUp = new(Torso: -20, Head: 14, FrontArm: 115, BackArm: -45, FrontLeg: 5, BackLeg: -5);
    private static readonly PuppetPose Strike = new(Torso: 14, Head: -8, FrontArm: -55, BackArm: 45, FrontLeg: 4, BackLeg: -5);
    private static readonly PuppetPose ChargedStrike = new(Torso: 26, Head: -16, FrontArm: -68, BackArm: 75, FrontLeg: 7, BackLeg: -8);

    /// <summary>How much of an attack's recovery is spent still reaching out, from 0 to 1.</summary>
    private const float StrikeHold = 0.3f;

    /// <summary>Frames for one breath in and out while idle.</summary>
    private const int BreathFrames = 100;

    private static readonly PuppetPose Guard = new(
        Torso: -4, Head: 12, FrontArm: -78, BackArm: -88, FrontLeg: 3, BackLeg: -3, TorsoShift: new Vector2(-2, 5));
    /// <summary>Knocked back by a blocked attack, before settling into <see cref="Guard"/> again.</summary>
    private static readonly PuppetPose GuardImpact = new(
        Torso: -18, Head: 20, FrontArm: -92, BackArm: -104, FrontLeg: 6, BackLeg: -5, TorsoShift: new Vector2(-7, 8));

    private CharacterState _lastState;
    private int _lastStateFrame;
    /// <summary>The pose drawn last, or null before the first.</summary>
    private PuppetPose? _shown;
    /// <summary>The pose that was showing when the current state was entered.</summary>
    private PuppetPose _blendFrom;

    /// <summary>Debug: swings every part back and forth, and marks the pivots they turn around.</summary>
    public bool TestPivots { get; set; }

    /// <summary>Draws in world pixels, so the sprite batch needs the camera's view.</summary>
    /// <param name="frame">The match's frame, which the pivot test is timed by.</param>
    /// <param name="tint">Multiplies the sprite's colours, so white leaves them as they are.</param>
    public void Draw(SpriteBatch spriteBatch, in Character character, GameConfig config, int frame, bool isOnLeft, Color tint)
    {
        int tremor = DebugRenderer.Tremor(character, config);
        // Characters always face each other.
        var placement = new PuppetPlacement(
            (Vector2)character.Position + new Vector2(tremor, tremor), (float)config.Character.Height, FacesRight: isOnLeft);
        PuppetPose pose = TestPivots ? TestPose(frame) : NextPose(character, config);

        puppet.Draw(spriteBatch, pose, placement, tint);
        if (TestPivots) puppet.DrawPivots(spriteBatch, pixel, pose, placement);
    }

    /// <summary>The pose for the current state, blended from whatever was showing when it was entered.</summary>
    private PuppetPose NextPose(in Character character, GameConfig config)
    {
        PuppetPose target = PoseFor(character, config);
        // The frame count also goes back when a state is entered again, as when hit twice.
        bool entered = character.State != _lastState || character.StateFrame < _lastStateFrame;
        if (_shown is not PuppetPose shown) _blendFrom = target;
        else if (entered) _blendFrom = shown;
        _lastState = character.State;
        _lastStateFrame = character.StateFrame;

        // Counted in the state's own frames, so drawing more or less often doesn't change the speed.
        float progress = Math.Min(1f, (character.StateFrame + 1f) / BlendFrames(character.State, config));
        PuppetPose pose = PuppetPose.Lerp(_blendFrom, target, EaseOut(progress));
        _shown = pose;
        return pose;
    }

    /// <summary>How many frames a state takes to blend in. 1 changes at once.</summary>
    private static int BlendFrames(CharacterState state, GameConfig config) => state switch
    {
        // Impacts should be sudden.
        CharacterState.Hitstun or CharacterState.GuardStun => 1,
        // Guarding works from its first frame, so it has to look like it quickly.
        CharacterState.Guard => 4,
        // Finished before the attack can hit, whatever the startup is.
        CharacterState.Attack => Math.Clamp(config.Attack.StartupFrames, 1, 4),
        CharacterState.Idle => 8,
        _ => 5,
    };

    private static PuppetPose PoseFor(in Character character, GameConfig config) => character.State switch
    {
        CharacterState.Idle => IdlePose(character.StateFrame),
        CharacterState.Attack => AttackPose(character, config.Attack),
        CharacterState.Guard => Guard,
        CharacterState.GuardStun => PuppetPose.Lerp(
            GuardImpact, Guard, MathHelper.SmoothStep(0f, 1f, (float)character.StateFrame / config.Guard.StunFrames)),
        _ => Neutral,
    };

    /// <summary>
    /// Breathing: the torso rises and leans back a little, then sinks. The head and arms follow
    /// slightly later, so it doesn't all move as one block.
    /// </summary>
    private static PuppetPose IdlePose(int stateFrame)
    {
        float torso = Breath(stateFrame);
        float head = Breath(stateFrame - 8);
        float arms = Breath(stateFrame - 14);
        return new PuppetPose(
            Torso: -2f * torso, Head: 3f * head, FrontArm: -6f * arms, BackArm: -5f * arms,
            TorsoShift: new Vector2(0f, -2f * torso));
    }

    /// <summary>1 when fully breathed in, -1 when fully out.</summary>
    private static float Breath(int frame) => MathF.Sin(frame * MathHelper.TwoPi / BreathFrames);

    /// <summary>
    /// Winds up over the startup and further while charging, is fully out on the first frame that
    /// can hit, and returns during recovery. Follows whatever lengths the settings have.
    /// </summary>
    private static PuppetPose AttackPose(in Character character, AttackConfig attack)
    {
        float charge = (float)CharacterStates.ChargeFraction(attack, character);
        if (character.StateFrame < attack.StartupFrames)
        {
            float progress = (character.StateFrame + 1f) / attack.StartupFrames;
            return PuppetPose.Lerp(Neutral, PuppetPose.Lerp(WindUp, ChargedWindUp, charge), EaseOut(progress));
        }

        PuppetPose strike = PuppetPose.Lerp(Strike, ChargedStrike, charge);
        if (CharacterStates.IsAttackActive(attack, character)) return strike;

        int recoveryStart = attack.StartupFrames + attack.ActiveFrames;
        int recoveryFrames = CharacterStates.AttackFrames(attack, character) - recoveryStart;
        float recovered = (character.StateFrame - recoveryStart + 1f) / recoveryFrames;
        float returned = MathHelper.Clamp((recovered - StrikeHold) / (1f - StrikeHold), 0f, 1f);
        return PuppetPose.Lerp(strike, Neutral, MathHelper.SmoothStep(0f, 1f, returned));
    }

    /// <summary>Starts fast and slows to a stop, from 0 to 1.</summary>
    private static float EaseOut(float progress) => 1f - (1f - progress) * (1f - progress);

    private static PuppetPose TestPose(int frame)
    {
        float swing = MathF.Sin(frame * MathHelper.TwoPi / 120f);
        return new PuppetPose(
            Torso: 10 * swing, Head: 15 * swing, FrontArm: -40 * swing, BackArm: 40 * swing, FrontLeg: 15 * swing, BackLeg: -15 * swing);
    }
}

using System;
using FixedMathSharp;

namespace skgo;

/// <summary>
/// A rudimentary opponent for playing and prototyping alone. It only reads the state and returns
/// the buttons to hold, like a person would, so the simulation can't tell the difference.
/// Uses its own seeded random numbers: the same seed and the same match give the same play.
/// </summary>
public sealed class SimpleAi
{
    /// <summary>How long an opponent must have charged before the AI notices, so it isn't superhuman.</summary>
    private const int ReactionFrames = 12;

    /// <summary>The most frames the AI can be off by in the timing challenge.</summary>
    private const int TimingError = 7;

    private uint _random;

    // The current plan: buttons to hold, for how many more frames. Every plan ends with one
    // frame of nothing held, so the next one counts as a new press.
    private Buttons _hold;
    private int _framesLeft;
    /// <summary>Frames left of a dash's press, release, press; 0 when not dashing.</summary>
    private int _dashFramesLeft;
    private Buttons _dashDirection;

    /// <param name="seed">Any number but 0.</param>
    public SimpleAi(uint seed = 12345) => _random = seed == 0 ? 1 : seed;

    /// <summary>The buttons to hold for the next step. Call once per step.</summary>
    public Buttons NextInput(GameConfig config, in GameState state, in Character self, in Character opponent)
    {
        if (state.Result != RoundResult.None)
        {
            Plan(Buttons.None, 0);
            return Buttons.None;
        }

        if (self.State == CharacterState.GrappleTiming)
            return NextTimingInput(config, state, self);
        if (self.State is CharacterState.Grappling or CharacterState.Grappled)
            return NextGrappleInput(config, self);

        // Guard is the answer to a charged attack. Decided once per charge, and sometimes missed.
        if (CharacterStates.IsCharging(config.Attack, opponent)
            && opponent.AttackCharge == ReactionFrames && Chance(70))
            Plan(Buttons.Guard, config.Attack.MaxChargeFrames);

        if (_dashFramesLeft > 0)
        {
            _dashFramesLeft--;
            return _dashFramesLeft == 1 ? Buttons.None : _dashDirection;
        }
        if (_framesLeft > 0)
        {
            _framesLeft--;
            return _hold;
        }

        Choose(config, self, opponent);
        return Buttons.None;
    }

    /// <summary>Waits a moment, then presses its choice and sticks with it. There is nothing to do while grappled.</summary>
    private Buttons NextGrappleInput(GameConfig config, in Character self)
    {
        if (self.State == CharacterState.Grappled)
        {
            Plan(Buttons.None, 0);
            return Buttons.None;
        }

        if (self.StateFrame == 0)
        {
            int roll = Range(1, 100);
            Buttons choice = roll <= 50 ? Buttons.Toward : roll <= 75 ? Buttons.Away : Buttons.Grab;
            Plan(choice, Math.Min(Range(10, 40), config.Grab.GrappleFrames - 1));
        }
        if (_framesLeft <= 0) return _hold;
        _framesLeft--;
        return Buttons.None;
    }

    /// <summary>Aims for the middle of the zone, but presses up to a few frames early or late.</summary>
    private Buttons NextTimingInput(GameConfig config, in GameState state, in Character self)
    {
        if (self.StateFrame == 0)
        {
            (Fixed64 start, Fixed64 width) = GrappleTiming.Zone(config, state);
            Fixed64 middle = start + width / (Fixed64)2;
            int best = 1;
            for (int frame = 1; frame <= config.Timing.SweepFrames; frame++)
            {
                if (FixedMath.Abs(GrappleTiming.PointAt(config.Timing, frame) - middle)
                    < FixedMath.Abs(GrappleTiming.PointAt(config.Timing, best) - middle)) best = frame;
            }
            // A press made now takes effect on the next frame.
            Plan(Buttons.Attack, Math.Max(0, best + Range(-TimingError, TimingError) - 1));
        }
        if (_framesLeft <= 0) return _hold;
        _framesLeft--;
        return Buttons.None;
    }

    private void Choose(GameConfig config, in Character self, in Character opponent)
    {
        Fixed64 gap = FixedMath.Abs(opponent.Position.X - self.Position.X) - config.Character.Width;
        int roll = Range(1, 100);

        if (gap > config.Attack.Reach)
        {
            if (roll <= 60) Plan(Buttons.Toward, Range(15, 35));
            else if (roll <= 75) PlanDash(Buttons.Toward);
            else if (roll <= 85) Plan(Buttons.None, Range(5, 25));
            else if (roll <= 93) Plan(Buttons.Away, Range(15, 25));
            else Plan(Buttons.Guard, Range(15, 30));
            return;
        }

        bool opponentRecovering = CharacterStates.IsDashRecovering(config.Dash, opponent)
            || (opponent.State == CharacterState.Attack && CharacterStates.CanBeGrabbed(config.Attack, opponent));
        if (opponentRecovering && roll <= 70)
        {
            Plan(Buttons.Attack, 2);
            return;
        }

        if (roll <= 25) Plan(Buttons.Attack, 2);
        else if (roll <= 35) Plan(Buttons.Attack, config.Attack.StartupFrames + Range(10, 45));
        else if (roll <= 55) Plan(Buttons.Guard, Range(15, 35));
        else if (roll <= 60) Plan(Buttons.Away, Range(15, 25));
        else if (roll <= 65) PlanDash(Buttons.Away);
        else if (roll <= 70) Plan(Buttons.None, Range(5, 15));
        else if (gap <= config.Grab.Reach) Plan(Buttons.Grab, 2);
        else Plan(Buttons.Toward, Range(5, 15)); // Close in for a grab.
    }

    private void Plan(Buttons hold, int frames)
    {
        _hold = hold;
        _framesLeft = frames;
        _dashFramesLeft = 0;
    }

    private void PlanDash(Buttons direction)
    {
        Plan(Buttons.None, 0);
        _dashDirection = direction;
        _dashFramesLeft = 3;
    }

    private bool Chance(int percent) => Range(1, 100) <= percent;

    /// <summary>A random whole number from min to max, including both.</summary>
    private int Range(int min, int max)
    {
        // xorshift32
        _random ^= _random << 13;
        _random ^= _random >> 17;
        _random ^= _random << 5;
        return min + (int)(_random % (uint)(max - min + 1));
    }
}

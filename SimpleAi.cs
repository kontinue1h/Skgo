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

    /// <summary>How often it takes a punish there is enough time for. Out of 100.</summary>
    private const int PunishChance = 85;

    /// <summary>The most it will expect an attack, so that guarding is never certain. Out of 100.</summary>
    private const int MaxExpectAttack = 80;

    /// <summary>
    /// Scales how often it chooses to guard, for every reason: expecting an attack, seeing a
    /// charge, or coming out of a hit. Out of 100; lower guards less.
    /// </summary>
    private const int GuardScale = 25;

    /// <summary>How close to its choice locking in a grapple it makes a late change of choice.</summary>
    private const int LateChoiceFrames = 8;

    private uint _random;

    /// <summary>How likely it thinks an attack is, from what the opponent has been doing. Out of 100.</summary>
    private int _expectAttack;
    private int _fadeFrames;

    // The current plan: buttons to hold, for how many more frames. Every plan ends with one
    // frame of nothing held, so the next one counts as a new press.
    private Buttons _hold;
    private int _framesLeft;
    /// <summary>Frames left of a dash's press, release, press; 0 when not dashing.</summary>
    private int _dashFramesLeft;
    private Buttons _dashDirection;
    /// <summary>Walking in from a distance, which stops on reaching attack range.</summary>
    private bool _isApproaching;
    /// <summary>What it will switch to at the last moment in a grapple, or None.</summary>
    private Buttons _lateChoice;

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
        if (self.State == CharacterState.Grappling)
            return NextGrappleInput(config, self);
        if (self.State == CharacterState.Grappled)
            return NextBraceInput(config, self, opponent);

        WatchForAttacks(opponent);

        Buttons punish = TryPunish(config, self, opponent);
        if (punish != Buttons.None) return punish;

        // Sometimes comes out of a hit guarding, in case another follows.
        if (self.State == CharacterState.Hitstun && self.StateFrame == 0)
            Plan(ChanceToGuard(75) ? Buttons.Guard : Buttons.None, config.Attack.HitstunFrames + Range(5, 20));

        // Guard is the answer to a charged attack. Decided once per charge, and often missed.
        if (CharacterStates.IsCharging(config.Attack, opponent)
            && opponent.AttackCharge == ReactionFrames && ChanceToGuard(85))
            Plan(Buttons.Guard, config.Attack.MaxChargeFrames);

        if (_dashFramesLeft > 0)
        {
            _dashFramesLeft--;
            return _dashFramesLeft == 1 ? Buttons.None : _dashDirection;
        }
        if (_isApproaching && Gap(config, self, opponent) <= AttackRange(config)) _framesLeft = 0;
        if (_framesLeft > 0)
        {
            _framesLeft--;
            return _hold;
        }

        Choose(config, self, opponent);
        return Buttons.None;
    }

    /// <summary>
    /// Waits a moment, then presses its choice. Half the time it plans another for just before
    /// the choice locks.
    /// </summary>
    private Buttons NextGrappleInput(GameConfig config, in Character self)
    {
        int framesUntilLocked = config.Grab.LastChoiceFrame - self.StateFrame;
        if (self.StateFrame == 0)
        {
            Plan(RandomChoice(), Math.Min(Range(10, 40), config.Grab.LastChoiceFrame - 1));
            _lateChoice = Chance(50) ? RandomChoice() : Buttons.None;
        }
        if (_lateChoice != Buttons.None && framesUntilLocked <= LateChoiceFrames)
        {
            // Let go for a frame first, so it counts as a new press.
            if (framesUntilLocked == LateChoiceFrames) return Buttons.None;
            return _lateChoice;
        }
        if (_framesLeft <= 0) return _hold;
        _framesLeft--;
        return Buttons.None;
    }

    /// <summary>Braces once, usually for the choice it can see and otherwise at random.</summary>
    private Buttons NextBraceInput(GameConfig config, in Character self, in Character grappler)
    {
        if (self.StateFrame == 0)
            Plan(Buttons.None, Math.Min(Range(25, 55), config.Grab.GrappleFrames - 1));
        if (_framesLeft > 0)
        {
            _framesLeft--;
            return Buttons.None;
        }
        if (_hold == Buttons.None)
        {
            _hold = !Chance(60) ? RandomChoice() : grappler.GrappleChoice switch
            {
                GrappleChoice.Push => Buttons.Toward,
                GrappleChoice.Swap => Buttons.Away,
                GrappleChoice.Pin => Buttons.Grab,
                _ => RandomChoice(),
            };
        }
        return _hold;
    }

    private Buttons RandomChoice()
    {
        int roll = Range(1, 100);
        return roll <= 50 ? Buttons.Toward : roll <= 75 ? Buttons.Away : Buttons.Grab;
    }

    /// <summary>Aims for the middle of the zone, but presses up to a few frames early or late.</summary>
    private Buttons NextTimingInput(GameConfig config, in GameState state, in Character self)
    {
        if (self.StateFrame == 0)
        {
            var timing = new GrappleTiming(config, state);
            Fixed64 middle = (timing.ZoneStart + timing.ZoneEnd) / (Fixed64)2;
            int best = 1;
            for (int frame = 1; frame <= timing.SweepFrames; frame++)
            {
                if (FixedMath.Abs(GrappleTiming.PointAt(frame, timing.SweepFrames) - middle)
                    < FixedMath.Abs(GrappleTiming.PointAt(best, timing.SweepFrames) - middle)) best = frame;
            }
            // A press made now takes effect on the next frame.
            Plan(Buttons.Attack, Math.Max(0, best + Range(-TimingError, TimingError) - 1));
        }
        if (_framesLeft <= 0) return _hold;
        _framesLeft--;
        return Buttons.None;
    }

    /// <summary>
    /// Hits back on the first free frame after blocking, or when the opponent misses nearby.
    /// Returns None if there is nothing to punish, or the chance was missed.
    /// </summary>
    private Buttons TryPunish(GameConfig config, in Character self, in Character opponent)
    {
        if (opponent.State != CharacterState.Attack || !CharacterStates.CanBeGrabbed(config.Attack, opponent))
            return Buttons.None;

        bool blocked = self.State == CharacterState.GuardStun;
        if (blocked)
        {
            // Presses before the stun ends are lost, so wait for the exact frame.
            if (self.StateFrame != config.Guard.StunFrames - 1) return Buttons.None;
        }
        else
        {
            bool isFree = self.State is CharacterState.Idle or CharacterState.Walk or CharacterState.Guard;
            bool justNoticed = opponent.StateFrame == Math.Max(ReactionFrames, config.Attack.StartupFrames + config.Attack.ActiveFrames);
            if (!isFree || !justNoticed || (self.Input & Buttons.Attack) != 0) return Buttons.None;
        }

        Fixed64 gap = Gap(config, self, opponent);
        if (gap > AttackRange(config)) return Buttons.None;

        // Frames to spare if the attack starts now and lands on its first active frame.
        int spare = CharacterStates.AttackFrames(config.Attack, opponent) - opponent.StateFrame - config.Attack.StartupFrames - 2;
        // Without enough time it is only a guess that they will attack again rather than guard.
        if (!Chance(spare >= 0 ? PunishChance : _expectAttack)) return Buttons.None;

        int extraForGrab = config.Grab.StartupFrames - config.Attack.StartupFrames;
        if (spare >= extraForGrab && gap <= config.Grab.Reach && Chance(50)) return PlanNow(Buttons.Grab, 2);
        // Charge for as long as is safe, leaving time for the lunge to connect.
        int charge = Math.Min(spare - config.Attack.ActiveFrames, config.Attack.MaxChargeFrames);
        return PlanNow(Buttons.Attack, charge > 0 ? config.Attack.StartupFrames + charge : 2);
    }

    private void Choose(GameConfig config, in Character self, in Character opponent)
    {
        Fixed64 gap = Gap(config, self, opponent);
        int roll = Range(1, 100);

        if (gap > AttackRange(config))
        {
            if (roll <= 60)
            {
                Plan(Buttons.Toward, Range(15, 35));
                _isApproaching = true;
            }
            else if (roll <= 75) PlanDash(Buttons.Toward);
            else if (roll <= 85) Plan(Buttons.None, Range(5, 25));
            else if (roll <= 93) Plan(Buttons.Away, Range(15, 25));
            else Plan(Buttons.Guard, Range(15, 30));
            return;
        }

        if (CharacterStates.IsDashRecovering(config.Dash, opponent) && roll <= 70)
        {
            Plan(Buttons.Attack, 2);
            return;
        }

        // The more the opponent has been attacking, the more it waits to block and punish.
        if (ChanceToGuard(Math.Max(25, _expectAttack)))
        {
            Plan(Buttons.Guard, Range(20, 45));
            return;
        }

        if (roll <= 30) Plan(Buttons.Attack, 2);
        else if (roll <= 42) Plan(Buttons.Attack, config.Attack.StartupFrames + Range(10, 45));
        else if (roll <= 48) Plan(Buttons.Away, Range(15, 25));
        else if (roll <= 54) PlanDash(Buttons.Away);
        else if (roll <= 60) Plan(Buttons.None, Range(5, 15));
        else if (gap <= config.Grab.Reach) Plan(Buttons.Grab, 2);
        else Plan(Buttons.Toward, Range(5, 15)); // Close in for a grab.
    }

    /// <summary>Remembers how much the opponent attacks. Rises with each attack and fades over time.</summary>
    private void WatchForAttacks(in Character opponent)
    {
        if (opponent.State == CharacterState.Attack && opponent.StateFrame == 0)
            _expectAttack = Math.Min(MaxExpectAttack, _expectAttack + 20);
        else if (_expectAttack > 0 && ++_fadeFrames >= 10)
        {
            _expectAttack--;
            _fadeFrames = 0;
        }
    }

    /// <summary>The space between the two rectangles.</summary>
    private static Fixed64 Gap(GameConfig config, in Character self, in Character opponent) =>
        FixedMath.Abs(opponent.Position.X - self.Position.X) - config.Character.Width;

    /// <summary>The largest gap an uncharged attack can hit across, including its step forward.</summary>
    private static Fixed64 AttackRange(GameConfig config) => config.Attack.Reach + config.Attack.Lunge;

    /// <summary>Starts a plan on this frame, dropping whatever was planned.</summary>
    private Buttons PlanNow(Buttons hold, int frames)
    {
        Plan(hold, frames - 1);
        return hold;
    }

    private void Plan(Buttons hold, int frames)
    {
        _hold = hold;
        _framesLeft = frames;
        _isApproaching = false;
        _dashFramesLeft = 0;
    }

    private void PlanDash(Buttons direction)
    {
        Plan(Buttons.None, 0);
        _dashDirection = direction;
        _dashFramesLeft = 3;
    }

    private bool ChanceToGuard(int percent) => Chance(percent * GuardScale / 100);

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

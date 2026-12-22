using System;
using FixedMathSharp;
using skgo.Mathematics;

namespace skgo;

/// <summary>The game rules. Pure and deterministic: fixed-point only, no clock, devices or stored state.</summary>
public static class Simulation
{
    public static GameState CreateInitialState(GameConfig config) => StartRound(config, default);

    /// <summary>Everything is reset except what lasts for the whole match.</summary>
    private static GameState StartRound(GameConfig config, in GameState previous)
    {
        Fixed64 offset = config.Round.StartDistance * FixedMathUtil.Half;
        return new GameState
        {
            Frame = previous.Frame,
            P1Wins = previous.P1Wins,
            P2Wins = previous.P2Wins,
            P1 = new Character { Position = new FixVector2(-offset, Fixed64.Zero) },
            P2 = new Character { Position = new FixVector2(offset, Fixed64.Zero) },
        };
    }

    /// <summary>Returns the state one frame after <paramref name="state"/>, which is left unchanged.</summary>
    public static GameState Step(GameConfig config, in GameState state, Buttons input1, Buttons input2)
    {
        GameState next = state;
        next.Frame++;

        bool roundOver = next.Result != RoundResult.None;
        if (roundOver)
        {
            if (next.PauseFrames > 0) next.PauseFrames--;
            // After the last round it stays like this until a new match is started from outside.
            if (next.PauseFrames == 0 && !IsMatchOver(config, next))
            {
                next = StartRound(config, next);
                // So a button held into the new round doesn't count as a new press.
                next.P1.Input = input1;
                next.P2.Input = input2;
                return next;
            }
            // Everything keeps moving, but the controls do nothing.
            input1 = Buttons.None;
            input2 = Buttons.None;
        }

        Buttons pressed1 = input1 & ~next.P1.Input;
        Buttons pressed2 = input2 & ~next.P2.Input;
        CharacterStates.Update(config, ref next.P1, input1);
        CharacterStates.Update(config, ref next.P2, input2);
        Move(config, ref next.P1, ref next.P2);
        RoundResult pin = UpdateGrapple(config, ref next, pressed1, pressed2);
        ResolveAttacks(config, ref next.P1, ref next.P2);
        ResolveGrabs(config, ref next.P1, ref next.P2);

        if (roundOver) return next; // The result is already decided, whatever happens now.

        next.Result = pin != RoundResult.None ? pin : CheckRingOut(config.Arena, next);
        if (next.Result != RoundResult.None)
            next.PauseFrames = config.Round.EndPauseFrames;
        // A draw counts for nobody.
        if (next.Result == RoundResult.P1Wins) next.P1Wins++;
        if (next.Result == RoundResult.P2Wins) next.P2Wins++;
        return next;
    }

    /// <summary>
    /// Whether someone has won enough rounds, from the frame they win the last one. The winner of
    /// that round, in <see cref="GameState.Result"/>, is the winner of the match.
    /// </summary>
    public static bool IsMatchOver(GameConfig config, in GameState state) =>
        config.Round.WinsNeeded > 0
        && (state.P1Wins >= config.Round.WinsNeeded || state.P2Wins >= config.Round.WinsNeeded);

    /// <summary>Which side P1 is on. Always worked out from the positions, so it can't go out of date.</summary>
    public static bool IsP1OnLeft(in Character p1, in Character p2) => p1.Position.X <= p2.Position.X;

    /// <summary>
    /// Returns the state with the characters' X positions exchanged. Does nothing between rounds.
    /// </summary>
    public static GameState SwapSides(in GameState state)
    {
        if (state.Result != RoundResult.None) return state;

        GameState next = state;
        ExchangePositions(ref next.P1, ref next.P2);
        return next;
    }

    /// <remarks>
    /// Toward and away also trade places on screen, so the directions already recorded are
    /// flipped to match. Otherwise a key held through the swap would count as a new press, and
    /// presses of two different keys could make a double tap.
    /// </remarks>
    private static void ExchangePositions(ref Character a, ref Character b)
    {
        Fixed64 aX = a.Position.X;
        a.Position = new FixVector2(b.Position.X, a.Position.Y);
        b.Position = new FixVector2(aX, b.Position.Y);
        FlipDirections(ref a);
        FlipDirections(ref b);
    }

    /// <summary>A round won by a pin rather than a ring-out: it ends with the grapple still on.</summary>
    public static bool IsPin(in GameState state) =>
        state.Result != RoundResult.None
        && (state.P1.State == CharacterState.GrappleTiming || state.P2.State == CharacterState.GrappleTiming);

    private static void FlipDirections(ref Character c)
    {
        c.Input = Flip(c.Input);
        c.TapDirection = Flip(c.TapDirection);
    }

    private static Buttons Flip(Buttons input)
    {
        Buttons flipped = input & ~(Buttons.Toward | Buttons.Away);
        if ((input & Buttons.Toward) != 0) flipped |= Buttons.Away;
        if ((input & Buttons.Away) != 0) flipped |= Buttons.Toward;
        return flipped;
    }

    /// <summary>
    /// Both attacks are checked before either hit is applied, so neither player gets priority
    /// and attacks can trade.
    /// </summary>
    private static void ResolveAttacks(GameConfig config, ref Character p1, ref Character p2)
    {
        bool p1Hits = AttackLands(config, p1, p2);
        bool p2Hits = AttackLands(config, p2, p1);
        // Read before applying hits: being hit clears the target's own charge.
        Fixed64 p1Distance = AttackKnockback(config.Attack, p1);
        Fixed64 p2Distance = AttackKnockback(config.Attack, p2);
        if (p1Hits) p1.AttackHasLanded = true;
        if (p2Hits) p2.AttackHasLanded = true;
        if (p1Hits) ApplyHit(config, config.Weight.P1, config.Weight.P2, ref p2, p1Distance);
        if (p2Hits) ApplyHit(config, config.Weight.P2, config.Weight.P1, ref p1, p2Distance);
    }

    /// <summary>An attack reaches forward from the front of the attacker's rectangle.</summary>
    private static bool AttackLands(GameConfig config, in Character attacker, in Character target)
    {
        if (attacker.AttackHasLanded || !CharacterStates.IsAttackActive(config.Attack, attacker)) return false;
        return InReach(config, attacker, target, config.Attack.Reach);
    }

    /// <summary>Rises evenly from Knockback for a tap to ChargedKnockback at full charge.</summary>
    private static Fixed64 AttackKnockback(AttackConfig attack, in Character attacker) =>
        CharacterStates.ByCharge(attack, attacker, attack.Knockback, attack.ChargedKnockback);

    private static void ApplyHit(
        GameConfig config, Fixed64 attackerWeight, Fixed64 targetWeight, ref Character target, Fixed64 distance)
    {
        if (CharacterStates.IsGuarding(target))
        {
            CharacterStates.Enter(ref target, CharacterState.GuardStun);
            return;
        }
        KnockBack(config.Weight, attackerWeight, targetWeight, ref target, distance, config.Attack.KnockbackGain);
    }

    /// <summary>
    /// The attacker's weight strengthens both the distance and the gain. The target's weight
    /// shortens the whole slide, including what they have built up.
    /// </summary>
    private static void KnockBack(
        WeightConfig weight, Fixed64 attackerWeight, Fixed64 targetWeight,
        ref Character target, Fixed64 distance, Fixed64 gain)
    {
        Fixed64 power = weight.PowerFactor(attackerWeight);
        CharacterStates.Enter(ref target, CharacterState.Hitstun);
        target.HitDistance = (distance * power + target.Knockback) * weight.KnockbackTakenFactor(targetWeight);
        target.Knockback += gain * power;
    }

    /// <summary>Whether something reaching forward from the front of a character touches the other.</summary>
    private static bool InReach(GameConfig config, in Character from, in Character to, Fixed64 reach) =>
        FixedMath.Abs(to.Position.X - from.Position.X) - config.Character.Width <= reach;

    /// <summary>A grab that connects starts a grapple. If both connect at once, neither does.</summary>
    private static void ResolveGrabs(GameConfig config, ref Character p1, ref Character p2)
    {
        bool p1Grabs = GrabLands(config, p1, p2);
        bool p2Grabs = GrabLands(config, p2, p1);
        if (p1Grabs && p2Grabs)
        {
            BreakApart(ref p1, ref p2);
        }
        else if (p1Grabs) StartGrapple(config, ref p1, ref p2);
        else if (p2Grabs) StartGrapple(config, ref p2, ref p1);
    }

    /// <summary>A grab connects within its reach. A dash toward the opponent connects by touching them.</summary>
    private static bool GrabLands(GameConfig config, in Character grabber, in Character target)
    {
        if (!CharacterStates.CanBeGrabbed(config.Attack, target)) return false;
        if (CharacterStates.IsGrabActive(config.Grab, grabber))
            return InReach(config, grabber, target, config.Grab.Reach);
        return config.Dash.StartsGrapple
            && grabber.State == CharacterState.DashToward
            && CharacterStates.IsDashMoving(config.Dash, grabber)
            && InReach(config, grabber, target, Fixed64.Zero);
    }

    /// <summary>Pulls the target in until they touch the grabber, and holds both there.</summary>
    private static void StartGrapple(GameConfig config, ref Character grabber, ref Character target)
    {
        CharacterStates.Enter(ref grabber, CharacterState.Grappling);
        CharacterStates.Enter(ref target, CharacterState.Grappled);
        Fixed64 width = config.Character.Width;
        bool targetOnRight = target.Position.X >= grabber.Position.X;
        target.Position = new FixVector2(
            grabber.Position.X + (targetOnRight ? width : -width), target.Position.Y);
    }

    /// <summary>Returns the winner if the grapple ended the round, otherwise None.</summary>
    private static RoundResult UpdateGrapple(GameConfig config, ref GameState state, Buttons pressed1, Buttons pressed2)
    {
        bool isP1 = CharacterStates.IsGrappler(state.P1);
        if (!isP1 && !CharacterStates.IsGrappler(state.P2)) return RoundResult.None;

        ref Character grappler = ref isP1 ? ref state.P1 : ref state.P2;
        ref Character target = ref isP1 ? ref state.P2 : ref state.P1;
        Buttons pressed = isP1 ? pressed1 : pressed2;

        if (grappler.State == CharacterState.Grappling)
        {
            ShiftAfterFailure(config.Grab, ref grappler, ref target);
            // After the round, the grapple just holds. A choice made earlier must not be carried out.
            if (state.Result != RoundResult.None) return RoundResult.None;
            if (config.Timing.Bracing) target.GrappleChoice = ReadChoice(target.GrappleChoice, isP1 ? pressed2 : pressed1);
            Decide(config.Grab, ref grappler, ref target, pressed);
            return RoundResult.None;
        }

        switch (AttemptTiming(config, state, ref grappler, pressed))
        {
            case Attempt.Failed:
                FailGrapple(config.Grab, ref grappler, ref target);
                return RoundResult.None;
            case Attempt.Succeeded when grappler.GrappleChoice == GrappleChoice.Pin:
                return isP1 ? RoundResult.P1Wins : RoundResult.P2Wins; // Both stay in the grapple while the result is shown.
            case Attempt.Succeeded:
                (Fixed64 grapplerWeight, Fixed64 targetWeight) =
                    isP1 ? (config.Weight.P1, config.Weight.P2) : (config.Weight.P2, config.Weight.P1);
                PushOrSwap(config, grapplerWeight, targetWeight, ref grappler, ref target);
                return RoundResult.None;
            default:
                return RoundResult.None;
        }
    }

    /// <summary>
    /// The grappling player's decision: toward for push, away for swap, grab for pin. It can be
    /// changed until the time is up, and then has to be carried out in the timing challenge.
    /// </summary>
    private static void Decide(GrabConfig grab, ref Character grappler, ref Character target, Buttons pressed)
    {
        // Locks even with nothing chosen. Otherwise waiting would be a way to avoid being read.
        GrappleChoice choice = grappler.StateFrame <= grab.LastChoiceFrame
            ? ReadChoice(grappler.GrappleChoice, pressed)
            : grappler.GrappleChoice;
        grappler.GrappleChoice = choice;
        if (grappler.StateFrame < grab.GrappleFrames) return;

        if (choice == GrappleChoice.None)
        {
            FailGrapple(grab, ref grappler, ref target);
            return;
        }
        int reversals = grappler.GrappleReversals;
        CharacterStates.Enter(ref grappler, CharacterState.GrappleTiming);
        grappler.GrappleChoice = choice;
        grappler.GrappleReversals = reversals;
    }

    /// <summary>
    /// The choice after this frame's input. Only new presses count, because toward is often still
    /// held from walking in. Pressing two choices at once changes nothing.
    /// </summary>
    private static GrappleChoice ReadChoice(GrappleChoice current, Buttons pressed) =>
        (pressed & (Buttons.Toward | Buttons.Away | Buttons.Grab)) switch
        {
            Buttons.Toward => GrappleChoice.Push,
            Buttons.Away => GrappleChoice.Swap,
            Buttons.Grab => GrappleChoice.Pin,
            _ => current,
        };

    private enum Attempt { Running, Succeeded, Failed }

    /// <summary>
    /// A new press of attack stops the point, once. The stopped point is shown for a moment
    /// before the result. Never stopping it is a failure.
    /// </summary>
    private static Attempt AttemptTiming(GameConfig config, in GameState state, ref Character grappler, Buttons pressed)
    {
        if (grappler.TimingStopFrame == 0)
        {
            if ((pressed & (Buttons.Attack | Buttons.Grab)) == 0)
                return grappler.StateFrame >= new GrappleTiming(config, state).TotalFrames ? Attempt.Failed : Attempt.Running;
            grappler.TimingStopFrame = grappler.StateFrame;
        }
        if (grappler.StateFrame < grappler.TimingStopFrame + config.Timing.StopFrames) return Attempt.Running;

        return new GrappleTiming(config, state).IsInZone ? Attempt.Succeeded : Attempt.Failed;
    }

    private static void PushOrSwap(
        GameConfig config, Fixed64 grapplerWeight, Fixed64 targetWeight, ref Character grappler, ref Character target)
    {
        if (grappler.GrappleChoice == GrappleChoice.Swap)
        {
            ExchangePositions(ref grappler, ref target);
            BreakApart(ref grappler, ref target);
            return;
        }
        KnockBack(config.Weight, grapplerWeight, targetWeight, ref target, config.Grab.PushDistance, config.Grab.KnockbackGain);
        CharacterStates.Enter(ref grappler, CharacterState.PushFollow);
    }

    /// <summary>
    /// The grapple stays in place, but the target becomes the grappling player with a full turn
    /// to choose. For making no choice, or failing the timing challenge.
    /// </summary>
    private static void FailGrapple(GrabConfig grab, ref Character grappler, ref Character target)
    {
        if (grappler.GrappleReversals >= grab.MaxReversals)
        {
            BreakApart(ref grappler, ref target);
            return;
        }
        int reversals = grappler.GrappleReversals + 1;
        CharacterStates.Enter(ref grappler, CharacterState.Grappled);
        CharacterStates.Enter(ref target, CharacterState.Grappling);
        target.GrappleReversals = reversals;
    }

    /// <summary>
    /// Prototype: after a reversal, slides both characters toward the side of the one who failed.
    /// Unlike shoving, it doesn't stop at the arena's edge, so it can ring them out.
    /// </summary>
    private static void ShiftAfterFailure(GrabConfig grab, ref Character grappler, ref Character failed)
    {
        if (!grab.FailShifts || grappler.GrappleReversals == 0 || grappler.StateFrame > grab.FailShiftFrames) return;

        Fixed64 step = grab.FailShiftDistance / (Fixed64)grab.FailShiftFrames;
        if (failed.Position.X < grappler.Position.X) step = -step;
        MoveX(ref grappler, step);
        MoveX(ref failed, step);
    }

    private static void BreakApart(ref Character a, ref Character b)
    {
        CharacterStates.Enter(ref a, CharacterState.GrappleBreak);
        CharacterStates.Enter(ref b, CharacterState.GrappleBreak);
    }

    /// <summary>A character is out once their centre is past an edge. Both out on the same frame is a draw.</summary>
    private static RoundResult CheckRingOut(ArenaConfig arena, in GameState state)
    {
        bool p1Out = IsOut(arena, state.P1);
        bool p2Out = IsOut(arena, state.P2);
        if (p1Out && p2Out) return RoundResult.Draw;
        if (p1Out) return RoundResult.P2Wins;
        return p2Out ? RoundResult.P1Wins : RoundResult.None;
    }

    private static bool IsOut(ArenaConfig arena, in Character character) =>
        character.Position.X < arena.Left || character.Position.X > arena.Right;

    private static void Move(GameConfig config, ref Character p1, ref Character p2)
    {
        // Sides are taken before moving, so characters can't pass through each other at any speed.
        bool p1OnLeft = IsP1OnLeft(p1, p2);
        ref Character left = ref p1OnLeft ? ref p1 : ref p2;
        ref Character right = ref p1OnLeft ? ref p2 : ref p1;
        Fixed64 leftMove = CharacterStates.MoveToward(config, p1OnLeft ? config.Weight.P1 : config.Weight.P2, left);
        Fixed64 rightMove = CharacterStates.MoveToward(config, p1OnLeft ? config.Weight.P2 : config.Weight.P1, right);

        MoveX(ref left, LimitRetreat(left, leftMove, RoomLeft(config.Arena, left)));
        MoveX(ref right, -LimitRetreat(right, rightMove, RoomRight(config.Arena, right)));

        PushApart(config, ref left, ref right);
    }

    /// <summary>
    /// If the characters' rectangles overlap, pushes both back equally until they only touch.
    /// Pushing never causes a ring-out: at an edge, the other character takes the rest of the push.
    /// </summary>
    /// <remarks>Only X is checked: everyone stands on the floor, so rectangles always overlap in Y.</remarks>
    private static void PushApart(GameConfig config, ref Character left, ref Character right)
    {
        Fixed64 overlap = config.Character.Width - (right.Position.X - left.Position.X);
        if (overlap <= Fixed64.Zero) return;

        // Someone being knocked back can't be shoved, or it would carry them further than the hit
        // did, even out of the arena. The other gives way instead.
        bool leftFixed = left.State == CharacterState.Hitstun;
        bool rightFixed = right.State == CharacterState.Hitstun;
        Fixed64 leftPush = leftFixed == rightFixed ? overlap * FixedMathUtil.Half
            : leftFixed ? Fixed64.Zero
            : overlap;
        Fixed64 rightPush = overlap - leftPush;
        Fixed64 leftRoom = RoomLeft(config.Arena, left);
        Fixed64 rightRoom = RoomRight(config.Arena, right);
        if (leftPush > leftRoom)
        {
            leftPush = leftRoom;
            rightPush = overlap - leftPush;
        }
        else if (rightPush > rightRoom)
        {
            rightPush = rightRoom;
            leftPush = overlap - rightPush;
        }

        MoveX(ref left, -leftPush);
        MoveX(ref right, rightPush);
    }

    /// <summary>Stops a character backing off the arena, unless they are being knocked back.</summary>
    private static Fixed64 LimitRetreat(in Character c, Fixed64 move, Fixed64 room) =>
        c.State == CharacterState.Hitstun ? move : FixedMath.Max(move, -room);

    private static void MoveX(ref Character character, Fixed64 distance) =>
        character.Position += FixVector2.UnitX * distance;

    /// <summary>Distance to the left edge; 0 if already past it, so nobody is pulled back in.</summary>
    private static Fixed64 RoomLeft(ArenaConfig arena, in Character character) =>
        FixedMath.Max(character.Position.X - arena.Left, Fixed64.Zero);

    /// <summary>Distance to the right edge; 0 if already past it, so nobody is pulled back in.</summary>
    private static Fixed64 RoomRight(ArenaConfig arena, in Character character) =>
        FixedMath.Max(arena.Right - character.Position.X, Fixed64.Zero);
}

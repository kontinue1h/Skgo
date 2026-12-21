using System;
using FixedMathSharp;
using skgo.Mathematics;

namespace skgo;

/// <summary>The game rules. Pure and deterministic: fixed-point only, no clock, devices or stored state.</summary>
public static class Simulation
{
    public static GameState CreateInitialState(GameConfig config) => StartRound(config, frame: 0);

    private static GameState StartRound(GameConfig config, int frame)
    {
        Fixed64 offset = config.Round.StartDistance * FixedMathUtil.Half;
        return new GameState
        {
            Frame = frame,
            P1 = new Character { Position = new FixVector2(-offset, Fixed64.Zero) },
            P2 = new Character { Position = new FixVector2(offset, Fixed64.Zero) },
        };
    }

    /// <summary>Returns the state one frame after <paramref name="state"/>, which is left unchanged.</summary>
    public static GameState Step(GameConfig config, in GameState state, Buttons input1, Buttons input2)
    {
        GameState next = state;
        next.Frame++;

        if (next.Result != RoundResult.None)
        {
            next.PauseFrames--;
            if (next.PauseFrames <= 0) next = StartRound(config, next.Frame);
            // Still track input, so a button held through the pause doesn't count as a new press.
            next.P1.Input = input1;
            next.P2.Input = input2;
            return next;
        }

        CharacterStates.Update(config, ref next.P1, input1);
        CharacterStates.Update(config, ref next.P2, input2);
        Move(config, ref next.P1, ref next.P2);
        UpdateGrapple(config, ref next.P1, ref next.P2);
        ResolveAttacks(config, ref next.P1, ref next.P2);
        ResolveGrabs(config, ref next.P1, ref next.P2);

        next.Result = CheckRingOut(config.Arena, next);
        if (next.Result != RoundResult.None)
            next.PauseFrames = config.Round.EndPauseFrames;
        return next;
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
        if (p1Hits) p1.AttackResult = CharacterStates.IsGuarding(p2) ? AttackResult.Guarded : AttackResult.Hit;
        if (p2Hits) p2.AttackResult = CharacterStates.IsGuarding(p1) ? AttackResult.Guarded : AttackResult.Hit;
        if (p1Hits) ApplyHit(config.Attack, ref p2, p1Distance);
        if (p2Hits) ApplyHit(config.Attack, ref p1, p2Distance);
    }

    /// <summary>An attack reaches forward from the front of the attacker's rectangle.</summary>
    private static bool AttackLands(GameConfig config, in Character attacker, in Character target)
    {
        if (attacker.AttackResult != AttackResult.None || !CharacterStates.IsAttackActive(config.Attack, attacker)) return false;
        return InReach(config, attacker, target, config.Attack.Reach);
    }

    /// <summary>Rises evenly from Knockback for a tap to ChargedKnockback at full charge.</summary>
    private static Fixed64 AttackKnockback(AttackConfig attack, in Character attacker) =>
        attack.Knockback
        + (attack.ChargedKnockback - attack.Knockback) * CharacterStates.ChargeFraction(attack, attacker);

    private static void ApplyHit(AttackConfig attack, ref Character target, Fixed64 distance)
    {
        if (CharacterStates.IsGuarding(target))
        {
            CharacterStates.Enter(ref target, CharacterState.GuardStun);
            return;
        }
        KnockBack(ref target, distance, attack.KnockbackGain);
    }

    private static void KnockBack(ref Character target, Fixed64 distance, Fixed64 gain)
    {
        CharacterStates.Enter(ref target, CharacterState.Hitstun);
        target.HitDistance = distance + target.Knockback;
        target.Knockback += gain;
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
            // Pushed apart just as if both had blocked an attack.
            CharacterStates.Enter(ref p1, CharacterState.GuardStun);
            CharacterStates.Enter(ref p2, CharacterState.GuardStun);
        }
        else if (p1Grabs) StartGrapple(config, ref p1, ref p2);
        else if (p2Grabs) StartGrapple(config, ref p2, ref p1);
    }

    private static bool GrabLands(GameConfig config, in Character grabber, in Character target) =>
        CharacterStates.IsGrabActive(config.Grab, grabber)
        && CharacterStates.CanBeGrabbed(config.Attack, target)
        && InReach(config, grabber, target, config.Grab.Reach);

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

    private static void UpdateGrapple(GameConfig config, ref Character p1, ref Character p2)
    {
        if (p1.State == CharacterState.Grappling) UpdateGrappleBetween(config, ref p1, ref p2);
        else if (p2.State == CharacterState.Grappling) UpdateGrappleBetween(config, ref p2, ref p1);
    }

    /// <remarks>
    /// TODO: placeholder for the grapple minigame. For now the grabber always throws the target
    /// after a fixed time. The minigame should decide the outcome here instead, from both
    /// characters' <see cref="Character.Input"/>.
    /// </remarks>
    private static void UpdateGrappleBetween(GameConfig config, ref Character grabber, ref Character target)
    {
        GrabConfig grab = config.Grab;
        if (grabber.StateFrame < grab.GrappleFrames) return;

        KnockBack(ref target, grab.ThrowDistance, grab.KnockbackGain);
        // The grabber goes through the grab's recovery, so a throw doesn't lead to a free hit.
        CharacterStates.Enter(ref grabber, CharacterState.Grab);
        grabber.StateFrame = grab.StartupFrames + grab.ActiveFrames;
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
        bool p1OnLeft = p1.Position.X <= p2.Position.X;
        ref Character left = ref p1OnLeft ? ref p1 : ref p2;
        ref Character right = ref p1OnLeft ? ref p2 : ref p1;

        MoveX(ref left, LimitRetreat(left, CharacterStates.MoveToward(config, left), RoomLeft(config.Arena, left)));
        MoveX(ref right, -LimitRetreat(right, CharacterStates.MoveToward(config, right), RoomRight(config.Arena, right)));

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

        Fixed64 leftPush = overlap * FixedMathUtil.Half;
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

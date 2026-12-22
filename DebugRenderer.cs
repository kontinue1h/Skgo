using System;
using FixedMathSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace skgo;

/// <summary>Pixel-by-pixel debug shapes drawn with a 1x1 texture.</summary>
public sealed class DebugRenderer
{
    /// <summary>How far a character shakes to each side when first hit or blocking.</summary>
    private const float TremorPixels = 5f;
    /// <summary>How far both characters shake to each side during a grapple.</summary>
    private const float GrappleTremorPixels = 2f;
    private const int TremorFramesPerSide = 2;

    private readonly Texture2D _pixel;

    public DebugRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    } 

    /// <summary>Draws the floor as a slab whose ends are the arena's edges.</summary>
    public void DrawArena(SpriteBatch spriteBatch, ArenaConfig arena, Color color)
    {
        spriteBatch.Draw(_pixel, new Rectangle((int)arena.Left, 0, (int)arena.Width, 40), color);
    }

    /// <summary>Draws the reach of an attack or grab while it can connect, or a bar that grows as an attack charges. Only its width matters to the simulation.</summary>
    public void DrawReach(SpriteBatch spriteBatch, in Character attacker, in Character opponent, GameConfig config)
    {
        bool isAttack = CharacterStates.IsAttackActive(config.Attack, attacker);
        bool isCharging = CharacterStates.IsCharging(config.Attack, attacker);
        if (!isAttack && !isCharging && !CharacterStates.IsGrabActive(config.Grab, attacker)) return;
        int reach = (int)(isCharging ? config.Attack.Reach * CharacterStates.ChargeFraction(config.Attack, attacker)
            : isAttack ? config.Attack.Reach
            : config.Grab.Reach);
        Color color = isCharging ? Color.Orange : isAttack ? Color.Yellow : Color.Magenta;
        int halfWidth = (int)(config.Character.Width / 2);
        int height = (int)config.Character.Height;
        int x = (int)attacker.Position.X;
        x = attacker.Position.X <= opponent.Position.X ? x + halfWidth : x - halfWidth - reach;
        spriteBatch.Draw(_pixel, new Rectangle(x, (int)attacker.Position.Y - height * 3 / 4, reach, height / 4), color);
    }

    /// <summary>
    /// The timing challenge: a bar with the zone in green and the point in white. Once stopped,
    /// the point turns yellow for a success or red for a failure.
    /// </summary>
    public void DrawTimingBar(SpriteBatch spriteBatch, GameConfig config, in GameState state, Rectangle bar)
    {
        var timing = new GrappleTiming(config, state);
        Color pointColor = !timing.IsStopped ? Color.White : timing.IsInZone ? Color.Yellow : Color.Red;

        var border = bar;
        border.Inflate(3, 3);
        spriteBatch.Draw(_pixel, border, Color.White);
        spriteBatch.Draw(_pixel, bar, Color.Black);
        int zoneStart = (int)MathF.Round((float)timing.ZoneStart * bar.Width);
        int zoneEnd = (int)MathF.Round((float)timing.ZoneEnd * bar.Width);
        spriteBatch.Draw(_pixel, new Rectangle(bar.X + zoneStart, bar.Y, zoneEnd - zoneStart, bar.Height), Color.Green);
        int x = bar.X + (int)MathF.Round((float)timing.Point * bar.Width);
        spriteBatch.Draw(_pixel, new Rectangle(x - 2, bar.Y - 8, 5, bar.Height + 16), pointColor);
    }

    /// <summary>
    /// A bar that fills and turns from yellow to red as a character's knockback value builds up.
    /// The scale is <see cref="GameConfig.KnockbackFraction"/>. A white line marks where pinning
    /// them becomes a fair attempt.
    /// </summary>
    /// <param name="fromRight">Fills from the right end instead of the left.</param>
    public void DrawKnockbackBar(
        SpriteBatch spriteBatch, GameConfig config, in Character character, Fixed64 weight, Rectangle bar, bool fromRight)
    {
        float fraction = MathHelper.Clamp((float)config.KnockbackFraction(character.Knockback, weight), 0f, 1f);

        var border = bar;
        border.Inflate(3, 3);
        spriteBatch.Draw(_pixel, border, Color.White);
        spriteBatch.Draw(_pixel, bar, Color.Black);
        int filled = (int)MathF.Round(fraction * bar.Width);
        int x = fromRight ? bar.Right - filled : bar.X;
        spriteBatch.Draw(_pixel, new Rectangle(x, bar.Y, filled, bar.Height), Color.Lerp(Color.Yellow, Color.Red, fraction));
        int threshold = (int)MathF.Round((float)config.Timing.PinThreshold * bar.Width);
        spriteBatch.Draw(_pixel, new Rectangle((fromRight ? bar.Right - threshold : bar.X + threshold) - 1, bar.Y, 3, bar.Height), Color.White);
    }

    /// <summary>
    /// Sideways offset in pixels that shakes a character. It fades out over hitstun and guard
    /// stun, and stays steady through a grapple. Drawing only: worked out from the state, and
    /// never fed back into it.
    /// </summary>
    public static int Tremor(in Character character, GameConfig config)
    {
        float pixels = character.State switch
        {
            CharacterState.Hitstun => TremorPixels * Remaining(character, config.Attack.HitstunFrames),
            CharacterState.GuardStun => TremorPixels * Remaining(character, config.Guard.StunFrames),
            CharacterState.Grappling or CharacterState.GrappleTiming or CharacterState.Grappled => GrappleTremorPixels,
            _ => 0f,
        };
        int side = character.StateFrame / TremorFramesPerSide % 2 == 0 ? 1 : -1;
        return side * (int)MathF.Ceiling(pixels);
    }

    /// <summary>How much of a state is left, from 1 when it starts to 0 when it ends.</summary>
    private static float Remaining(in Character character, int totalFrames) =>
        1f - (float)character.StateFrame / totalFrames;

    public void DrawCharacter(SpriteBatch spriteBatch,  in Character character, GameConfig gc, Color color, int tremor = 0, bool solid=false)
    { 

        //draw character shorter to represent they cannot be grabbed
        int attackingHeight = !CharacterStates.CanBeGrabbed(gc.Attack, character) ? (int)(gc.Character.Height/4) : 0;

        if(solid) DrawCharacterSolid(spriteBatch, character, gc, color, tremor);
        else
        {
            spriteBatch.Draw(_pixel, new Rectangle((int)(character.Position.X - (gc.Character.Width/2)) + tremor, (int)(character.Position.Y +attackingHeight)+tremor, (int)(gc.Character.Width), 1), color);
            spriteBatch.Draw(_pixel, new Rectangle((int)(character.Position.X - (gc.Character.Width/2)) + tremor, (int)(character.Position.Y - gc.Character.Height+attackingHeight)+tremor, (int)(gc.Character.Width), 1), color);
            spriteBatch.Draw(_pixel, new Rectangle((int)(character.Position.X - (gc.Character.Width/2)) + tremor, (int)(character.Position.Y - gc.Character.Height+attackingHeight)+tremor, 1, (int)(gc.Character.Height-attackingHeight)), color);
            spriteBatch.Draw(_pixel, new Rectangle((int)(character.Position.X + (gc.Character.Width/2)) + tremor, (int)(character.Position.Y - gc.Character.Height+attackingHeight)+tremor, 1, (int)(gc.Character.Height-attackingHeight)), color);
        }
        //Draw crosshair. It ignores the tremor, so it always marks the real position.
        spriteBatch.Draw(_pixel, new Rectangle((int)(character.Position.X - (gc.Character.Width/4)), (int)(character.Position.Y), (int)(gc.Character.Width/2), 1), Color.White);
        spriteBatch.Draw(_pixel, new Rectangle((int)(character.Position.X), (int)(character.Position.Y - gc.Character.Height/4), 1, (int)(gc.Character.Height/2)), Color.White);
        
    } 
    public void DrawCharacterSolid(SpriteBatch spriteBatch,  in Character character, GameConfig gc, Color color, int tremor = 0)
    { 
        //draw character shorter to represent they cannot be grabbed
        int attackingHeight = !CharacterStates.CanBeGrabbed(gc.Attack, character) ? (int)(gc.Character.Height/4) : 0;

        spriteBatch.Draw(_pixel, new Rectangle((int)(character.Position.X - (gc.Character.Width/2)) + tremor, (int)(character.Position.Y - gc.Character.Height+attackingHeight)+tremor, (int)(gc.Character.Width), (int)(gc.Character.Height-attackingHeight)), color);
        
        //Draw crosshair. It ignores the tremor, so it always marks the real position.
        spriteBatch.Draw(_pixel, new Rectangle((int)(character.Position.X - (gc.Character.Width/4)), (int)(character.Position.Y), (int)(gc.Character.Width/2), 1), Color.White);
        spriteBatch.Draw(_pixel, new Rectangle((int)(character.Position.X), (int)(character.Position.Y - gc.Character.Height/4), 1, (int)(gc.Character.Height/2)), Color.White);
        
    } 
}

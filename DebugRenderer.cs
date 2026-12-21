using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace skgo;

/// <summary>Pixel-by-pixel debug shapes drawn with a 1x1 texture.</summary>
public sealed class DebugRenderer
{
    /// <summary>How far a character shakes to each side when first hit.</summary>
    private const float TremorPixels = 5f;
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
    /// Sideways offset in pixels that shakes a character in hitstun, fading out as it ends.
    /// Drawing only: worked out from the state, and never fed back into it.
    /// </summary>
    public static int HitstunTremor(in Character character, AttackConfig attack)
    {
        if (character.State != CharacterState.Hitstun) return 0;
        float remaining = 1f - (float)character.StateFrame / attack.HitstunFrames;
        int side = character.StateFrame / TremorFramesPerSide % 2 == 0 ? 1 : -1;
        return side * (int)MathF.Ceiling(TremorPixels * remaining);
    }

    public void DrawCharacter(SpriteBatch spriteBatch,  in Character character, CharacterConfig config, Color color, int tremor = 0)
    { 
        spriteBatch.Draw(_pixel, new Rectangle((int)(character.Position.X - (config.Width/2)) + tremor, (int)(character.Position.Y - config.Height)+tremor, (int)(config.Width), (int)(config.Height)), color);
        
        //Draw crosshair. It ignores the tremor, so it always marks the real position.
        spriteBatch.Draw(_pixel, new Rectangle((int)(character.Position.X - (config.Width/4)), (int)(character.Position.Y), (int)(config.Width/2), 1), Color.White);
        spriteBatch.Draw(_pixel, new Rectangle((int)(character.Position.X), (int)(character.Position.Y - config.Height/4), 1, (int)(config.Height/2)), Color.White);
        
    } 
}

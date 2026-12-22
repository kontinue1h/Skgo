using Microsoft.Xna.Framework.Input;

namespace skgo;

/// <summary>
/// One player's keyboard layout. Left and right are directions on screen; the simulation only
/// knows toward and away, so they are translated by which side the player is on.
/// </summary>
public sealed record PlayerKeys(Keys Left, Keys Right, Keys Attack, Keys Guard, Keys Grab)
{
    public static readonly PlayerKeys P1 = new(Left: Keys.A, Right: Keys.D, Attack: Keys.X, Guard: Keys.Z, Grab: Keys.C);
    public static readonly PlayerKeys P2 = new(Left: Keys.J, Right: Keys.L, Attack: Keys.N, Guard: Keys.B, Grab: Keys.M);

    public Buttons Read(KeyboardState keyboard, bool isOnLeft)
    {
        Buttons buttons = Buttons.None;
        if (keyboard.IsKeyDown(isOnLeft ? Right : Left)) buttons |= Buttons.Toward;
        if (keyboard.IsKeyDown(isOnLeft ? Left : Right)) buttons |= Buttons.Away;
        if (keyboard.IsKeyDown(Attack)) buttons |= Buttons.Attack;
        if (keyboard.IsKeyDown(Guard)) buttons |= Buttons.Guard;
        if (keyboard.IsKeyDown(Grab)) buttons |= Buttons.Grab;
        return buttons;
    }
}

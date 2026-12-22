using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace skgo;

/// <summary>One thing the game can be showing, such as the menu or a match. Game1 runs one at a time.</summary>
public interface IScreen
{
    /// <summary>
    /// Runs one frame. Returns the screen to show next: itself to stay, another to change to it,
    /// or null to quit the game.
    /// </summary>
    IScreen Update(in ScreenInput input);

    /// <summary>Draws the whole screen. Begins and ends the sprite batch itself.</summary>
    void Draw();
}

/// <summary>What every screen needs, loaded once.</summary>
public sealed record ScreenAssets(SpriteBatch SpriteBatch, SpriteFont Font, Texture2D Pixel, Puppet Puppet, string SettingsPath)
{
    public Viewport Viewport => SpriteBatch.GraphicsDevice.Viewport;

    /// <summary>Draws text centred on a point across, with its top at <paramref name="y"/>.</summary>
    public void Draw(string text, float x, float y, Color color, float scale = 1f)
    {
        SpriteBatch.DrawString(Font, text, Vector2.Round(new Vector2(x, y)), color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }
    /// <summary>Draws text centred on a point across, with its top at <paramref name="y"/>.</summary>
    public void DrawCentred(string text, float centreX, float y, Color color, float scale = 1f)
    {
        float x = centreX - Font.MeasureString(text).X * scale / 2;
        Draw(text, x, y, color, scale);
    }

    /// <summary>
    /// Breaks text into lines that fit <paramref name="width"/>, and replaces characters the
    /// font doesn't have, which would otherwise crash the game.
    /// </summary>
    public string FitText(string text, float width)
    {
        var result = new StringBuilder();
        string line = "";
        foreach (char original in text)
        {
            char c = Font.Characters.Contains(original) ? original : original is '\r' or '\n' ? ' ' : '?';
            if (Font.MeasureString(line + c).X > width)
            {
                result.Append(line).Append('\n');
                line = "";
            }
            line += c;
        }
        return result.Append(line).ToString();
    }
}

/// <summary>
/// The keyboard on this frame and the one before. The previous one carries over between screens,
/// so the key press that changed the screen isn't seen again by the new one.
/// </summary>
public readonly record struct ScreenInput(KeyboardState Keyboard, KeyboardState Previous, bool PadBackPressed = false)
{
    public bool IsDown(Keys key) => Keyboard.IsKeyDown(key);
    /// <summary>Whether a key went down on this frame.</summary>
    public bool IsPressed(Keys key) => Keyboard.IsKeyDown(key) && Previous.IsKeyUp(key);
    public bool BackPressed => IsPressed(Keys.Escape) || PadBackPressed;
}

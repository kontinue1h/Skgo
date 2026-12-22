using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace skgo.Menu;

/// <summary>The main menu, where the game starts.</summary>
public sealed class MenuScreen(ScreenAssets assets) : IScreen
{
    private readonly MenuList _list = new("Vs. CPU", "Practice", "Quit");
    /// <summary>Why a match couldn't start, or null.</summary>
    private string _settingsError;

    public IScreen Update(in ScreenInput input)
    {
        if (input.BackPressed) return null;
        return _list.Update(input) switch
        {
            0 => Start(GameMode.VsCpu),
            1 => Start(GameMode.Practice),
            2 => null,
            _ => this,
        };
    }

    /// <summary>Reads the settings file again each time. Stays here if it has a mistake.</summary>
    private IScreen Start(GameMode mode) =>
        SettingsFile.TryLoad(assets.SettingsPath, out GameConfig config, out _settingsError)
            ? new MatchScreen(assets, config, mode)
            : this;

    public void Draw()
    {
        Viewport viewport = assets.Viewport;
        float centre = viewport.Width / 2f;
        float menuBarCentre=viewport.Width/5f;
        assets.SpriteBatch.Begin(samplerState: SamplerState.PointClamp);
        assets.DrawCentred("SKGO", menuBarCentre, viewport.Height * 0.2f, Color.White, scale: 6f);
        _list.Draw(assets, menuBarCentre, viewport.Height * 0.45f);
        assets.DrawCentred("Up / Down and Enter", centre, viewport.Height - 48, Color.White);
        if (_settingsError != null)
            assets.SpriteBatch.DrawString(assets.Font,
                assets.FitText($"Can't start, mistake in the settings: {_settingsError}", viewport.Width - 48),
                new Vector2(24, viewport.Height * 0.75f), Color.Yellow);
        assets.SpriteBatch.End();
    }
}

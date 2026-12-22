using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using skgo.Menu;

namespace skgo;

/// <summary>The window. Loads the assets and runs whichever screen is showing.</summary>
public class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private ScreenAssets _assets;
    private IScreen _screen;
    private KeyboardState _previousKeyboard;
    private bool _previousPadBack;
    private float _fps;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1024,
            PreferredBackBufferHeight = 800
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60.0);
    }

    protected override void LoadContent()
    {
        _assets = new ScreenAssets(
            new SpriteBatch(GraphicsDevice),
            Content.Load<SpriteFont>("Font"),
            Content.Load<Texture2D>("pixel"),
            new Puppet(Content),
            SettingsFile.FindPath(AppContext.BaseDirectory));
        _screen = new MenuScreen(_assets);
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardState keyboard = Keyboard.GetState();
        bool padBack = GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed;
        IScreen next = _screen.Update(new ScreenInput(keyboard, _previousKeyboard, padBack && !_previousPadBack));
        _previousKeyboard = keyboard;
        _previousPadBack = padBack;
        if (next == null) Exit();
        else _screen = next;

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (dt > 0f)
            _fps = 1f / dt;

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);
        _screen.Draw();

        _assets.SpriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _assets.SpriteBatch.DrawString(_assets.Font, $"FPS: {_fps:F0}", new Vector2(6, 6), Color.White);
        _assets.SpriteBatch.End();

        base.Draw(gameTime);
    }
}

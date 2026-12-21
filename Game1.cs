using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
namespace skgo;
public class Game1 : Game
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;

    private SpriteFont _spriteFont;
    private Texture2D _pixel;
    private DebugRenderer _debug;
    private float fps;

    private Camera _camera;
    private GameState _state;
    private GameConfig _config;
    private string _settingsPath;
    /// <summary>What went wrong with the last reload, or null.</summary>
    private string _settingsError;
    private KeyboardState _previousKeyboard;

    private readonly SimpleAi _ai = new();
    private bool _p2IsAi = false;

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

    protected override void Initialize()
    {

        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);

        _settingsPath = SettingsFile.FindPath(AppContext.BaseDirectory);
        _config = GameConfig.Load(_settingsPath);
        _state = Simulation.CreateInitialState(_config);

        _spriteFont = Content.Load<SpriteFont>("Font");
        _pixel = Content.Load<Texture2D>("pixel");
        _debug = new DebugRenderer(_pixel);
        _camera = new Camera(GraphicsDevice);
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardState keyboard = Keyboard.GetState();
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || keyboard.IsKeyDown(Keys.Escape))
            Exit();

        if (keyboard.IsKeyDown(Keys.Tab) && _previousKeyboard.IsKeyUp(Keys.Tab))
            _p2IsAi = !_p2IsAi;

        Buttons input2 = _p2IsAi
            ? _ai.NextInput(_config, _state, self: _state.P2, opponent: _state.P1)
            : ReadButtons(keyboard, toward: Keys.J, away: Keys.L, attack: Keys.N, guard: Keys.B, grab: Keys.M);
        _state = Simulation.Step(_config, _state,
            ReadButtons(keyboard, toward: Keys.D, away: Keys.A, attack: Keys.X, guard: Keys.Z, grab: Keys.C),
            input2);

        if (keyboard.IsKeyDown(Keys.Space) && _previousKeyboard.IsKeyUp(Keys.Space))
            ReloadSettings();
        _previousKeyboard = keyboard;

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (dt > 0f)
            fps = 1f / dt;

        base.Update(gameTime);
    }

    /// <summary>Restarts the match with the file's current values, or keeps playing if it has a mistake.</summary>
    private void ReloadSettings()
    {
        if (!SettingsFile.TryLoad(_settingsPath, out GameConfig config, out _settingsError)) return;
        _config = config;
        _state = Simulation.CreateInitialState(_config);
    }

    /// <summary>
    /// Breaks text into lines that fit <paramref name="width"/>, and replaces characters the
    /// font doesn't have, which would otherwise crash the game.
    /// </summary>
    private static string FitText(SpriteFont font, string text, float width)
    {
        var result = new StringBuilder();
        string line = "";
        foreach (char original in text)
        {
            char c = font.Characters.Contains(original) ? original : original is '\r' or '\n' ? ' ' : '?';
            if (font.MeasureString(line + c).X > width)
            {
                result.Append(line).Append('\n');
                line = "";
            }
            line += c;
        }
        return result.Append(line).ToString();
    }

    private static Buttons ReadButtons(KeyboardState keyboard, Keys toward, Keys away, Keys attack, Keys guard, Keys grab)
    {
        Buttons buttons = Buttons.None;
        if (keyboard.IsKeyDown(toward)) buttons |= Buttons.Toward;
        if (keyboard.IsKeyDown(away)) buttons |= Buttons.Away;
        if (keyboard.IsKeyDown(attack)) buttons |= Buttons.Attack;
        if (keyboard.IsKeyDown(guard)) buttons |= Buttons.Guard;
        if (keyboard.IsKeyDown(grab)) buttons |= Buttons.Grab;
        return buttons;
    }

    private static string CharacterText(string name, in Character c) =>
        $"{name}: {c.State} {c.StateFrame}  knockback +{(int)c.Knockback}";

    private static string ResultText(RoundResult result) => result switch
    {
        RoundResult.P1Wins => "Ring-out! Player 1 wins",
        RoundResult.P2Wins => "Ring-out! Player 2 wins",
        _ => "Double ring-out! Draw",
    };

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);

        _spriteBatch.Begin(SpriteSortMode.Deferred, null, SamplerState.PointClamp, null, null, null, _camera.ViewMatrix(_config.Arena));
        _debug.DrawArena(_spriteBatch, _config.Arena, Color.DarkSlateGray);
        _debug.DrawCharacter(_spriteBatch, _state.P1, _config.Character, CharacterStates.IsGuarding(_state.P1) ? Color.DarkRed : Color.Red, DebugRenderer.HitstunTremor(_state.P1, _config.Attack));
        _debug.DrawCharacter(_spriteBatch, _state.P2, _config.Character, CharacterStates.IsGuarding(_state.P2) ? Color.DarkGreen : Color.LimeGreen, DebugRenderer.HitstunTremor(_state.P2, _config.Attack));
        _debug.DrawReach(_spriteBatch, _state.P1, _state.P2, _config);
        _debug.DrawReach(_spriteBatch, _state.P2, _state.P1, _config);
        _spriteBatch.DrawString(_spriteFont, $"{_state.P1.State}", (Vector2)_state.P1.Position, Color.White);
        _spriteBatch.DrawString(_spriteFont, $"{_state.P2.State}", (Vector2)_state.P2.Position, Color.White);
        _spriteBatch.End();
        _spriteBatch.Begin(SpriteSortMode.Deferred, null, SamplerState.PointClamp, null, null, null, Matrix.CreateTranslation(1,1,1));
        _spriteBatch.DrawString(_spriteFont, $"FPS: {fps:F0}", new Vector2(5,5), Color.White);
        _spriteBatch.DrawString(_spriteFont, CharacterText("P1", _state.P1), new Vector2(5,25), Color.White);
        _spriteBatch.DrawString(_spriteFont, CharacterText(_p2IsAi ? "P2 (AI)" : "P2", _state.P2), new Vector2(5,45), Color.White);
        if (_state.Result != RoundResult.None)
            _spriteBatch.DrawString(_spriteFont, ResultText(_state.Result), new Vector2(5,65), Color.White);
        if (_settingsError != null)
            _spriteBatch.DrawString(_spriteFont,
                FitText(_spriteFont, $"Settings not reloaded: {_settingsError}", GraphicsDevice.Viewport.Width - 10),
                new Vector2(5,85), Color.Yellow);
        _spriteBatch.End();

        base.Draw(gameTime);
    }
}

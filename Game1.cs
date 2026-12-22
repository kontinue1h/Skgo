using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using FixedMathSharp;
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

        // Debug: force a side swap. Done before reading input, so the keys already match the new sides.
        if (keyboard.IsKeyDown(Keys.F1) && _previousKeyboard.IsKeyUp(Keys.F1))
            _state = Simulation.SwapSides(_state);

        if (keyboard.IsKeyDown(Keys.F2))
            _state.P1.Knockback++;
        if (keyboard.IsKeyDown(Keys.F3))
            _state.P2.Knockback++;

        bool p1OnLeft = Simulation.IsP1OnLeft(_state.P1, _state.P2);
        Buttons input1 = PlayerKeys.P1.Read(keyboard, isOnLeft: p1OnLeft);
        Buttons input2 = _p2IsAi
            ? _ai.NextInput(_config, _state, self: _state.P2, opponent: _state.P1)
            : PlayerKeys.P2.Read(keyboard, isOnLeft: !p1OnLeft);
        _state = Simulation.Step(_config, _state, input1, input2);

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

    private static string CharacterText(string name, bool isOnLeft, in Character c, Fixed64 weight) =>
        $"{name} [{(isOnLeft ? "left" : "right")}]: {c.State} {c.StateFrame}  knockback +{(int)c.Knockback}  weight {(float)weight:0.##}";

    private static string ResultText(in GameState state)
    {
        if (state.Result == RoundResult.Draw) return "Double ring-out! Draw";
        string winner = state.Result == RoundResult.P1Wins ? "Player 1" : "Player 2";
        return $"{(Simulation.IsPin(state) ? "Pin" : "Ring-out")}! {winner} wins";
    }

    /// <summary>
    /// Debug stand-in for a proper visual indicator: writes the current choice above the head of
    /// a grappling character. Drawn in screen space, so the text stays readable at any zoom.
    /// </summary>
    private void DrawGrappleChoice(in Character c)
    {
        string choice = c.GrappleChoice.ToString().ToUpperInvariant();
        bool inTiming = _state.P1.State == CharacterState.GrappleTiming || _state.P2.State == CharacterState.GrappleTiming;
        string text;
        if (CharacterStates.IsGrappler(c))
        {
            bool isLocked = c.State == CharacterState.GrappleTiming || c.StateFrame >= _config.Grab.LastChoiceFrame;
            text = c.GrappleChoice != GrappleChoice.None ? (isLocked ? $"{choice} (locked)" : choice)
                : isLocked ? "TOO LATE" : "CHOOSE";
        }
        // What they brace for stays hidden until the bar appears, when neither can change any more.
        else if (c.State == CharacterState.Grappled && inTiming && c.GrappleChoice != GrappleChoice.None)
            text = new GrappleTiming(_config, _state).IsBraced ? $"BRACED {choice}!" : $"braced {choice}";
        else return;
        var head = new Vector2((float)c.Position.X, (float)(c.Position.Y - _config.Character.Height));
        Vector2 size = _spriteFont.MeasureString(text);
        Vector2 position = Vector2.Transform(head, _camera.ViewMatrix(_config.Arena)) - new Vector2(size.X / 2, size.Y + 8);
        _spriteBatch.DrawString(_spriteFont, text, Vector2.Round(position), Color.Yellow);
    }

    /// <summary>The choices open to whoever is grappling, or null when there is no grapple.</summary>
    private static string GrappleText(in GameState state, GameConfig config)
    {
        bool isP1 = CharacterStates.IsGrappler(state.P1);
        if (!isP1 && !CharacterStates.IsGrappler(state.P2)) return null;
        Character grappler = isP1 ? state.P1 : state.P2;
        string name = isP1 ? "P1" : "P2";
        if (grappler.State == CharacterState.GrappleTiming)
            return $"{name}: press attack to stop the point in the green zone";
        string brace = config.Timing.Bracing ? $"  {(isP1 ? "P2" : "P1")}: brace for one with the same keys" : "";
        int framesLeft = config.Grab.LastChoiceFrame - grappler.StateFrame;
        string time = framesLeft > 0 ? framesLeft.ToString() : "locked";
        return $"{name} grapple: toward = push, away = swap, grab = pin  ({time}){brace}";
    }

    private void DrawTimingBar()
    {
        if (_state.P1.State != CharacterState.GrappleTiming && _state.P2.State != CharacterState.GrappleTiming) return;
        const int width = 480, height = 28;
        var bar = new Rectangle((GraphicsDevice.Viewport.Width - width) / 2, GraphicsDevice.Viewport.Height / 5, width, height);
        _debug.DrawTimingBar(_spriteBatch, _config, _state, bar);
    }

    /// <summary>
    /// A player's knockback value along the bottom of the screen, as a large percentage above a bar.
    /// P1's is always on the left and P2's on the right, even when the characters swap sides.
    /// </summary>
    private void DrawKnockback(string name, in Character c, Fixed64 weight, bool onRight)
    {
        const int width = 400, height = 24, margin = 24;
        const float numberScale = 3f;
        Viewport viewport = GraphicsDevice.Viewport;
        var bar = new Rectangle(onRight ? viewport.Width - margin - width : margin, viewport.Height - margin - height, width, height);
        _debug.DrawKnockbackBar(_spriteBatch, _config, c, weight, bar, fromRight: onRight);

        // The number goes at the outer end of the bar and the name next to it.
        string number = $"{(int)MathF.Round((float)_config.KnockbackFraction(c.Knockback, weight) * 100f)}%";
        Vector2 numberSize = _spriteFont.MeasureString(number) * numberScale;
        Vector2 nameSize = _spriteFont.MeasureString(name);
        float bottom = bar.Y - 6;
        float numberX = onRight ? bar.Right - numberSize.X : bar.X;
        float nameX = onRight ? numberX - 10 - nameSize.X : numberX + numberSize.X + 10;
        _spriteBatch.DrawString(_spriteFont, number, Vector2.Round(new Vector2(numberX, bottom - numberSize.Y)),
            Color.White, 0f, Vector2.Zero, numberScale, SpriteEffects.None, 0f);
        _spriteBatch.DrawString(_spriteFont, name, Vector2.Round(new Vector2(nameX, bottom - nameSize.Y - 6)), Color.White);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);

        _spriteBatch.Begin(SpriteSortMode.Deferred, null, SamplerState.PointClamp, null, null, null, _camera.ViewMatrix(_config.Arena));
        _debug.DrawArena(_spriteBatch, _config.Arena, Color.DarkSlateGray);
        _debug.DrawCharacter(_spriteBatch, _state.P1, _config, CharacterStates.IsGuarding(_state.P1) ? Color.DarkRed : Color.Red, DebugRenderer.Tremor(_state.P1, _config));
        _debug.DrawCharacter(_spriteBatch, _state.P2, _config, CharacterStates.IsGuarding(_state.P2) ? Color.DarkGreen : Color.LimeGreen, DebugRenderer.Tremor(_state.P2, _config));
        _debug.DrawReach(_spriteBatch, _state.P1, _state.P2, _config);
        _debug.DrawReach(_spriteBatch, _state.P2, _state.P1, _config);
        _spriteBatch.DrawString(_spriteFont, $"{_state.P1.State}", (Vector2)_state.P1.Position, Color.White);
        _spriteBatch.DrawString(_spriteFont, $"{_state.P2.State}", (Vector2)_state.P2.Position, Color.White);
        _spriteBatch.End();
        _spriteBatch.Begin(SpriteSortMode.Deferred, null, SamplerState.PointClamp, null, null, null, Matrix.CreateTranslation(1,1,1));
        _spriteBatch.DrawString(_spriteFont, $"FPS: {fps:F0}", new Vector2(5,5), Color.White);
        bool p1OnLeft = Simulation.IsP1OnLeft(_state.P1, _state.P2);
        _spriteBatch.DrawString(_spriteFont, CharacterText("P1", p1OnLeft, _state.P1, _config.Weight.P1), new Vector2(5,25), Color.White);
        _spriteBatch.DrawString(_spriteFont, CharacterText(_p2IsAi ? "P2 (AI)" : "P2", !p1OnLeft, _state.P2, _config.Weight.P2), new Vector2(5,45), Color.White);
        DrawKnockback("P1 knockback", _state.P1, _config.Weight.P1, onRight: false);
        DrawKnockback(_p2IsAi ? "P2 (AI) knockback" : "P2 knockback", _state.P2, _config.Weight.P2, onRight: true);
        if (_state.Result != RoundResult.None)
            _spriteBatch.DrawString(_spriteFont, ResultText(_state), new Vector2(5,65), Color.White);
        else
        {
            DrawGrappleChoice(_state.P1);
            DrawGrappleChoice(_state.P2);
            DrawTimingBar();
        }
        if (_state.Result == RoundResult.None && GrappleText(_state, _config) is string grappleText)
            _spriteBatch.DrawString(_spriteFont, grappleText, new Vector2(5,65), Color.White);
        if (_settingsError != null)
            _spriteBatch.DrawString(_spriteFont,
                FitText(_spriteFont, $"Settings not reloaded: {_settingsError}", GraphicsDevice.Viewport.Width - 10),
                new Vector2(5,85), Color.Yellow);
        _spriteBatch.End();

        base.Draw(gameTime);
    }
}

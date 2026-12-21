using System;
using System.Collections.Generic;
using System.IO;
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
    private readonly GameConfig _config;

    public Game1()
    {
        _config = GameConfig.Load(Path.Combine(AppContext.BaseDirectory, "settings.json"));
        _state = Simulation.CreateInitialState(_config);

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

        _state = Simulation.Step(_config, _state,
            ReadButtons(keyboard, toward: Keys.D, away: Keys.A, attack: Keys.X, guard: Keys.Z, grab: Keys.C),
            ReadButtons(keyboard, toward: Keys.J, away: Keys.L, attack: Keys.N, guard: Keys.B, grab: Keys.M));

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (dt > 0f)
            fps = 1f / dt;

        base.Update(gameTime);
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
        _debug.DrawCharacter(_spriteBatch, _state.P1, _config.Character, CharacterStates.IsGuarding(_state.P1) ? Color.DarkRed : Color.Red);
        _debug.DrawCharacter(_spriteBatch, _state.P2, _config.Character, CharacterStates.IsGuarding(_state.P2) ? Color.DarkGreen : Color.LimeGreen);
        _debug.DrawReach(_spriteBatch, _state.P1, _state.P2, _config);
        _debug.DrawReach(_spriteBatch, _state.P2, _state.P1, _config);
        _spriteBatch.End();
        _spriteBatch.Begin(SpriteSortMode.Deferred, null, SamplerState.PointClamp, null, null, null, Matrix.CreateTranslation(1,1,1));
        _spriteBatch.DrawString(_spriteFont, $"FPS: {fps:F0}", new Vector2(5,5), Color.White);
        _spriteBatch.DrawString(_spriteFont, CharacterText("P1", _state.P1), new Vector2(5,25), Color.White);
        _spriteBatch.DrawString(_spriteFont, CharacterText("P2", _state.P2), new Vector2(5,45), Color.White);
        if (_state.Result != RoundResult.None)
            _spriteBatch.DrawString(_spriteFont, ResultText(_state.Result), new Vector2(5,65), Color.White);
        _spriteBatch.End();

        base.Draw(gameTime);
    }
}

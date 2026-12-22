using System;
using FixedMathSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using skgo.Menu;

namespace skgo;

public enum GameMode
{
    /// <summary>Against the AI, for the number of rounds in the settings.</summary>
    VsCpu,
    /// <summary>Nobody plays P2 unless someone uses their keys. Endless, with the debug keys on.</summary>
    Practice,
}

/// <summary>Plays a match in one of the modes and draws it.</summary>
public sealed class MatchScreen(ScreenAssets assets, GameConfig config, GameMode mode) : IScreen
{
    /// <summary>Tells P2 apart from P1, who uses the same sprite.</summary>
    private static readonly Color P2Tint = new(110, 150, 255);

    private readonly Match _match = new(config, OptionsFor(mode));
    private readonly MenuList _endList = new("Rematch", "Menu");
    private readonly DebugRenderer _debug = new(assets.Pixel);
    private readonly AnimationController _p1Animation = new(assets.Puppet, assets.Pixel);
    private readonly AnimationController _p2Animation = new(assets.Puppet, assets.Pixel);
    private readonly Camera _camera = new(assets.SpriteBatch.GraphicsDevice);
    /// <summary>What went wrong with the last reload, or null.</summary>
    private string _settingsError;

    private SpriteBatch SpriteBatch => assets.SpriteBatch;
    private SpriteFont Font => assets.Font;
    private GraphicsDevice GraphicsDevice => assets.SpriteBatch.GraphicsDevice;

    private static MatchOptions OptionsFor(GameMode mode) => mode switch
    {
        // Seeded from the clock, or the AI would open every match the same way.
        GameMode.VsCpu => new MatchOptions(P2IsAi: true, AiSeed: (uint)Environment.TickCount),
        _ => new MatchOptions(P2IsAi: false, WinsNeeded: 0),
    };

    public IScreen Update(in ScreenInput input)
    {
        if (input.BackPressed) return new MenuScreen(assets);
        if (_match.IsFinished)
        {
            switch (_endList.Update(input))
            {
                case 0:
                    Restart();
                    return this;
                case 1:
                    return new MenuScreen(assets);
            }
        }

        if (mode == GameMode.Practice) UseDebugKeys(input);
        _match.Update(input.Keyboard);
        if (input.IsPressed(Keys.Space)) ReloadSettings();
        return this;
    }

    private void UseDebugKeys(in ScreenInput input)
    {
        if (input.IsPressed(Keys.Tab)) _match.ToggleAi();
        if (input.IsPressed(Keys.F1)) _match.SwapSides();
        if (input.IsDown(Keys.F2)) _match.AddKnockback(p1: 1, p2: 0);
        if (input.IsDown(Keys.F3)) _match.AddKnockback(p1: 0, p2: 1);
        if (input.IsPressed(Keys.F4)) _p1Animation.TestPivots = _p2Animation.TestPivots = !_p1Animation.TestPivots;
    }

    /// <summary>Restarts the match with the file's current values, or keeps playing if it has a mistake.</summary>
    private void ReloadSettings()
    {
        if (!SettingsFile.TryLoad(assets.SettingsPath, out GameConfig config, out _settingsError)) return;
        _match.Restart(config);
    }

    /// <summary>A rematch, with the settings the last match used.</summary>
    private void Restart() => _match.Restart(_match.Config);

    private static string CharacterText(string name, bool isOnLeft, in Character c, Fixed64 weight) =>
        $"{name} [{(isOnLeft ? "left" : "right")}]: {c.State} {c.StateFrame}  knockback +{(int)c.Knockback}  weight {(float)weight:0.##}";

    private string PlayerName(bool isP1) => isP1 ? "Player 1" : _match.P2IsAi ? "CPU" : "Player 2";

    private string ResultText()
    {
        if (_match.State.Result == RoundResult.Draw) return "Double ring-out! Draw";
        string winner = PlayerName(_match.State.Result == RoundResult.P1Wins);
        return $"{(Simulation.IsPin(_match.State) ? "Pin" : "Ring-out")}! {winner} wins";
    }

    /// <summary>
    /// Debug stand-in for a proper visual indicator: writes the current choice above the head of
    /// a grappling character. Drawn in screen space, so the text stays readable at any zoom.
    /// </summary>
    private void DrawGrappleChoice(in Character c)
    {
        string choice = c.GrappleChoice.ToString().ToUpperInvariant();
        bool inTiming = _match.State.P1.State == CharacterState.GrappleTiming || _match.State.P2.State == CharacterState.GrappleTiming;
        string text;
        if (CharacterStates.IsGrappler(c))
        {
            bool isLocked = c.State == CharacterState.GrappleTiming || c.StateFrame >= _match.Config.Grab.LastChoiceFrame;
            text = c.GrappleChoice != GrappleChoice.None ? (isLocked ? $"{choice} (locked)" : choice)
                : isLocked ? "TOO LATE" : "CHOOSE";
        }
        // What they brace for stays hidden until the bar appears, when neither can change any more.
        else if (c.State == CharacterState.Grappled && inTiming && c.GrappleChoice != GrappleChoice.None)
            text = new GrappleTiming(_match.Config, _match.State).IsBraced ? $"BRACED {choice}!" : $"braced {choice}";
        else return;
        var head = new Vector2((float)c.Position.X, (float)(c.Position.Y - _match.Config.Character.Height));
        Vector2 size = Font.MeasureString(text);
        Vector2 position = Vector2.Transform(head, _camera.ViewMatrix(_match.Config.Arena)) - new Vector2(size.X / 2, size.Y + 8);
        SpriteBatch.DrawString(Font, text, Vector2.Round(position), Color.Yellow);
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
        if (_match.State.P1.State != CharacterState.GrappleTiming && _match.State.P2.State != CharacterState.GrappleTiming) return;
        const int width = 480, height = 28;
        var bar = new Rectangle((GraphicsDevice.Viewport.Width - width) / 2, GraphicsDevice.Viewport.Height / 5, width, height);
        _debug.DrawTimingBar(SpriteBatch, _match.Config, _match.State, bar);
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
        _debug.DrawKnockbackBar(SpriteBatch, _match.Config, c, weight, bar, fromRight: onRight);

        // The number goes at the outer end of the bar and the name next to it.
        string number = $"{(int)MathF.Round((float)_match.Config.KnockbackFraction(c.Knockback, weight) * 100f)}%";
        Vector2 numberSize = Font.MeasureString(number) * numberScale;
        Vector2 nameSize = Font.MeasureString(name);
        float bottom = bar.Y - 6;
        float numberX = onRight ? bar.Right - numberSize.X : bar.X;
        float nameX = onRight ? numberX - 10 - nameSize.X : numberX + numberSize.X + 10;
        SpriteBatch.DrawString(Font, number, Vector2.Round(new Vector2(numberX, bottom - numberSize.Y)),
            Color.White, 0f, Vector2.Zero, numberScale, SpriteEffects.None, 0f);
        SpriteBatch.DrawString(Font, name, Vector2.Round(new Vector2(nameX, bottom - nameSize.Y - 6)), Color.White);
    }

    /// <summary>Rounds won, between the knockback bars and in the same order.</summary>
    private void DrawWins()
    {
        const float scale = 3f;
        string text = $"{_match.State.P1Wins} - {_match.State.P2Wins}";
        string label = $"First to {_match.Config.Round.WinsNeeded}";
        float centre = GraphicsDevice.Viewport.Width / 2f;
        Vector2 size = Font.MeasureString(text) * scale;
        Vector2 labelSize = Font.MeasureString(label);
        float labelY = GraphicsDevice.Viewport.Height - 24 - labelSize.Y;
        SpriteBatch.DrawString(Font, text, Vector2.Round(new Vector2(centre - size.X / 2, labelY - size.Y)),
            Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        SpriteBatch.DrawString(Font, label,
            Vector2.Round(new Vector2(centre - labelSize.X / 2, labelY)), Color.White);
    }

    /// <summary>The winner, and what to do next.</summary>
    private void DrawMatchEnd()
    {
        Viewport viewport = GraphicsDevice.Viewport;
        float centre = viewport.Width / 2f;
        assets.DrawCentred($"{PlayerName(_match.State.Result == RoundResult.P1Wins)} wins the match!", centre, viewport.Height * 0.15f, Color.White, scale: 3f);
        _endList.Draw(assets, centre, viewport.Height * 0.27f);
    }

    public void Draw()
    {
        SpriteBatch.Begin(SpriteSortMode.Deferred, null, SamplerState.PointClamp, null, null, null, _camera.ViewMatrix(_match.Config.Arena));
        _debug.DrawArena(SpriteBatch, _match.Config.Arena, Color.DarkSlateGray);
        _debug.DrawCharacter(SpriteBatch, _match.State.P1, _match.Config, CharacterStates.IsGuarding(_match.State.P1) ? Color.DarkRed : Color.Red, DebugRenderer.Tremor(_match.State.P1, _match.Config));
        _debug.DrawCharacter(SpriteBatch, _match.State.P2, _match.Config, CharacterStates.IsGuarding(_match.State.P2) ? Color.DarkGreen : Color.LimeGreen, DebugRenderer.Tremor(_match.State.P2, _match.Config));
        _debug.DrawReach(SpriteBatch, _match.State.P1, _match.State.P2, _match.Config);
        _debug.DrawReach(SpriteBatch, _match.State.P2, _match.State.P1, _match.Config);
        SpriteBatch.DrawString(Font, $"{_match.State.P1.State}", (Vector2)_match.State.P1.Position, Color.White);
        SpriteBatch.DrawString(Font, $"{_match.State.P2.State}", (Vector2)_match.State.P2.Position, Color.White);
        // Last, so the sprites are over the debug shapes.
        bool p1OnLeft = Simulation.IsP1OnLeft(_match.State.P1, _match.State.P2);
        _p1Animation.Draw(SpriteBatch, _match.State.P1, _match.Config, _match.State.Frame, isOnLeft: p1OnLeft, Color.White);
        _p2Animation.Draw(SpriteBatch, _match.State.P2, _match.Config, _match.State.Frame, isOnLeft: !p1OnLeft, P2Tint);
        SpriteBatch.End();

        SpriteBatch.Begin(SpriteSortMode.Deferred, null, SamplerState.PointClamp, null, null, null, Matrix.CreateTranslation(1,1,1));
        SpriteBatch.DrawString(Font, CharacterText("P1", p1OnLeft, _match.State.P1, _match.Config.Weight.P1), new Vector2(5,25), Color.White);
        SpriteBatch.DrawString(Font, CharacterText(_match.P2IsAi ? "P2 (AI)" : "P2", !p1OnLeft, _match.State.P2, _match.Config.Weight.P2), new Vector2(5,45), Color.White);
        if (_match.Config.Round.WinsNeeded > 0) DrawWins();
        else assets.DrawCentred(mode == GameMode.Practice ? "Practice" : "Endless", GraphicsDevice.Viewport.Width / 2f, GraphicsDevice.Viewport.Height - 24 - Font.LineSpacing, Color.White);
        DrawKnockback("P1 knockback", _match.State.P1, _match.Config.Weight.P1, onRight: false);
        DrawKnockback(_match.P2IsAi ? "P2 (AI) knockback" : "P2 knockback", _match.State.P2, _match.Config.Weight.P2, onRight: true);
        if (_match.State.Result != RoundResult.None)
            SpriteBatch.DrawString(Font, ResultText(), new Vector2(5,65), Color.White);
        else
        {
            DrawGrappleChoice(_match.State.P1);
            DrawGrappleChoice(_match.State.P2);
            DrawTimingBar();
        }
        if (_match.State.Result == RoundResult.None && GrappleText(_match.State, _match.Config) is string grappleText)
            SpriteBatch.DrawString(Font, grappleText, new Vector2(5,65), Color.White);
        if (_match.IsFinished) DrawMatchEnd();
        if (_settingsError != null)
            SpriteBatch.DrawString(Font,
                assets.FitText($"Settings not reloaded: {_settingsError}", GraphicsDevice.Viewport.Width - 10),
                new Vector2(5,85), Color.Yellow);
        SpriteBatch.End();
    }
}

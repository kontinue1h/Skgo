#nullable enable
using Microsoft.Xna.Framework.Input;

namespace skgo;

/// <summary>What a match is started with, besides the settings file. Chosen by whoever starts it.</summary>
/// <param name="P2IsAi">Whether the AI plays P2, rather than the keyboard.</param>
/// <param name="WinsNeeded">Rounds needed to win, where 0 is endless. Null uses the settings file's.</param>
/// <param name="AiSeed">The same seed and the same play from P1 give the same match.</param>
public sealed record MatchOptions(bool P2IsAi = false, int? WinsNeeded = null, uint AiSeed = 12345);

/// <summary>
/// One match being played: its config and current state, and who controls each player. Knows
/// nothing about drawing, or about what comes before or after the match.
/// </summary>
public sealed class Match
{
    private readonly MatchOptions _options;
    private readonly SimpleAi _ai;
    private GameState _state;

    public Match(GameConfig config, MatchOptions options)
    {
        _options = options;
        _ai = new SimpleAi(options.AiSeed);
        P2IsAi = options.P2IsAi;
        Config = Apply(options, config);
        _state = Simulation.CreateInitialState(Config);
    }

    public GameConfig Config { get; private set; }
    public ref readonly GameState State => ref _state;
    public bool P2IsAi { get; private set; }

    /// <summary>Whether someone has won the match and the last result has been shown for long enough.</summary>
    public bool IsFinished => Simulation.IsMatchOver(Config, _state) && _state.PauseFrames == 0;

    /// <summary>Plays one frame.</summary>
    public void Update(KeyboardState keyboard)
    {
        bool p1OnLeft = Simulation.IsP1OnLeft(_state.P1, _state.P2);
        Buttons input1 = PlayerKeys.P1.Read(keyboard, isOnLeft: p1OnLeft);
        Buttons input2 = P2IsAi
            ? _ai.NextInput(Config, _state, self: _state.P2, opponent: _state.P1)
            : PlayerKeys.P2.Read(keyboard, isOnLeft: !p1OnLeft);
        _state = Simulation.Step(Config, _state, input1, input2);
    }

    /// <summary>Starts again from the first round, with the same options but new settings.</summary>
    public void Restart(GameConfig config)
    {
        Config = Apply(_options, config);
        _state = Simulation.CreateInitialState(Config);
    }

    /// <summary>Debug: switches P2 between the keyboard and the AI.</summary>
    public void ToggleAi() => P2IsAi = !P2IsAi;

    /// <summary>Debug: call before <see cref="Update"/>, so the keys already match the new sides.</summary>
    public void SwapSides() => _state = Simulation.SwapSides(_state);

    /// <summary>Debug: raises the players' knockback values.</summary>
    public void AddKnockback(int p1, int p2)
    {
        _state.P1.Knockback += (FixedMathSharp.Fixed64)p1;
        _state.P2.Knockback += (FixedMathSharp.Fixed64)p2;
    }

    private static GameConfig Apply(MatchOptions options, GameConfig config) =>
        options.WinsNeeded is int wins ? config with { Round = config.Round with { WinsNeeded = wins } } : config;
}

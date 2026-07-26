using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

enum InputType
{
    None,
    Tap,
    Held,
    DoubleTap
}

struct InputEvent
{
    public Keys Key;
    public Buttons? GamepadButton;
    public InputType Type;
    public float Timestamp;
}

class InputBuffer
{
    public float DoubleTapWindow;
    public float HoldThreshold;

    private HashSet<Keys> _trackedKeys;
    private bool[] _prevDown;
    private float[] _holdTimers;
    private float[] _tapCooldown;
    private int[] _tapCount;

    private HashSet<Buttons> _trackedButtons;
    private Dictionary<int, bool> _prevButtonDown;
    private Dictionary<int, float> _holdTimersButton;
    private Dictionary<int, float> _tapCooldownButton;
    private Dictionary<int, int> _tapCountButton;

    private float _elapsed;
    private List<InputEvent> _history;

    private const int KeyCount = 256;

    public InputBuffer(Keys[] keys, float doubleTapWindow = 0.3f, float holdThreshold = 0.15f)
    {
        _trackedKeys = new HashSet<Keys>(keys); 
        DoubleTapWindow = doubleTapWindow;
        HoldThreshold = holdThreshold;
        _prevDown = new bool[KeyCount];
        _holdTimers = new float[KeyCount];
        _tapCooldown = new float[KeyCount];
        _tapCount = new int[KeyCount];

        _prevButtonDown = new Dictionary<int, bool>();
        _holdTimersButton = new Dictionary<int, float>();
        _tapCooldownButton = new Dictionary<int, float>();
        _tapCountButton = new Dictionary<int, int>();

        _elapsed = 0f;
        _history = new List<InputEvent>();
    }

    public void Update(float dt)
    {
        _elapsed += dt;

        KeyboardState state = Keyboard.GetState();
        foreach (Keys key in _trackedKeys)
        {
            int i = (int)key;
            bool isDown = state.IsKeyDown(key);
            bool wasDown = _prevDown[i];

            if (isDown && !wasDown)
            {
                if (_tapCooldown[i] <= DoubleTapWindow && _tapCount[i] >= 1)
                {
                    _history.Add(new InputEvent { Key = key, Type = InputType.DoubleTap, Timestamp = _elapsed });
                    _tapCount[i] = 0;
                    _tapCooldown[i] = 0f;
                }
                else
                {
                    _tapCount[i] = 1;
                    _tapCooldown[i] = 0f;
                }
                _holdTimers[i] = 0f;
            }
            else if (isDown && wasDown)
            {
                _holdTimers[i] += dt;
            }
            else if (!isDown && wasDown)
            {
                if (_holdTimers[i] < HoldThreshold)
                {
                    _history.Add(new InputEvent { Key = key, Type = InputType.Tap, Timestamp = _elapsed });
                }
                _holdTimers[i] = 0f;
            }
            else
            {
                _tapCooldown[i] += dt;
                if (_tapCooldown[i] > DoubleTapWindow)
                {
                    _tapCount[i] = 0;
                }
            }

            _prevDown[i] = isDown;
        }
    }

    public InputType GetState(Keys key)
    {
        if (!_trackedKeys.Contains(key)) return InputType.None;

        int i = (int)key;
        bool isDown = Keyboard.GetState().IsKeyDown(key);

        if (!isDown)
        {
            return InputType.None;
        }

        if (_holdTimers[i] >= HoldThreshold)
        {
            return InputType.Held;
        }

        return InputType.Tap;
    }

    public bool IsTapped(Keys key) => GetState(key) == InputType.Tap;
    public bool IsHeld(Keys key) => GetState(key) == InputType.Held;
    public bool IsDoubleTapped(Keys key)
    {
        if (!_trackedKeys.Contains(key)) return false;
        for (int i = _history.Count - 1; i >= 0; i--)
        {
            if (_history[i].Key == key && _history[i].GamepadButton == null)
            {
                return _history[i].Type == InputType.DoubleTap;
            }
        }
        return false;
    }   
    public List<InputEvent> GetHistory() => new List<InputEvent>(_history);
    public void ClearHistory() => _history.Clear();
}

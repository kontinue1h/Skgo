using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace skgo.Menu;

/// <summary>A vertical list of choices, picked with up, down and Enter.</summary>
public sealed class MenuList(params string[] items)
{
    private const float Scale = 2f;
    private int _selected;

    /// <summary>Returns the index of the item chosen this frame, or null.</summary>
    public int? Update(in ScreenInput input)
    {
        if (input.IsPressed(Keys.Up) || input.IsPressed(Keys.W)) _selected = (_selected + items.Length - 1) % items.Length;
        if (input.IsPressed(Keys.Down) || input.IsPressed(Keys.S)) _selected = (_selected + 1) % items.Length;
        return input.IsPressed(Keys.Enter) ? _selected : null;
    }

    public void Draw(ScreenAssets assets, float centreX, float top)
    {
        for (int i = 0; i < items.Length; i++)
        {
            bool isSelected = i == _selected;
            assets.DrawCentred(isSelected ? $"> {items[i]} <" : items[i], centreX, top + i * assets.Font.LineSpacing * Scale * 1.5f,
                isSelected ? Color.Yellow : Color.White, Scale);
        }
    }
}

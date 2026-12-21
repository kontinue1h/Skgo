using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace skgo;

/// <summary>Fixed view that zooms to fit the whole arena, whatever its width.</summary>
public class Camera
{
    /// <summary>World pixels shown beyond each edge of the arena.</summary>
    private const float SideMargin = 112f;

    /// <summary>How far down the screen the floor is drawn (0 = top, 1 = bottom).</summary>
    private const float FloorHeight = 0.7f;

    private readonly int _viewportWidth;
    private readonly int _viewportHeight;

    public Camera(GraphicsDevice device)
    {
        _viewportWidth = device.Viewport.Width;
        _viewportHeight = device.Viewport.Height;
    }

    public Matrix ViewMatrix(ArenaConfig arena)
    {
        float zoom = _viewportWidth / ((float)arena.Width + SideMargin * 2f);
        return Matrix.CreateScale(zoom, zoom, 1f)
            * Matrix.CreateTranslation(_viewportWidth / 2f, _viewportHeight * FloorHeight, 0f);
    }
}

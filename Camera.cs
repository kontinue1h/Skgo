using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace skgo;

public class Camera
{
    public float Zoom = 2f;

    private readonly int _viewportWidth;
    private readonly int _viewportHeight;

    public bool track = false;

    public Camera(GraphicsDevice device)
    {
        _viewportWidth = device.Viewport.Width;
        _viewportHeight = device.Viewport.Height;
    }
    public Matrix ViewMatrix
    {
        get
        {
            Vector2 screenCenter = new Vector2(_viewportWidth / 2.05f, _viewportHeight / 1.65f);
            Vector2 translation = new Vector2(0,0);
            if(track)
                return Matrix.CreateScale(Zoom) * Matrix.CreateTranslation(translation.X, translation.Y, 0f);
            return Matrix.CreateScale(Zoom) * Matrix.CreateTranslation(0,0, 0f);
        }
    }
}

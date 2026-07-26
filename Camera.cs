using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Sgg;

public class Camera
{
    public Creature Target;
    public float Zoom = 2f;

    private readonly int _viewportWidth;
    private readonly int _viewportHeight;

    public bool track =true;

    public Camera(GraphicsDevice device, Creature target)
    {
        _viewportWidth = device.Viewport.Width;
        _viewportHeight = device.Viewport.Height;
        Target = target;
    }
    public Matrix ViewMatrix
    {
        get
        {
            Vector2 screenCenter = new Vector2(_viewportWidth / 2.05f, _viewportHeight / 1.65f);
            Vector2 translation = screenCenter - Target._origin * Zoom;
            if(track)
                return Matrix.CreateScale(Zoom) * Matrix.CreateTranslation(translation.X, translation.Y, 0f);
            return Matrix.CreateScale(Zoom) * Matrix.CreateTranslation(0,0, 0f);
        }
    }
}

 
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Sgg;

struct EntityCollision
{
    readonly Entity e1;
    readonly Entity e2;
}
public class Entity
{
    public Texture2D _pixel;  
    public Vector2 _origin = new Vector2(0);
    public Point _size = new Point(100);

    public Color DebugFill = Color.Black;
    private int crosshairSize = 35;
    public Entity(ContentManager content, int x = 0, int y = 0, int w=100, int h=100)
    {
        _pixel = content.Load<Texture2D>("pixel");
        _origin=new Vector2(x,y);
        _size=new Point(w,h);
    }
    public Entity(int x = 0, int y = 0, int w=100, int h=100)
    {
        _origin=new Vector2(x,y);
        _size=new Point(w,h);
    }
    public virtual void Update(float dt)
    {
        
    }
    public virtual void Collision(Entity e)
    {
        
    }
    public virtual bool Intersects(Entity e)
    {
        return _origin.X < e._origin.X + e._size.X
            && _origin.X + _size.X > e._origin.X
            && _origin.Y < e._origin.Y + e._size.Y
            && _origin.Y + _size.Y > e._origin.Y;
    }

    public void Draw(SpriteBatch _spriteBatch)
    {
        //Main square
        _spriteBatch.Draw(_pixel, new Rectangle((int)_origin.X, (int)_origin.Y, _size.X, _size.Y), DebugFill);

        //Border
        _spriteBatch.Draw(_pixel, new Rectangle((int)_origin.X, (int)_origin.Y, _size.X, 1), Color.DarkRed);
        _spriteBatch.Draw(_pixel, new Rectangle((int)_origin.X, (int)_origin.Y + _size.Y - 1, _size.X, 1), Color.DarkRed);
        _spriteBatch.Draw(_pixel, new Rectangle((int)_origin.X, (int)_origin.Y, 1, _size.Y), Color.DarkRed);
        _spriteBatch.Draw(_pixel, new Rectangle((int)_origin.X + _size.X - 1, (int)_origin.Y, 1, _size.Y), Color.DarkRed);

        //Crosshair
        // _spriteBatch.Draw(_pixel, new Rectangle((int)_origin.X, (int)_origin.Y-crosshairSize/2, 1, crosshairSize), Color.White); 
        // _spriteBatch.Draw(_pixel, new Rectangle((int)_origin.X-crosshairSize/2, (int)_origin.Y, crosshairSize, 1), Color.White); 
    }
}

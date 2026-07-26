using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Input;
using Sgg;

class Player : Creature
{
    
    public Player(ContentManager content, int x = 0, int y = 0, int w = 100, int h = 100) : base(content, x, y, w, h)
    {
    }

    public void InputUpdate(InputBuffer ib)
    {
        if(ib.IsTapped(Keys.W) && IsGrounded)
        {
            Jump();
        }
        if(ib.IsTapped(Keys.Space))
        {
            Attack();
        }

        if(Keyboard.GetState().IsKeyDown(Keys.W) && _velocity.Y < 0)
        {
            _gravityScale=true;
        }
        else
        {
            _gravityScale=false;
        }

        bool walkLeft = Keyboard.GetState().IsKeyDown(Keys.A);
        bool walkRight = Keyboard.GetState().IsKeyDown(Keys.D);
        if(walkLeft)
        {
            WalkLeft();
        }
        else if(walkRight)
        {
            WalkRight();
        }

    } 
}

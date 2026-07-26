using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Sgg;

public class Game1 : Game
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;

    private SpriteFont _spriteFont;
    private MouseState _prevMouse;
    private InputBuffer inputBuffer;

    Player e;
    Camera camera;
    List<Entity> entityList=new List<Entity>();
    List<Creature> creatureList=new List<Creature>();
    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1024,
            PreferredBackBufferHeight = 800
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true; 
    }

    protected override void Initialize()
    {

        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        
        DebugReset();

        _spriteFont = Content.Load<SpriteFont>("Font");
    }
    void DebugReset()
    {
        WorldSettings.Load();
        inputBuffer=new InputBuffer(
            new Keys[]{Keys.W, Keys.A, Keys.S, Keys.D, Keys.Space, Keys.N, Keys.M}
        );

        creatureList=new List<Creature>();
        entityList = new List<Entity>();
        e = new Player(Content);
        e._size = new Point(40,60);
        entityList.Add(e);
        creatureList.Add(e);

        var x = new Creature(Content){_origin=new Vector2(150,0), _size=new Point(40,61)}; 
        entityList.Add(x); 
        creatureList.Add(x); 
        camera = new Camera(GraphicsDevice, e);

        entityList.Add(new Entity(Content){_origin=new Vector2(15,251), _size=new Point(500,10)}); 
        entityList.Add(new Entity(Content){_origin=new Vector2(0,200), _size=new Point(100,100)}); 
        entityList.Add(new Entity(Content){_origin=new Vector2(400,200), _size=new Point(100,100)}); 
    }

    protected override void Update(GameTime gameTime)
    {
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
            Exit();
            
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds; 

        // --- Input ---
        inputBuffer.Update(dt);

        // --- Debug: Click to spawn Entity ---
        MouseState mouse = Mouse.GetState();
        if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
        {
            int worldX = mouse.X / 2;
            int worldY = mouse.Y / 2;
            entityList.Add(new Entity(Content) { _origin = new Vector2(worldX, worldY), _size = new Point(100, 100) });
        }
        _prevMouse = mouse;

        if(Keyboard.GetState().IsKeyDown(Keys.M))
        {
            DebugReset();
        }
        if(inputBuffer.IsTapped(Keys.N))
        {
            camera.track = !camera.track;
        }


        e.InputUpdate(inputBuffer);

        // --- Physics Update ---
        for (int i = 0; i < creatureList.Count; i++)
        {
            creatureList[i].Update(dt);
        }

        // --- Collision Detection ---
        List<Tuple<Entity, Entity>> entityCollisions=new List<Tuple<Entity, Entity>>();
        for (int i = 0; i < entityList.Count; i++) 
        {
            for (int j = i + 1; j < entityList.Count; j++)
            { 
                if(entityList[i].Intersects(entityList[j])) // Broad-phase: AABB overlap test
                {
                    entityCollisions.Add(new Tuple<Entity, Entity>(entityList[i], entityList[j]));
                } 
            }
        }

        // --- Collision Resolution ---
        foreach(Tuple<Entity, Entity> tp in entityCollisions)
        {
            tp.Item1.Collision(tp.Item2);
        }
 

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);

        _spriteBatch.Begin(SpriteSortMode.Deferred, null, SamplerState.PointClamp, null, null, null, camera.ViewMatrix);
        
        foreach(Entity e in entityList)
        {
            e.Draw(_spriteBatch);
        } 


        Vector2 pos = e._origin;
        string text = $"X: {pos.X}\nY: {pos.Y}\nvX: {e._velocity.X}\nvY: {e._velocity.Y}\nGnd: {e.IsGrounded}\nSt: {e.CurrentState.Type}\nF: {e.CurrentState.FrameCount}";


        _spriteBatch.End();
        _spriteBatch.Begin(SpriteSortMode.Deferred, null, SamplerState.PointClamp, null, null, null, Matrix.CreateTranslation(1,1,1));
        _spriteBatch.DrawString(_spriteFont, text, new Vector2(5,5), Color.White);
        _spriteBatch.End();

        base.Draw(gameTime);
    }
}

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Sgg;

public class Creature : Entity
{
    public bool IsGrounded = false;
    protected bool _gravityScale = false;
    public Vector2 _velocity = new Vector2(0);
    public CreatureState CurrentState { get; private set; }
    public CreatureStates States { get; private set; }

    public Creature(ContentManager content, int x = 0, int y = 0, int w = 100, int h = 100) : base(content, x, y, w, h)
    {
        States = new CreatureStates(this);
        CurrentState = States.IdleState;
    }
    public Color DebugColor(CreatureState s)
    {
        return s.Type switch
        {
            CreatureStateType.Idle => Color.Gray,
            CreatureStateType.Walking => Color.Blue,
            CreatureStateType.Jumping => Color.Green,
            CreatureStateType.Attacking => Color.DarkGoldenrod,
            _ => Color.Black
        };
    }
    public override void Update(float dt)
    {
        if(CurrentState.Type!=CreatureStateType.Attacking)
        {
            
        // Apply gravity
        if (Math.Abs(_velocity.Y) < WorldSettings.Instance.MaxFallSpeed)
        {
            _velocity.Y += WorldSettings.Instance.Gravity * (_gravityScale ? 0.35f : 1) * dt;
        }

        // Apply velocity
        _origin.X += _velocity.X * dt;
        _origin.Y += _velocity.Y * dt;

        // Apply friction (physics only)
        if (IsGrounded)
        {
            _velocity.X += -Math.Sign(_velocity.X) * WorldSettings.Instance.Friction;
            if (Math.Abs(_velocity.X) <= 10)
                _velocity.X = 0;
        }

        // Cap running speed to a max limit
        if (Math.Abs(_velocity.X) > WorldSettings.Instance.MaxRunSpeed)
        {
            _velocity.X = Math.Sign(_velocity.X) * WorldSettings.Instance.MaxRunSpeed;
        }
        }

        EvaluateState();

        IsGrounded = false;
        StateUpdate(dt);
    }

    private void EvaluateState()
    {
        if (IsGrounded)
        {
            if (_velocity.X == 0)
                ChangeState(States.IdleState);
            else
                ChangeState(States.WalkState);
        }
        else if (_velocity.Y > 0)
        {
            ChangeState(States.JumpState, true);
        }
    }

    public void StateUpdate(float dt)
    {
        CurrentState.Tick();

        DebugFill = DebugColor(CurrentState);
    }
    public void WalkLeft()
    {
        ChangeState(States.WalkState);
        if (CurrentState.CanMove)
        {
            _velocity.X += -WorldSettings.Instance.Acceleration;
        }
    }

    public void WalkRight()
    {
        ChangeState(States.WalkState);
        if (CurrentState.CanMove)
        {
            _velocity.X += WorldSettings.Instance.Acceleration;
        }
    }
    public void Jump()
    {
        ChangeState(States.JumpState);
    }
    public void Attack()
    {
        ChangeState(States.AttackState);
    }


    public void ChangeState(CreatureState newState, bool skipTrans=false)
    {
        if(newState.Type != CurrentState.Type && newState.CheckAllowed() && (CurrentState.CanInterrupt || CurrentState.IsExpired))
        {
            CurrentState = newState;
            if (!skipTrans)
            {
            CurrentState.Enter();
                
            }
        }
    }
    public override void Collision(Entity colEntity)
    {
        float overlapLeft = (_origin.X + _size.X) - colEntity._origin.X;
        float overlapRight = (colEntity._origin.X + colEntity._size.X) - _origin.X;
        float overlapTop = (_origin.Y + _size.Y) - colEntity._origin.Y;
        float overlapBottom = (colEntity._origin.Y + colEntity._size.Y) - _origin.Y;

        float minX = overlapLeft < overlapRight ? -overlapLeft : overlapRight;
        float minY = overlapTop < overlapBottom ? -overlapTop : overlapBottom;

        Creature other = colEntity as Creature;

        if (other != null)
        {
            float rejectSpeed = WorldSettings.Instance.CreaturePushForce * 0.5f;
            _velocity.X += Math.Sign(minX) * rejectSpeed;
            other._velocity.X -= Math.Sign(minX) * rejectSpeed;

            if (CheckGrounded(colEntity))
            {
                //IsGrounded = true;
            }
        }
        else
        {
            if (Math.Abs(minX) < Math.Abs(minY))
            {
                _origin.X += minX;
                _velocity.X = 0;
            }
            else
            {
                _origin.Y += minY;
                _velocity.Y = 0;

                if (CheckGrounded(colEntity))
                {
                    IsGrounded = true;
                }
            }
        }

        base.Collision(colEntity);
    }

    public bool CheckGrounded(Entity p)
    {
        Entity probe = new Entity(
            (int)_origin.X + 2,
            (int)_origin.Y + _size.Y,
            _size.X - 4,
            4);
        if (probe.Intersects(p)) return true;
        return false;
    }
}

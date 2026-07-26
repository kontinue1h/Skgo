using System;

namespace Sgg;

public enum CreatureStateType
{
    Idle,
    Walking,
    Jumping,
    Attacking
}

public class CreatureState
{
    public CreatureStateType Type { get; protected set; }
    public int Duration { get; protected set; } = -1;
    public int FrameCount { get; private set; }
    public Creature _creature;
    public bool IsLooping => Duration < 0;
    public bool IsExpired => Duration >= 0 && FrameCount <=0 ;
    public float Progress => Duration <= 0 ? 0f : Math.Clamp((float)FrameCount / Duration, 0f, 1f);

    public bool CanMove = true;
    public bool CanInterrupt=true;
    public CreatureState(Creature c)
    {
        _creature = c;
    }

    public virtual bool CheckAllowed()
    {
        return true;
    }

    public virtual void Enter()
    {
        FrameCount=Duration;
    }

    public virtual void Tick()
    {
        if (Duration >= 0)
        {
            
            FrameCount--;
        }
        if(FrameCount<=0)
        {
            NextState();
        }
    }

    public virtual void NextState()
    {
        //_creature.ChangeState(_creature.States.IdleState);
    }

    public void Reset()
    {
        FrameCount = 0;
    }
}

public class CreatureStates
{
    public IdleState IdleState { get; }
    public WalkState WalkState { get; }
    public JumpState JumpState { get; }
    public AttackState AttackState { get; }

    public CreatureStates(Creature c)
    {
        IdleState = new IdleState(c);
        WalkState = new WalkState(c);
        JumpState = new JumpState(c);
        AttackState = new AttackState(c);
    }
}

public class IdleState : CreatureState
{
    public IdleState(Creature c) : base(c)
    {
        Type = CreatureStateType.Idle;
        CanMove = false;
    }
}

public class WalkState : CreatureState
{

    public WalkState(Creature c) : base(c)
    {
        Type = CreatureStateType.Walking;
    }

    public override bool CheckAllowed()
    {
        if (_creature.IsGrounded)
        {
            return true;
        }

        return false;
    }
}

public class JumpState : CreatureState
{
    public JumpState(Creature c) : base(c)
    {
        Type = CreatureStateType.Jumping;
    }

    public override bool CheckAllowed()
    {
        if (_creature.IsGrounded || _creature._velocity.Y > 0)
        {
            return true;
        }

        return false;
    }

    public override void Enter()
    {
        _creature._velocity.Y = -WorldSettings.Instance.JumpForce;
        _creature.IsGrounded = false;
        base.Enter();
    }
}
public class AttackState : CreatureState
{
    public AttackState(Creature c) : base(c)
    {
        Type = CreatureStateType.Attacking;
        CanMove=false;
        CanInterrupt=false;
        Duration=11;
    }
    public override void Enter()
    {
        if(_creature.IsGrounded)
        {
            _creature._velocity.X = 0;
        }
        base.Enter();
    }
    public override void NextState()
    {
        _creature.ChangeState(_creature.States.IdleState);
    }
}


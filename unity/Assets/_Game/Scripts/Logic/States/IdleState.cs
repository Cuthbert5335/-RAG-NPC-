using FPSDemo.Input;

namespace FPSDemo.Logic
{
    public class IdleState: State
    {
        public IdleState(Entity entity) : base(entity) { }
        public override void Enter()
        {
            
        }

        public override void Step(InputCmd input, float deltaTime)
        {
            entity.Gravity(deltaTime);
            entity.SnapToGround(entity.snapForce);
            entity.Jump(input,deltaTime);
            entity.Fall();
            // D-03 配套：落地切进 Idle 时可能带一点残余水平速度，
            // Idle 不调 Accelerate，不兜底就会「落地后缓慢漂移」。
            entity.Decelerate(deltaTime);
            if (input.moveDirection.sqrMagnitude > 0.01f)
            {
                entity.stateMachine.Change<WalkState>();
                return;
            }
            // 按住下蹲 → 切 Crouch
            if (input.crouchHeld)
            {
                entity.stateMachine.Change<CrouchState>();
                return;
            }

            
        }

        public override void Exit()
        {
            
        }
    }
}
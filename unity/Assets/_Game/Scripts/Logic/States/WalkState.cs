using FPSDemo.Input;
using UnityEngine;
namespace FPSDemo.Logic
{
    public class WalkState : State
    {
        public WalkState(Entity entity) : base(entity) { }

        public override void Enter()
        {
            
        }
        public override void Step(InputCmd input, float deltaTime)
        {
            entity.Gravity(deltaTime);
            entity.SnapToGround(entity.snapForce);
            entity.Jump(input, deltaTime);
                // 奔跑判断：按住 Shift 用 runSpeed，否则用 moveSpeed
            entity.Accelerate(input.moveDirection, input.runHeld, deltaTime);
            if (entity.lateralVelocity.sqrMagnitude < 0.01f&&input.moveDirection.sqrMagnitude <= 0.01f)
            {
                    entity.stateMachine.Change<IdleState>();
            }
            if (input.crouchHeld)
            {
                entity.stateMachine.Change<CrouchState>();
                return;
            }

            
            entity.Fall();
        }
        public override void Exit()
        {
            
        }
        
    }
}

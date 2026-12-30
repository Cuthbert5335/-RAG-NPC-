using FPSDemo.Input;
using UnityEngine;
namespace FPSDemo.Logic
{
    public class FallState:State
    {
        public FallState(Entity entity) : base(entity) { }
        public override void Enter()
        {
            
        }

        public override void Step(InputCmd input, float deltaTime)
        {
            entity.Gravity(deltaTime);
            entity.SnapToGround(entity.snapForce);
            entity.Jump(input, deltaTime);
            // 正确写法：高层方法内部自动用 airAcceleration
            entity.Accelerate(input.moveDirection, false, deltaTime);
           if (entity.isGrounded&& entity.verticalVelocity.y <= 0)
           {
               if (entity.lateralVelocity.sqrMagnitude > 0.01f)
               {
                   entity.stateMachine.Change<WalkState>();
               }
               else
               {
                   entity.stateMachine.Change<IdleState>();
               }
           }
        }

        public override void Exit()
        {
            
        }
    }
}
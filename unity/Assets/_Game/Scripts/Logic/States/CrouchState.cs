using FPSDemo.Input;
using UnityEngine;
namespace FPSDemo.Logic
{
    public class CrouchState:State
    {
        public CrouchState(Entity entity) : base(entity) { }
        public override void Enter()
        {
            entity.crouching = true;
        }

        public override void Step(InputCmd input, float deltaTime)
        {
            entity.Gravity(deltaTime);
            entity.SnapToGround(entity.snapForce);
            entity.Jump(input,deltaTime);
            entity.Accelerate(input.moveDirection, false, deltaTime);
            entity.Fall();
            if (!input.crouchHeld)
            {
                entity.stateMachine.Change<IdleState>();
            }
        }

        public override void Exit()
        {
            entity.crouching = false;
        }
    }
}
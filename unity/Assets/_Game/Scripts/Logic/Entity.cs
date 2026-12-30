using FPSDemo.Input;
using UnityEngine;

namespace FPSDemo.Logic
{
    public class Entity : EntityBase
    {
        public StateMachine stateMachine;

        // ===== 高层封装：根据状态自动选参数 =====
        // direction：世界空间移动方向
        // runHeld：是否按住奔跑键
        // deltaTime：每帧时间
        public virtual void Accelerate(Vector3 direction, bool runHeld, float deltaTime)
        {
            // 地面用地面加速度，空中用空中加速度
            float accel = isGrounded ? acceleration : airAcceleration;
            // 按住奔跑用 runSpeed，否则用 moveSpeed
            float topSpeed = crouching ? crouchSpeed : (runHeld ? runSpeed : moveSpeed);

            // 调 EntityBase 的底层方法
            Accelerate(direction, turningDrag, accel, topSpeed, deltaTime);
        }

        public virtual void Jump(InputCmd input, float deltaTime)
        {
            // 1. 土狼计时器：在地上时重置，离开后递减
            if (isGrounded)
                coyoteTimer = coyoteTime;
            else if (coyoteTimer > 0)
                coyoteTimer -= deltaTime;

            // 2. 跳跃缓冲计时器：每帧递减
            if (jumpBufferTimer > 0)
                jumpBufferTimer -= deltaTime;

            // 3. 按跳跃 → 刷新缓冲
            if (input.jumpPressed)
                jumpBufferTimer = jumpBufferTime;

            // 4. 可以跳（地上或土狼时间内）且有缓冲 → 跳
            if (canJump && jumpBuffered&& velocity.y <= 0)
            {
                verticalVelocity = Vector3.up * jumpForce;
                coyoteTimer = 0;       // 消耗土狼时间
                jumpBufferTimer = 0;   // 消耗缓冲
                stateMachine.Change<FallState>();
            }
        }


        public void Fall()
        {
            if (!isGrounded)
            {
                stateMachine.Change<FallState>();
            }
        }


    }

}
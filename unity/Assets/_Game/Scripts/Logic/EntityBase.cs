using UnityEngine;

namespace FPSDemo.Logic
{
    public class EntityBase
    {
        public Vector3 velocity {get; set; }

        public bool isGrounded=false;
        public float jumpForce;
        public float maxFallSpeed;
        public float snapForce;
        public float moveSpeed ;      
        public float runSpeed ;         
        public float acceleration ;     
        public float deceleration ;
        public float turningDrag;
        public float airAcceleration;
        public bool crouching;
        public float crouchSpeed;
        public float crouchHeight;
        public float coyoteTimer;    // 土狼计时器
        public float jumpBufferTimer; // 跳跃缓冲计时器
        public float coyoteTime;       // 土狼时间长度（从 SO 拷贝）
        public float jumpBufferTime;   // 缓冲时间长度（从 SO 拷贝）
        public float jumpGravity;
        public float fallGravity;


        // 是否可以跳跃：在地上 或 土狼时间内
        public bool canJump => isGrounded || coyoteTimer > 0;

// 是否有缓冲的跳跃输入
        public bool jumpBuffered => jumpBufferTimer > 0;

        //水平速度
        public Vector3 lateralVelocity
        {
            get{return new Vector3(velocity.x, 0, velocity.z);}
            set{velocity = new Vector3(value.x, velocity.y, value.z);}
        }
        //垂直速度
        public Vector3 verticalVelocity
        {
            get{return new Vector3(0, velocity.y, 0);}
            set{velocity = new Vector3(velocity.x, value.y, velocity.z);}
        }
        //应用重力
        public virtual void Gravity(float deltaTime)
        {
            if (!isGrounded && verticalVelocity.y > maxFallSpeed)
            {
                // 上升用小重力，下降用大重力
                float currentGravity = verticalVelocity.y > 0 ? jumpGravity : fallGravity;
                var speed = verticalVelocity.y;
                speed+=currentGravity*deltaTime;
                speed=Mathf.Max(speed,maxFallSpeed);
                verticalVelocity=new Vector3(0,speed,0);
            }
        }
        //贴地吸附
        public virtual void SnapToGround(float Force)
        {
            if (isGrounded && verticalVelocity.y <= 0)
            {
                verticalVelocity = Vector3.down * Force;
            }
        }
        // 水平加速：把 lateralVelocity 从当前值平滑加速到 direction * targetSpeed
        // direction：世界空间的移动方向（归一化）
        // targetSpeed：目标速度大小（走=5，跑=8）
        // deltaTime：每帧时间
        public virtual void Accelerate(Vector3 direction, float turningDrag, float acceleration, float topSpeed, float deltaTime)
        {
          
                if (direction.sqrMagnitude <= 0.01f)
                {
                    Decelerate(deltaTime);
                    return;
                }
            
            // 1. 把当前水平速度投影到目标方向上
            //    speed = 当前速度在新方向上的"投影长度"
            float speed = Vector3.Dot(direction, lateralVelocity);

            // 2. 把当前水平速度拆成两部分：
            //    velocity = 目标方向上的分量（比如"向前"的残留速度）
            //    turningVelocity = 垂直于目标方向的分量（转向时的惯性残留）
            Vector3 velocity = direction * speed;
            Vector3 turningVelocity = lateralVelocity - velocity;
            // 3. 目标方向上的速度：加速到 targetSpeed
            //    如果当前速度没到极速，或者在往回走（speed < 0），就加速
            if (lateralVelocity.magnitude < topSpeed || speed < 0)
            {
                speed += acceleration * deltaTime;
                speed = Mathf.Clamp(speed, -topSpeed, topSpeed);
            }

            // 4. 转向残留：用 turningDrag 平滑减到 0
            float turningDelta = turningDrag * deltaTime;
            turningVelocity = Vector3.MoveTowards(turningVelocity, Vector3.zero, turningDelta);

            // 5. 合成最终水平速度
            lateralVelocity = direction * speed + turningVelocity;
        }
        //减速
        public void Decelerate(float deltaTime)
        {
            Vector3 current = lateralVelocity;
            Vector3 newVelocity = Vector3.MoveTowards(current, Vector3.zero, deceleration * deltaTime);
            lateralVelocity = newVelocity;
        }
    }
    
}
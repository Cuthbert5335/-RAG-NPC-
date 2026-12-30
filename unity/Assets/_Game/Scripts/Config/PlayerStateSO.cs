using UnityEngine;

namespace FPSDemo.Config
{
    [CreateAssetMenu(fileName = "PlayerStats", menuName = "FPSDemo/Config/Player Stats")]
    public class PlayerStateSO: ScriptableObject
    {
        public float jumpForce=8f;        //跳跃力量
        public float maxFallSpeed=-30f;   //最大下坠速度
        public float snapForce=2f;        //吸地力量
        public float moveSpeed = 5f;        // 走路速度（米/秒）
        public float runSpeed = 8f;         // 奔跑速度（米/秒）
        public float acceleration = 20f;     // 加速度（越大启动越快）
        public float deceleration = 25f;     // 减速度（越大停得越快）
        public float turningDrag = 30f;   // 转向阻力（越大转向越快，0=瞬间转向）
        public float airAcceleration = 8f;  // 空中加速度（比地面小，体现惯性）
        public float crouchSpeed = 2f;
        public float crouchHeight = 1f;
        [Header("鼠标视角")]
        public float mouseSensitivity = 500f;   // 鼠标灵敏度
        public float pitchLimit = 90f;            // 上下视角限制（度）
        [Header("跳跃手感")]
        public float coyoteTime = 0.1f;       // 土狼时间（秒）
        public float jumpBufferTime = 0.1f;   // 跳跃缓冲时间（秒）
        [Header("可变重力")]
        public float jumpGravity = -15f;   // 上升时重力（小一点，跳得轻盈）
        public float fallGravity = -25f;   // 下降时重力（大一点，落得快）



        
    }
}
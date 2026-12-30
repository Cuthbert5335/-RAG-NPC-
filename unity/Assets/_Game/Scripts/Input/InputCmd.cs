using UnityEngine;

namespace FPSDemo.Input
{
    public struct InputCmd
    {
        public Vector2 moveAxis;
        public Vector3 moveDirection;  // 相机空间转换后的世界方向
        public Vector2 lookAxis;       // 鼠标移动量
        public bool jumpPressed;
        public bool jumpReleased;
        public bool crouchHeld;
        public bool runHeld;
        public bool firePressed;  // 按下的那一帧（单发武器用：手枪/狙击）
        public bool fireHeld;     // 持续按住（连发武器用：步枪/冲锋枪）
        public bool reloadPressed;  // 按下 R 的那一帧
        public bool aimHeld; // 按住鼠标右键（瞄准是持续状态，用 Held 不用 Pressed）
        public bool PausePressed;
        public bool switchNext;  // 滚轮向上：切下一把武器（ScrollWheel delta.y > 0）
        public bool switchPrev;  // 滚轮向下：切上一把武器（ScrollWheel delta.y < 0）




    }
}
using UnityEngine;
using UnityEngine.InputSystem;

namespace FPSDemo.Input
{
    public class PlayerInput: MonoBehaviour
    {
        // 输入动作资源（在 Input System 中配置的 InputActionAsset）
        public InputActionAsset actions;
        protected InputAction  m_move;
        protected InputAction  m_jump;
        protected InputAction  m_crouch;
        protected InputAction  m_run;
        protected Camera m_camera;
        protected InputAction m_look;
        protected InputAction m_fire;
        protected InputAction m_reload;
        protected InputAction m_aim;
        protected InputAction m_pause;
        protected InputAction m_switchWeapon;   // 滚轮：切换武器（m_ = member 成员变量）




        
        
        /// <summary>
        /// 缓存 InputActionAsset 中的各类输入动作，避免每次查询时查找开销。
        /// </summary>
        protected virtual void CacheActions()
        {
            m_move=actions["Move"];
            m_jump=actions["Jump"];
            m_crouch=actions["Crouch"];
            m_run = actions["Run"];
            m_look=actions["Look"];
            m_fire=actions["Fire"];
            m_reload=actions["Reload"];
            m_aim=actions["Aim"];
            m_pause = actions["Pause"];
            m_switchWeapon = actions["SwitchWeapon"];   // 从资产里缓存动作引用

        }

        public void OnEnable() => actions?.Enable();
        public void OnDisable() => actions?.Disable();

        protected virtual void Awake()
        {
            CacheActions();
            m_camera = Camera.main;
        }

        public InputCmd GetInputCmd()
        {
            Vector2 moveAxis = m_move.ReadValue<Vector2>();
            // 滚轮方向：y > 0 上滚切下一把，y < 0 下滚切上一把
            var scrollY = m_switchWeapon.ReadValue<Vector2>().y;

    
            // 把 WASD 输入转成世界空间方向（相对于相机）
            Vector3 moveDirection = Vector3.zero;
            if (moveAxis.sqrMagnitude > 0.01f)
            {
                Vector3 direction = new Vector3(moveAxis.x, 0, moveAxis.y);
                Quaternion rotation = Quaternion.AngleAxis(m_camera.transform.eulerAngles.y, Vector3.up);
                moveDirection = (rotation * direction).normalized;
            }
            return new InputCmd
            {
                moveAxis = moveAxis,             
                moveDirection = moveDirection,   
                jumpPressed = m_jump.WasPressedThisFrame(),
                jumpReleased = m_jump.WasReleasedThisFrame(),
                crouchHeld = m_crouch.IsPressed(),
                runHeld =  m_run.IsPressed(),
                lookAxis = m_look.ReadValue<Vector2>(),
                firePressed = m_fire.WasPressedThisFrame(),//一帧检测 狙击枪
                fireHeld = m_fire.IsPressed(),//长按
                reloadPressed = m_reload.WasPressedThisFrame(),
                aimHeld = m_aim.IsPressed(),
                PausePressed = m_pause.WasPressedThisFrame(),
                switchNext = scrollY > 0.01f,    // 上滚（0.01 阈值滤掉微小抖动）
                switchPrev = scrollY < -0.01f,   // 下滚


            };
        }
    }
}
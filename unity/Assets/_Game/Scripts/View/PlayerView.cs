using System;
using UnityEngine;
using FPSDemo.Logic;
using FPSDemo.Input;
using FPSDemo.Config;
using FPSDemo.Configs;
using FPSDemo.Logic.Config;
using FPSDemo.View.UI.Core;
using FPSDemo.View.UI.Windows;
using Random = UnityEngine.Random;


namespace FPSDemo.View
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInput))]
    public class PlayerView: MonoBehaviour
    {
        private CharacterController m_controller;   // 执行移动
        private PlayerInput m_input;                // 采集输入
        public PlayerStateSO m_playerStats;          // 数值配置（Inspector 里拖入）
        private Entity m_entity;
        private StateMachine m_stateMachine;
        private float m_groundCheckDistance = 0.1f;
        private float m_groundCheckRadius = 0.3f;
        private Camera m_camera;           // 主相机
        private float m_yaw;                // 水平角度（左右转）
        private float m_pitch;              // 垂直角度（上下看）
        [SerializeField] private WeaponSO[] m_weaponConfigs;  // 武器配置
        private Weapon m_weapon;                            // 武器逻辑
        private WeaponInventory m_inventory;                // 武器库存：管理多武器 
        private HUDController m_hudController;              // 当前 HUD 控制器：切换时 Dispose 
        private float m_recoilPitch;  // 垂直后坐力偏移
        private float m_recoilYaw;    // 水平后坐力偏移
        private bool m_isAiming;       // 是否正在瞄准
        private float m_defaultFov;    // 默认 FOV（启动时记录）

        [Header("特效预制体")]
        [SerializeField] private GameObject m_muzzleFlashPrefab;  // 枪口火花
        [SerializeField] private GameObject m_hitEffectPrefab;     // 命中特效

        private ObjectPool<GameObject> m_muzzleFlashPool;
        private ObjectPool<GameObject> m_hitEffectPool;
        [SerializeField] private HUD m_hud;  // HUD 引用
        public event Action OnPauseRequested;   
        public bool IsPaused { get; set; }      
        [SerializeField] private SfxPlayer m_sfx;        // 场景里拖入
        [SerializeField] private AudioClip m_hitSfx;     // 命中音效
        // 字段：顺序必须和 m_weaponConfigs 一致
        [SerializeField] private WeaponView[] m_weaponViews;
        private WeaponView m_currentView;




        
        
        void Awake()
        {
            
            //相机初始化
            m_camera = Camera.main;
            // 初始角度用当前玩家的旋转
            m_yaw = transform.eulerAngles.y;
            m_pitch = 0f;


            // 获取引擎组件
            m_controller = GetComponent<CharacterController>();
            m_input = GetComponent<PlayerInput>();

            // 创建 Logic 层对象（纯 C#，不挂在 GameObject 上）
            m_entity = new Entity();
            m_stateMachine = new StateMachine();
            m_entity.stateMachine = m_stateMachine;
            
            // 逐把创建武器：每把按自己的 id 从 Lua（兜底 SO）拿数据
            var weapons = new Weapon[m_weaponConfigs.Length];
            for (int i = 0; i < m_weaponConfigs.Length; i++)
                weapons[i] = new Weapon(GetWeaponData(i));

            m_inventory = new WeaponInventory(weapons, 0);      // 组装库存，从第 0 把开始
            m_inventory.OnWeaponChanged += OnWeaponChanged;     // 订阅切换事件
            m_inventory.Equip(0);                               // 装备第一把 → 触发首次 HUD 绑定
            LuaConfigLoader.OnConfigReloaded += OnWeaponConfigReloaded;   // 订阅热重载

            



            // 从 SO 拷贝数值到 Entity（桥梁：Config → Logic）
            m_entity.jumpForce = m_playerStats.jumpForce;
            m_entity.maxFallSpeed = m_playerStats.maxFallSpeed;  
            m_entity.snapForce = m_playerStats.snapForce;        
            m_entity.moveSpeed = m_playerStats.moveSpeed;
            m_entity.runSpeed = m_playerStats.runSpeed;
            m_entity.acceleration = m_playerStats.acceleration;
            m_entity.deceleration = m_playerStats.deceleration;
            m_entity.turningDrag = m_playerStats.turningDrag;
            m_entity.airAcceleration = m_playerStats.airAcceleration;
            m_entity.crouchSpeed = m_playerStats.crouchSpeed;
            m_entity.crouchHeight = m_playerStats.crouchHeight;
            m_entity.coyoteTime = m_playerStats.coyoteTime;
            m_entity.jumpBufferTime = m_playerStats.jumpBufferTime;
            m_entity.jumpGravity = m_playerStats.jumpGravity;
            m_entity.fallGravity = m_playerStats.fallGravity;
            m_defaultFov = m_camera.fieldOfView;

            // 枪口火花池：创建逻辑是 Instantiate 预制体后禁用
            m_muzzleFlashPool = new ObjectPool<GameObject>(() =>
            {
                GameObject obj = Instantiate(m_muzzleFlashPrefab);
                obj.SetActive(false);
                return obj;
            });

            // 命中特效池
            m_hitEffectPool = new ObjectPool<GameObject>(() =>
            {
                GameObject obj = Instantiate(m_hitEffectPrefab);
                obj.SetActive(false);
                return obj;
            });
            
            // 注册状态
            m_stateMachine.AddState(new IdleState(m_entity));
            m_stateMachine.AddState(new FallState(m_entity));
            m_stateMachine.AddState(new WalkState(m_entity));
            m_stateMachine.AddState(new CrouchState(m_entity));


            // 默认进入 Idle
            m_stateMachine.Change<IdleState>();
        }
        private void Start()
        {
            // 非当前武器的先收起来，否则两把枪会重叠显示
            for (int i = 0; i < m_weaponViews.Length; i++)
                if (i != m_inventory.CurrentIndex) m_weaponViews[i].Hide();

            m_currentView = m_weaponViews[m_inventory.CurrentIndex];
            m_currentView.Show();
            m_currentView.PlayEquip();
        }
        void Update()
        {
            InputCmd input = m_input.GetInputCmd();
            if (input.PausePressed) { OnPauseRequested?.Invoke(); return; } // 切换帧不跑 gameplay
            if (!GameManager.Instance.IsPlaying) return;
            
            // 1. 物理检测
            CheckGround();
            
            // 2. 采集输入
           // InputCmd input = m_input.GetInputCmd();
            // 3. 驱动 Logic 层
            m_stateMachine.Step(input, Time.deltaTime);

            // 4. 执行移动
            m_controller.Move(m_entity.velocity * Time.deltaTime);
            HandleLook(input);
            if (input.switchNext) m_inventory.Next();    // 滚轮上滚 → 下一把
            if (input.switchPrev) m_inventory.Prev();    // 滚轮下滚 → 上一把
            HandleShoot(input);
            HandleHeight();
            HandleAim(input);  

        }
        private void CheckGround()
        {
            Vector3 origin = transform.position - Vector3.up * (m_controller.height * 0.5f - m_controller.radius);
            float distance = m_controller.radius + m_groundCheckDistance;

            if (Physics.SphereCast(origin, m_groundCheckRadius, Vector3.down, out RaycastHit hit, distance))
            {
                if (Vector3.Angle(hit.normal, Vector3.up) < m_controller.slopeLimit)
                {
                    m_entity.isGrounded = true;
                    return;
                }
            }
            m_entity.isGrounded = false;
        }
        private void HandleLook(InputCmd input)
        {
            // 1. 后坐力恢复：每帧向 0 靠近
            m_recoilPitch = Mathf.Lerp(m_recoilPitch, 0f, m_weapon.config.RecoilRecovery * Time.deltaTime);
            m_recoilYaw = Mathf.Lerp(m_recoilYaw, 0f, m_weapon.config.RecoilRecovery * Time.deltaTime);
            

            // 2. 没动鼠标就直接返回（但后坐力还是要恢复，所以放在前面）
            if (input.lookAxis.sqrMagnitude <= 0)
            {
                // 即使没动鼠标，也要应用后坐力
                transform.rotation = Quaternion.Euler(0, m_yaw + m_recoilYaw, 0);
                m_camera.transform.localRotation = Quaternion.Euler(m_pitch + m_recoilPitch, 0, 0);
                return;
            }
            
            // 3. 鼠标输入
            float sensitivity = GameManager.Settings.MouseSensitivity;
            if (m_isAiming)
                sensitivity *= m_weapon.config.AdsSensitivityMultiplier;
            m_yaw += input.lookAxis.x * sensitivity;
            m_pitch -= input.lookAxis.y * sensitivity;
            m_pitch = Mathf.Clamp(m_pitch, -m_playerStats.pitchLimit, m_playerStats.pitchLimit);

            // 4. 应用旋转（鼠标角度 + 后坐力偏移）
            transform.rotation = Quaternion.Euler(0, m_yaw + m_recoilYaw, 0);
            m_camera.transform.localRotation = Quaternion.Euler(m_pitch + m_recoilPitch, 0, 0);
        }
        // 瞄准：按住右键进入，松开退出
        private void HandleAim(InputCmd input)
        {
            m_isAiming = input.aimHeld;

            // FOV 平滑过渡：瞄准时变小，不瞄准时恢复
            float targetFov = m_isAiming ? m_weapon.config.AdsFov : m_defaultFov;
            m_camera.fieldOfView = Mathf.Lerp(m_camera.fieldOfView, targetFov, 10f * Time.deltaTime);
        }



        private void HandleHeight()
        {
            if (m_entity.crouching)
            {
                m_controller.height = m_playerStats.crouchHeight;
                m_controller.center=new Vector3(0,-m_controller.height * 0.5f, 0);
            }
            else
            {
                m_controller.height = 2f;
                m_controller.center = Vector3.zero;
            }
        }

        // 射击入口：更新武器 + 判断输入 + 发射
        private void HandleShoot(InputCmd input)
        {
            m_weapon.Tick(Time.deltaTime);
            // 按 R → 换弹
            if (input.reloadPressed)
                m_weapon.Reload();

            // 连发武器用 fireHeld，按住就连续射
            if (input.fireHeld && m_weapon.Shoot())
            {
                SpawnMuzzleFlash();
                FireRaycast();
                ApplyRecoil();
            }
        }

        // 施加后坐力：射击时调用
        private void ApplyRecoil()
        {
            // 垂直后坐力：固定上跳
            m_recoilPitch -= m_weapon.config.RecoilPitch;
            // 水平后坐力：随机左右偏（-recoilYaw 到 +recoilYaw）
            m_recoilYaw += Random.Range(-m_weapon.config.RecoilYaw, m_weapon.config.RecoilYaw);
        }

// 射线检测：从屏幕中心发射射线，命中则调 OnHit
        private void FireRaycast()
        {
            // ViewportPointToRay：把视口坐标(0.5,0.5=屏幕中心)转成射线
            Ray ray = m_camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));

            if (Physics.Raycast(ray, out RaycastHit hit, m_weapon.config.Range))
            {
                OnHit(hit);
            }
        }

// 命中处理：virtual，以后加特效/伤害时重写
        protected virtual void OnHit(RaycastHit hit)
        {
            SpawnHitEffect(hit.point, hit.normal);
            m_sfx.PlayAt(m_hitSfx, hit.point);           // 在命中点播放，带 3D 衰减
            Target target = hit.collider.GetComponent<Target>();
            if (target != null)
            {
                // 有 Target 组件 → 造成伤害
                target.TakeDamage((int)m_weapon.config.Damage);
            }
            
        }
        //生成枪口火花
        private void SpawnMuzzleFlash()
        {
            GameObject flash = m_muzzleFlashPool.Get();
            flash.SetActive(true);
            Transform muzzle = (m_currentView != null && m_currentView.Muzzle != null)
                ? m_currentView.Muzzle : m_camera.transform;
            flash.transform.position = muzzle.position + muzzle.forward * 0.05f;
            flash.transform.rotation = muzzle.rotation;
            StartCoroutine(ReleaseAfterDelay(flash, m_muzzleFlashPool, 0.05f));
        }
        // 生成命中特效
        private void SpawnHitEffect(Vector3 position, Vector3 normal)
        {
            GameObject flash=m_hitEffectPool.Get();
            flash.SetActive(true);
            flash.transform.position = position;
            flash.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);
            StartCoroutine(ReleaseAfterDelay(flash, m_hitEffectPool, 0.3f));
        }
        
        // 通用：延迟 N 秒后禁用并放回池
        private System.Collections.IEnumerator ReleaseAfterDelay(GameObject obj, ObjectPool<GameObject> pool, float delay)
        {
            yield return new WaitForSeconds(delay);
            obj.SetActive(false);
            pool.Release(obj);
        }
        

        private WeaponData GetWeaponData(int index)
        {
            var so = m_weaponConfigs[index];
            string luaRoot = Application.dataPath + "/_Game/Lua";
            return LuaConfigLoader.GetWeapon(so.weaponId, luaRoot)
                   ?? so.ToData();        // ?? = 兜底 SO
        }
        // 武器切换回调：换武器 + 重绑 HUD（旧的退订，新的订阅）
        private void OnWeaponChanged(Weapon weapon)
        {
            if (m_weapon != null)
            {
                m_weapon.OnReloadStarted  -= HandleReloadStarted;
                m_weapon.OnReloadFinished -= HandleReloadFinished;
            }
            m_currentView?.Hide();
            m_weapon = weapon;                            // View 层的当前武器指向新的
            m_hudController?.Dispose();                   // ?. 旧控制器可能为 null（首次）
            m_hudController = new HUDController(m_weapon); // 新控制器订阅新武器的事件
            m_hud.BindController(m_hudController);         // 交给 HUD 显示
            m_currentView = m_weaponViews[m_inventory.CurrentIndex];
            m_currentView.Show();
            m_currentView.PlayEquip();

            m_weapon.OnReloadStarted  += HandleReloadStarted;
            m_weapon.OnReloadFinished += HandleReloadFinished;

            if (m_weapon.isReloading)                       // 切回来接着换弹
                m_currentView.PlayReload(m_weapon.ReloadRemaining);
        }
        private void HandleReloadStarted()  => m_currentView?.PlayReload(m_weapon.config.ReloadTime);
        private void HandleReloadFinished() { }             // 动作按时间自然结束
        private void OnWeaponConfigReloaded()
        {
            m_inventory.RefreshAll(GetWeaponData);   // 刷全部武器（GetWeaponData 签名正好匹配 Func）
        }
        
        
        private void OnDestroy()
        {
                LuaConfigLoader.OnConfigReloaded -= OnWeaponConfigReloaded;   // 退订热重载
                m_inventory.OnWeaponChanged -= OnWeaponChanged;               // 退订切换事件
                m_weapon.OnReloadStarted  -= HandleReloadStarted;
                m_weapon.OnReloadFinished -= HandleReloadFinished;
                m_hudController?.Dispose();                                   // 退订 HUD 事件
        }

        


        
    }
    
}
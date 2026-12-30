using System;
using FPSDemo.Configs;
using FPSDemo.Logic.Config;

namespace FPSDemo.Logic
{
    public class Weapon
    {
        public WeaponData config;
        public int currentAmmo;        //当前弹匣内剩余子弹数量
        private float m_fireCooldown;  // 射击冷却计时器
        public bool isReloading;      // 是否正在换弹
        private float m_reloadTimer;  // 换弹计时器
        // 事件：弹药变化时触发（参数：当前弹药, 弹夹容量）
        public event Action<int, int> OnAmmoChanged;
        public event Action OnReloadStarted;
        public event Action OnReloadFinished;
        public float ReloadRemaining => isReloading ? (m_reloadTimer > 0f ? m_reloadTimer : 0f) : 0f;


        public Weapon(WeaponData config)
        {
            this.config = config;
            currentAmmo = config.MagSize;
        }

        // ===== 底层：纯数据更新 =====
        // Tick：每帧调用，冷却倒计时
        public virtual void Tick(float deltaTime)
        {
            if (m_fireCooldown > 0)
                m_fireCooldown -= deltaTime;
            // 换弹计时
            if (isReloading)
            {
                m_reloadTimer -= deltaTime;
                if (m_reloadTimer <= 0)
                {
                    FinishReload();
                }
            }
        }
        // 开始换弹
        public virtual void Reload()
        {
            // 已经在换弹 / 子弹已满 / 没有备用弹 → 不换
            if (isReloading || currentAmmo == config.MagSize) return;
    
            isReloading = true;
            m_reloadTimer = config.ReloadTime;
            OnReloadStarted?.Invoke();

            
        }

       // 换弹完成（private，外部不能直接调）
        private void FinishReload()
        {
            currentAmmo = config.MagSize;
            isReloading = false;
            OnAmmoChanged?.Invoke(currentAmmo, config.MagSize);
            OnReloadFinished?.Invoke();
        }

        // ===== 底层：纯判断 =====
        // CanShoot：冷却结束且有子弹
        public virtual bool CanShoot()
        {
            return !isReloading && m_fireCooldown <= 0 && currentAmmo > 0;
        }
        
        // 内部自动判断 CanShoot，成功则消耗子弹+设置冷却
        public virtual bool Shoot()
        {
            if (!CanShoot()) return false;
            currentAmmo--;
            m_fireCooldown = 1f / config.FireRate;  // 射速转冷却：10发/秒 = 0.1秒/发
            OnAmmoChanged?.Invoke(currentAmmo, config.MagSize);
            return true;
        }
        // 底层：运行时替换配置（热重载用），弹容变化时 clamp 弹药不超上限
        public void SetConfig(WeaponData newConfig)
        {
            config = newConfig;
            if (currentAmmo > newConfig.MagSize)
                currentAmmo = newConfig.MagSize;          // 新弹容更小时不超上限
            OnAmmoChanged?.Invoke(currentAmmo, config.MagSize);   // 刷新 HUD
        }

    }
}
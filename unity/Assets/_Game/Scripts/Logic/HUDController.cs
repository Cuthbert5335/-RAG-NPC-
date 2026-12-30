using System;

namespace FPSDemo.Logic
{
    /// <summary>
    /// HUD 控制器：订阅数据源、格式化显示数据、负责退订
    /// 独立类：不挂 GameObject，不碰 UI 组件，可单测
    /// </summary>
    public class HUDController
    {
        // 输出事件：格式化好的显示文本 → View 订阅它更新 UI
        public event Action<string> OnAmmoTextChanged;

        private readonly Weapon m_weapon;

        public HUDController(Weapon weapon)
        {
            m_weapon = weapon;
            m_weapon.OnAmmoChanged += OnAmmoChanged;
        }
        // 刷新：把当前弹药值重新输出一次（绑定完成后调用 → 立即显示）
        public void Refresh()
        {
            OnAmmoTextChanged?.Invoke($"{m_weapon.currentAmmo} / {m_weapon.config.MagSize}");
        }
        // 数据源回调：只做格式化（逻辑），不碰 UI
        private void OnAmmoChanged(int current, int max)
        {
            OnAmmoTextChanged?.Invoke($"{current} / {max}");
        }

        // 退订：防内存泄漏，View 销毁时调用
        public void Dispose()
        {
            m_weapon.OnAmmoChanged -= OnAmmoChanged;
        }
    }
}
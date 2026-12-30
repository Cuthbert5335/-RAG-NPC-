using System;
using FPSDemo.Logic.Config;

namespace FPSDemo.Logic
{
    /// <summary>
    /// 武器库存：持有所有武器，管理"当前是哪把"，切换时广播事件
    /// 纯 C#，不碰 Unity API（可单测），View 层只订阅事件换表现
    /// </summary>
    public class WeaponInventory
    {
        private readonly Weapon[] m_weapons;   // 全部武器（构造时注入）
        private int m_currentIndex;            // 当前武器下标
        public int CurrentIndex => m_currentIndex;

        // 当前武器（每次访问按索引取，不存缓存引用）
        public Weapon Current => m_weapons[m_currentIndex];

        // 事件：武器切换后广播（参数 = 新武器），HUD 靠它重绑
        public event Action<Weapon> OnWeaponChanged;

        public WeaponInventory(Weapon[] weapons, int startIndex = 0)
        {
            m_weapons = weapons;
            m_currentIndex = startIndex;
        }

        // ===== 底层：按索引装备（收全参数，边界都处理）=====
        public Weapon Equip(int index)
        {
            if (index < 0 || index >= m_weapons.Length)   // 越界保护
                return Current;                           // 非法索引 → 不动
            m_currentIndex = index;
            OnWeaponChanged?.Invoke(Current);             // 广播切换
            return Current;
        }

        // ===== 高层：下一把 / 上一把（自动按当前状态选参数，循环滚动）=====
        public Weapon Next()
        {
            return Equip((m_currentIndex + 1) % m_weapons.Length);   // % 取模 = 循环
        }

        public Weapon Prev()
        {
            return Equip((m_currentIndex - 1 + m_weapons.Length) % m_weapons.Length);
        }

        // ===== 高层：热重载刷全部武器（多武器后 OnConfigReloaded 用）=====
        public void RefreshAll(Func<int, WeaponData> dataProvider)   // Func = 委托：索引 → 数据
        {
            for (int i = 0; i < m_weapons.Length; i++)
                m_weapons[i].SetConfig(dataProvider(i));              // 每把换新数据
        }
    }
}
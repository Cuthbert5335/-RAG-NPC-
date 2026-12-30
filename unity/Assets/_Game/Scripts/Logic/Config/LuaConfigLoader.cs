using System;
using System.IO;
using UnityEngine;
using XLua;

namespace FPSDemo.Logic.Config
{
    public static class LuaConfigLoader
    {
        // ===== 常驻资源 =====
        private static LuaEnv s_env;          // s_ = static，常驻 Lua 虚拟机（不复建）
        private static LuaTable s_weapons;    // 已加载的武器表（缓存）
        private static string s_root;         // 记住加载目录（首次加载后不再传）
        private static bool s_loaderAdded;    // AddLoader 只注册一次

        // ===== 热重载通知：任何武器刷新时触发（Weapon 订阅后重取数据）=====
        public static event Action OnConfigReloaded;

        // ===== 底层：纯解析（收 LuaTable + id，不碰 I/O，可单测）=====
        private static WeaponData? ParseWeapon(LuaTable weapon, string id)
        {
            if (weapon == null) return null;               // 表里没有这个 id
            return new WeaponData
            {
                Id = id,
                Damage = weapon.Get<float>("damage"),
                FireRate = weapon.Get<float>("fireRate"),
                Range = weapon.Get<float>("range"),
                MagSize = weapon.Get<int>("magSize"),
                ReloadTime = weapon.Get<float>("reloadTime"),
                RecoilPitch = weapon.Get<float>("recoilPitch"),
                RecoilYaw = weapon.Get<float>("recoilYaw"),
                RecoilRecovery = weapon.Get<float>("recoilRecovery"),
                AdsFov = weapon.Get<float>("adsFov"),
                AdsSensitivityMultiplier = weapon.Get<float>("adsSensitivityMultiplier"),
            };
        }

        // ===== 高层：加载（首次 & 重载统一入口，全异常兜住）=====
        private static void Load(string root)
        {
            try
            {
                if (s_env == null) s_env = new LuaEnv();
                if (!s_loaderAdded)
                {
                    s_env.AddLoader((ref string filepath) =>
                    {
                        string fullPath = Path.Combine(root, filepath + ".lua");
                        return File.Exists(fullPath) ? File.ReadAllBytes(fullPath) : null;
                    });
                    s_loaderAdded = true;
                }
                // 清掉 require 缓存（关键！否则 require 永远返回旧表）+ 重新加载
                s_env.DoString("package.loaded['weapons'] = nil; _G.weapons = require('weapons')");
                s_weapons = s_env.Global.Get<LuaTable>("weapons");
                s_root = root;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[LuaConfigLoader] 加载失败，回退 SO：{e.Message}");
                s_weapons = null;     // 置空 → GetWeapon 返回 null → 上层兜底 SO
            }
        }

        // ===== 高层：按 id 取武器（容错点：任何异常 → null，游戏不崩）=====
        public static WeaponData? GetWeapon(string id, string root)
        {
            if (s_weapons == null || s_root != root) Load(root);
            if (s_weapons == null) return null;            // 加载失败 → 兜底
            try { return ParseWeapon(s_weapons.Get<LuaTable>(id), id); }
            catch { return null; }                          // 解析异常 → 兜底
        }

        // ===== 高层：热重载（清缓存 → 重加载 → 广播事件）=====
        public static void Reload(string root)
        {
            s_root = null;            // 强制重新 Load（内部已清 require 缓存）
            Load(root);
            OnConfigReloaded?.Invoke();
        }
    }
}

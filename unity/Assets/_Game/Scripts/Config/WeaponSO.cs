using UnityEngine;
using FPSDemo.Logic.Config;

namespace FPSDemo.Configs 
{
    [CreateAssetMenu(fileName = "Weapon", menuName = "FPSDemo/Config/Weapon")]
    public class WeaponSO : ScriptableObject
    {
        [Header("射击")]
        public float damage = 25f;      // 每发伤害
        public float fireRate = 10f;    // 射速（发/秒）
        public float range = 100f;      // 射程（米）
        public int magSize = 30;        // 弹夹容量
        public float reloadTime = 2f;   // 换弹时间（秒）

        [Header("后坐力")]
        public float recoilPitch = 2f;  // 垂直后坐力（度）
        public float recoilYaw = 1f;    // 水平后坐力（度）
        public float recoilRecovery = 5f; // 恢复速度
        [Header("瞄准")]
        public float adsFov = 40f;              // 瞄准时的 FOV（默认 60，变小=放大）
        public float adsSensitivityMultiplier = 0.5f;  // 瞄准时灵敏度倍率（0.5=减半）
        [Header("Lua 匹配")]
        public string weaponId = "rifle";   // 对应 weapons.lua 的表键（大小写必须一致）
        /// <summary>SO → 纯数据（Lua 读不到时的兜底）</summary>
        public WeaponData ToData()
        {
            return new WeaponData
            {
                Id = weaponId,
                Damage = damage,
                FireRate = fireRate,
                Range = range,
                MagSize = magSize,
                ReloadTime = reloadTime,
                RecoilPitch = recoilPitch,
                RecoilYaw = recoilYaw,
                RecoilRecovery = recoilRecovery,
                AdsFov = adsFov,
                AdsSensitivityMultiplier = adsSensitivityMultiplier,
            };
        }

    }
}
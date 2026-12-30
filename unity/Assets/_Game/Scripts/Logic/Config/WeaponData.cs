namespace FPSDemo.Logic.Config
{
    public struct WeaponData
    {
        public string Id;                    // Id = 武器标识（对应 Lua 表键）
        public float Damage;                 // 单发伤害
        public float FireRate;               // 射速（发/秒）
        public float Range;                  // 射程（米）
        public int MagSize;                  // 弹匣容量
        public float ReloadTime;             // 换弹时间（秒）
        public float RecoilPitch;            // 垂直后坐力（度）
        public float RecoilYaw;              // 水平后坐力（度）
        public float RecoilRecovery;         // 后坐力恢复速度
        public float AdsFov;                 // 瞄准 FOV
        public float AdsSensitivityMultiplier; // 瞄准灵敏度倍率
    }
}
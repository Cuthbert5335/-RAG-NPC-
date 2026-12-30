using System;
using UnityEngine;

namespace FPSDemo.Logic
{
    /// <summary>
    /// 设置控制器：读写持久化配置，通知外部变化
    /// 独立类：不挂 GameObject，数据与 UI 解耦
    /// </summary>
    public class SettingsController
    {
        // 输出事件：灵敏度/音量变化时触发
        public event Action OnSettingsChanged;

        public float MouseSensitivity { get; private set; }
        public float Volume { get; private set; }
        


        public SettingsController()
        {
            Load();
        }

        /// <summary>
        /// 从 PlayerPrefs 读配置（不存在则用默认值）
        /// </summary>
        private void Load()
        {
            MouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 2f);
            Volume = PlayerPrefs.GetFloat("Volume", 1f);
        }

        public void SetSensitivity(float value)
        {
            MouseSensitivity = value;
            PlayerPrefs.SetFloat("MouseSensitivity", value);   // 立即持久化
            PlayerPrefs.Save();   // ← 加：显式落盘（保险，某些平台需要）
            OnSettingsChanged?.Invoke();
        }

        public void SetVolume(float value)
        {
            Volume = value;
            PlayerPrefs.SetFloat("Volume", value);
            OnSettingsChanged?.Invoke();
        }
    }
}
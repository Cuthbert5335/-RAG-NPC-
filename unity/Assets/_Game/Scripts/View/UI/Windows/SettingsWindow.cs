using FPSDemo.View.UI.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FPSDemo.View.UI.Windows
{
    public class SettingsWindow : UIPanel
    {
        [SerializeField] private Slider m_sensitivitySlider;   // 灵敏度滑条
        [SerializeField] private Slider m_volumeSlider;        // 音量滑条
        [SerializeField] private TMP_Text m_sensitivityValue;  // 显示数值（可选）
        public override UILayerType Layer => UILayerType.Window;
        public override string RedDotPath => "MainMenu/Settings";

        public override void OnEnter()
        {
            base.OnEnter();
            // 进面板时用当前配置初始化滑条
            m_sensitivitySlider.value = GameManager.Settings.MouseSensitivity;
            m_volumeSlider.value = GameManager.Settings.Volume;
        }

        public override void OnPause()
        {
            base.OnPause();
        }

        public override void OnResume()
        {
            base.OnResume();
           
        }

        public override void OnExit()
        {
            base.OnExit();
           
        }
        // Slider OnValueChanged 回调（Inspector 绑定）
        public void OnSensitivityChanged(float value)
        {
            GameManager.Settings.SetSensitivity(value);
        }

        public void OnVolumeChanged(float value)
        {
            GameManager.Settings.SetVolume(value);
        }

        public void OnCloseClicked()
        {
            UIManager.Instance.Pop();
        }
    }
}